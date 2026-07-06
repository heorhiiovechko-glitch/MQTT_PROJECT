#!/usr/bin/env node
/**
 * Converts Nitro's `dist/` build output into the Vercel Build Output API
 * structure under `.vercel/output/`.
 *
 * Why this exists: the current preview versions of `@tanstack/react-start`
 * and `nitro` don't honour `target: "vercel"` the way Vercel's auto-detect
 * expects — the build lands in `dist/server/` + `dist/public/` instead of
 * `.vercel/output/`. Vercel CI then serves `dist/` as a static folder and
 * every `/assets/*` request 404s. This script bridges the two formats.
 */

import { promises as fs } from "node:fs";
import path from "node:path";

const repoRoot = process.cwd();
const distDir = path.join(repoRoot, "dist");
const outDir = path.join(repoRoot, ".vercel", "output");
const staticOut = path.join(outDir, "static");
const fnDir = path.join(outDir, "functions", "index.func");

async function exists(p) {
  try {
    await fs.access(p);
    return true;
  } catch {
    return false;
  }
}

async function findStaticDir() {
  for (const candidate of ["public", "client", "static", "_client"]) {
    const p = path.join(distDir, candidate);
    if (await exists(p)) return p;
  }
  return null;
}

// Recursively walk a directory and yield every file path.
async function* walk(dir) {
  let entries;
  try {
    entries = await fs.readdir(dir, { withFileTypes: true });
  } catch {
    return;
  }
  for (const e of entries) {
    const p = path.join(dir, e.name);
    if (e.isDirectory()) yield* walk(p);
    else yield p;
  }
}

