// Captures the original Error out-of-band so server.ts can recover the stack
// when h3 has already swallowed the throw into a generic 500 Response.
//
// Why this needs three different traps:
//   1. addEventListener("error" / "unhandledrejection") — fires for genuinely
//      unhandled errors. Misses anything h3 catches internally.
//   2. console.error wrap — h3 logs the original error to console.error
//      before converting it to a generic 500 JSON. This is the ONLY way to
//      see the real stack when h3 swallows the throw.
//   3. globalThis.process.on("uncaughtException" / "unhandledRejection") —
//      Node-side safety net for native unhandled cases.

let lastCapturedError: { error: unknown; at: number } | undefined;
const TTL_MS = 30_000;

function record(error: unknown) {
  if (error == null) return;
  // Don't downgrade a real Error to a stringified placeholder if record() is
  // called again with something less useful (e.g. h3's plain JSON).
  if (lastCapturedError && lastCapturedError.error instanceof Error && !(error instanceof Error)) {
    return;
  }
  lastCapturedError = { error, at: Date.now() };
}

if (typeof globalThis.addEventListener === "function") {
  globalThis.addEventListener("error", (event) =>
    record((event as ErrorEvent).error ?? event),
  );
  globalThis.addEventListener("unhandledrejection", (event) =>
    record((event as PromiseRejectionEvent).reason),
  );
}

// Wrap console.error so any Error logged anywhere (including h3 itself when
// it converts a throw into a 500) is captured here for the diag page.
// Important: keep the original behaviour intact — we still forward to the
// real console so logs continue to appear in Vercel function output.
const _origConsoleError =
  typeof globalThis.console !== "undefined" ? globalThis.console.error : null;
if (_origConsoleError) {
  globalThis.console.error = (...args: unknown[]) => {
    for (const a of args) {
      if (a instanceof Error) {
        record(a);
        break;
      }
    }
    return _origConsoleError.apply(globalThis.console, args as any);
  };
}

// Node-level safety net.
const proc = (globalThis as any).process;
if (proc && typeof proc.on === "function") {
  proc.on("uncaughtException", (err: unknown) => record(err));
  proc.on("unhandledRejection", (err: unknown) => record(err));
}

export function consumeLastCapturedError(): unknown {
  if (!lastCapturedError) return undefined;
  if (Date.now() - lastCapturedError.at > TTL_MS) {
    lastCapturedError = undefined;
    return undefined;
  }
  const { error } = lastCapturedError;
  lastCapturedError = undefined;
  return error;
}
