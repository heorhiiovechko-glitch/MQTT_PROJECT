import { defineConfig } from "vite";
import { tanstackStart } from "@tanstack/react-start/plugin/vite";
import viteReact from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";
import path from "node:path";

export default defineConfig(({ command }) => ({
  plugins: [tailwindcss(), ...tanstackStart({ target: "vercel" }), viteReact()],
  resolve: {
    alias: [
      { find: "@", replacement: path.resolve(__dirname, "src") },
      // @mui imports 'react-transition-group/TransitionGroupContext' which
      // can resolve to a directory import under ESM; map it to the CJS file.
      {
        find: "react-transition-group/TransitionGroupContext",
        replacement: "react-transition-group/esm/TransitionGroupContext.js",
      },
    ],
    tsconfigPaths: true,
  },
  optimizeDeps: {
    include: ["react-transition-group"],
  },
  ssr: {
    // At BUILD time: bundle the entire dependency graph into the SSR output.
    // The Vercel serverless function ships `dist/server` without
    // `node_modules`, so any bare `import "x"` left externalized crashes at
    // runtime with ERR_MODULE_NOT_FOUND. `noExternal: true` makes Vite inline
    // everything; node:* built-ins are still recognised and left alone.
    //
    // At DEV time: keep deps external. Vite's dev SSR module runner
    // evaluates them as ESM modules — bundling CJS packages like `react`
    // through the runner throws "module is not defined". In dev we can rely
    // on the real `node_modules` being on disk, so externalizing is correct.
    noExternal: command === "build" ? true : ["@mui/material", "react-transition-group"],
  },
  server: {
    host: "127.0.0.1",
    port: 8080,
    cors: true,
    allowedHosts: true,
    strictPort: false,
    hmr: process.env.VITE_HMR_HOST
      ? { host: process.env.VITE_HMR_HOST }
      : undefined,
  },
  preview: {
    host: true,
    cors: true,
    allowedHosts: true,
  },
}));