// Find the directory containing the SSR server entry, plus the entry's
// filename. Tries known TanStack Start / Nitro 3 layouts, then falls back to
// any .mjs at the root of a dist subfolder that looks like a server bundle.
async function findServer() {
  // Common explicit layouts first.
  const candidates = [
    ["server", "server.js"],
    ["server", "server.mjs"],
    ["server", "index.mjs"],
    ["server", "index.js"],
    ["server", "main.js"],
    ["server", "main.mjs"],
    ["_server", "index.mjs"],
    ["nitro", "index.mjs"],
  ];
  for (const [dir, file] of candidates) {
    const entry = path.join(distDir, dir, file);
    if (await exists(entry)) {
      return { dir: path.join(distDir, dir), entry };
    }
  }

  // Fallback: look for any .js / .mjs file at depth ≤ 3 under dist/ that
  // looks like an HTTP entrypoint (uses node:http, Nitro helpers, or a top-
  // level .listen() call). Skip the asset bundles under */assets/ to avoid
  // false positives from chunk files.
  for await (const file of walk(distDir)) {
    if (!/\.m?js$/.test(file)) continue;
    const rel = path.relative(distDir, file).split(path.sep);
    if (rel.length > 3) continue;
    if (rel.includes("assets") || rel.includes("chunks")) continue;
    try {
      const src = await fs.readFile(file, "utf8");
      if (
        /createServer\s*\(/.test(src) ||
        /defineEventHandler|toNodeHandler|getRequestListener|toNodeListener/.test(src) ||
        /\.listen\s*\(/.test(src)
      ) {
        return { dir: path.dirname(file), entry: file };
      }
    } catch {
      /* ignore unreadable files */
    }
  }
  return null;
}

async function dumpTree(dir, depth = 0, maxDepth = 3) {
  if (depth > maxDepth) return;
  let entries;
  try {
    entries = await fs.readdir(dir, { withFileTypes: true });
  } catch {
    return;
  }
  for (const e of entries.slice(0, 20)) {
    console.error(`${"  ".repeat(depth)}${e.name}${e.isDirectory() ? "/" : ""}`);
    if (e.isDirectory()) await dumpTree(path.join(dir, e.name), depth + 1, maxDepth);
  }
  if (entries.length > 20) {
    console.error(`${"  ".repeat(depth)}… (${entries.length - 20} more)`);
  }
}

async function copyDir(src, dst) {
  await fs.mkdir(dst, { recursive: true });
  const entries = await fs.readdir(src, { withFileTypes: true });
  for (const e of entries) {
    const s = path.join(src, e.name);
    const d = path.join(dst, e.name);
    if (e.isDirectory()) await copyDir(s, d);
    else await fs.copyFile(s, d);
  }
}

async function rmrf(p) {
  await fs.rm(p, { recursive: true, force: true });
}

async function main() {
  if (!(await exists(distDir))) {
    throw new Error(
      `No ${distDir} directory. Run 'vite build' before this script.`,
    );
  }

  const staticSrc = await findStaticDir();
  const server = await findServer();

  if (!staticSrc || !server) {
    console.error("\nNitro output layout we couldn't recognise — dist/ tree:");
    await dumpTree(distDir);
    if (!staticSrc) {
      throw new Error(
        `Could not find static assets under dist/{public,client,static,_client}/`,
      );
    }
    throw new Error(
      `Could not find a server entry in dist/. Tried server/index.mjs, server/server.mjs, _server/index.mjs, nitro/index.mjs, and a recursive scan for any .mjs that looks like an HTTP handler.`,
    );
  }

  const { dir: serverDir, entry: serverEntry } = server;
  console.log(`→ static source : ${path.relative(repoRoot, staticSrc)}`);
  console.log(`→ server dir    : ${path.relative(repoRoot, serverDir)}`);
  console.log(`→ server entry  : ${path.relative(repoRoot, serverEntry)}`);

  // Wipe any previous output so we don't deploy stale files.
  await rmrf(outDir);
  await fs.mkdir(outDir, { recursive: true });

  // 1. Copy static assets → .vercel/output/static/
  await copyDir(staticSrc, staticOut);

  // 2. Build the SSR function at .vercel/output/functions/index.func/
  await fs.mkdir(fnDir, { recursive: true });
  // Bring the whole server-bundle directory inside the function so relative
  // imports (chunks, manifests) resolve correctly at runtime.
  await copyDir(serverDir, path.join(fnDir, "server"));
  const entryRel = path
    .relative(serverDir, serverEntry)
    .replaceAll(path.sep, "/");

  // 2a. .vc-config.json — tells Vercel this is a Node serverless function.
  await fs.writeFile(
    path.join(fnDir, ".vc-config.json"),
    JSON.stringify(
      {
        runtime: "nodejs20.x",
        handler: "index.mjs",
        launcherType: "Nodejs",
        shouldAddHelpers: true,
      },
      null,
      2,
    ),
  );

  // 2b. A package.json marking the function as ESM.
  await fs.writeFile(
    path.join(fnDir, "package.json"),
    JSON.stringify({ type: "module" }, null, 2),
  );

  // 2c. The actual function entry. Nitro server entries are self-starting
  // Node servers — they call http.createServer(...).listen(). We intercept
  // createServer so we can grab the handler instead of letting it bind to
  // a port, then expose that handler to Vercel.
  await fs.writeFile(
    path.join(fnDir, "index.mjs"),
    `import http from "node:http";

// Capture whatever request listener the bundled Nitro entry hands to
// http.createServer(...) and stop the server from actually binding to a port.
let captured;
const realCreate = http.createServer;
function fakeServer() {
  return {
    listen: () => ({}),
    close: () => {},
    on: () => ({}),
    once: () => ({}),
    address: () => null,
    setTimeout: () => ({}),
  };
}
http.createServer = (...args) => {
  const fn = [...args].reverse().find((a) => typeof a === "function");
  if (fn) captured = fn;
  return fakeServer();
};

// Nitro entries are usually self-starting — importing the module runs them.
const mod = await import("./server/${entryRel}");

http.createServer = realCreate;

// Pick a handler: prefer the one captured from createServer, then any
// well-known export shape the bundle might use.
const handler =
  captured ||
  (typeof mod.default === "function" && mod.default) ||
  (typeof mod.handler === "function" && mod.handler) ||
  (mod.default && typeof mod.default.handler === "function" && mod.default.handler) ||
  null;

const fetchHandler =
  (mod.default && typeof mod.default.fetch === "function" && mod.default.fetch) ||
  (typeof mod.fetch === "function" && mod.fetch) ||
  null;

export default async function vercelHandler(req, res) {
  if (handler) return handler(req, res);

  // Web-fetch handler — convert Node req → Request, run, pipe Response back.
  if (fetchHandler) {
    const url = new URL(req.url || "/", \`http://\${req.headers.host || "localhost"}\`);
    const init = { method: req.method, headers: req.headers };
    if (req.method !== "GET" && req.method !== "HEAD") {
      const chunks = [];
      for await (const c of req) chunks.push(c);
      init.body = Buffer.concat(chunks);
    }
    const resp = await fetchHandler(new Request(url, init));
    res.statusCode = resp.status;
    resp.headers.forEach((v, k) => res.setHeader(k, v));
    if (resp.body) {
      const reader = resp.body.getReader();
      while (true) {
        const { done, value } = await reader.read();
        if (done) break;
        res.write(value);
      }
    }
    res.end();
    return;
  }

  res.statusCode = 500;
  res.setHeader("content-type", "text/plain");
  res.end(
    "No HTTP handler was found in the bundled server entry. " +
      "Exported keys: " + Object.keys(mod).join(", ")
  );
}
`,
  );

  // 3. config.json — Vercel routing manifest.
  //    Any path that isn't a real static file routes to the SSR function.
  await fs.writeFile(
    path.join(outDir, "config.json"),
    JSON.stringify(
      {
        version: 3,
        routes: [
          { handle: "filesystem" },
          { src: "/(.*)", dest: "/index" },
        ],
      },
      null,
      2,
    ),
  );

  console.log(`✓ wrote ${path.relative(repoRoot, outDir)}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
