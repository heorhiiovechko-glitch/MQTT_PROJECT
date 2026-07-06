// Renders the 500 page shown when SSR throws. The error message + stack are
// embedded inside a collapsed <details> block — hidden by default, expanded
// automatically when the URL has ?debug=1. So production users don't see
// noise, but a developer can hit any failing URL with ?debug=1 and read the
// actual exception without needing the host's function logs.

function escapeHtml(s: string): string {
  return s
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&#39;");
}

function formatError(error: unknown): string {
  if (error == null) return "(no error captured)";
  if (error instanceof Error) {
    return `${error.name}: ${error.message}\n\n${error.stack ?? ""}`;
  }
  try {
    return typeof error === "string" ? error : JSON.stringify(error, null, 2);
  } catch {
    return String(error);
  }
}

export function renderErrorPage(opts?: {
  error?: unknown;
  url?: string;
  debug?: boolean;
}): string {
  const debug = opts?.debug ?? false;
  const errorText = escapeHtml(formatError(opts?.error));
  const urlText = escapeHtml(opts?.url ?? "");
  const detailsAttr = debug ? " open" : "";
  const detailsLabel = debug ? "Diagnostic details" : "Show diagnostic details";

  return `<!doctype html>
<html lang="en">
  <head>
    <meta charset="utf-8" />
    <title>This page didn't load</title>
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <style>
      body { font: 15px/1.5 system-ui, -apple-system, sans-serif; background: #fafafa; color: #111; display: grid; place-items: center; min-height: 100vh; margin: 0; padding: 1.5rem; }
      .card { max-width: 40rem; width: 100%; text-align: center; padding: 2rem; }
      h1 { font-size: 1.25rem; margin: 0 0 0.5rem; }
      p { color: #4b5563; margin: 0 0 1.5rem; }
      .actions { display: flex; gap: 0.5rem; justify-content: center; flex-wrap: wrap; }
      a, button { padding: 0.5rem 1rem; border-radius: 0.375rem; font: inherit; cursor: pointer; text-decoration: none; border: 1px solid transparent; }
      .primary { background: #111; color: #fff; }
      .secondary { background: #fff; color: #111; border-color: #d1d5db; }
      .diag { margin-top: 1.5rem; text-align: left; }
      .diag summary { cursor: pointer; color: #6b7280; font-size: 0.85rem; user-select: none; }
      .diag-meta { color: #6b7280; font-size: 0.8rem; margin: 0.5rem 0; }
      .diag-meta code { background: #f3f4f6; padding: 0.1rem 0.3rem; border-radius: 3px; }
      .diag-stack { background: #1f2937; color: #f3f4f6; padding: 0.75rem; border-radius: 6px; overflow: auto; font-size: 0.78rem; line-height: 1.45; max-height: 22rem; white-space: pre-wrap; word-break: break-word; }
    </style>
  </head>
  <body>
    <div class="card">
      <h1>This page didn't load</h1>
      <p>Something went wrong on our end. You can try refreshing or head back home.</p>
      <div class="actions">
        <button class="primary" onclick="location.reload()">Try again</button>
        <a class="secondary" href="/">Go home</a>
      </div>
      <details class="diag"${detailsAttr}>
        <summary>${detailsLabel}</summary>
        <p class="diag-meta">URL: ${urlText}${debug ? "" : ' · append <code>?debug=1</code> to expand by default'}</p>
        <pre class="diag-stack">${errorText}</pre>
      </details>
    </div>
  </body>
</html>`;
}
