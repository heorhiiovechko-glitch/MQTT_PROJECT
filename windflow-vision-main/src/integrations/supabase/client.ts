import { createClient } from "@supabase/supabase-js";
import type { Database } from "./types";

type SupabaseClient = ReturnType<typeof createClient<Database>>;

// A no-op stub returned when Supabase isn't configured. Every method returns
// `{ data: null, error }` so existing consumers (`try` + `{ data, error }`
// destructuring) treat it as a regular failed call rather than getting a
// synchronous throw. This keeps the site rendering on hosts that don't yet
// have the env vars set — the data hooks (useTurbines, useAlarms, ...) fall
// back to demo data on error, so the dashboard still works end-to-end. The
// fix for the Vercel 500: previously this Proxy threw on first property
// access, which crashed SSR before any try/catch could engage.
let warned = false;
function makeStubClient(reason: string): SupabaseClient {
  if (!warned) {
    warned = true;
    console.warn(`[Supabase] ${reason} — falling back to in-memory demo data.`);
  }
  const failed = { data: null, error: new Error(reason) };
  // Chainable proxy: from(...).select(...).order(...).eq(...) all return the
  // same proxy, and `await`-ing it resolves to `{ data: null, error }`.
  const chain: any = new Proxy(
    function () {
      return Promise.resolve(failed);
    },
    {
      get: (_t, prop) => {
        if (prop === "then") return undefined;
        return chain;
      },
      apply: () => chain,
    },
  );
  const stub: any = {
    from: () => chain,
    rpc: () => chain,
    storage: { from: () => chain },
    auth: {
      getSession: async () => failed,
      getUser: async () => failed,
      onAuthStateChange: () => ({
        data: { subscription: { unsubscribe() {} } },
      }),
      signInWithPassword: async () => failed,
      signOut: async () => failed,
    },
    channel: () => ({
      on: () => ({ subscribe: () => ({}) }),
      subscribe: () => ({}),
    }),
  };
  return stub as SupabaseClient;
}

function createSupabaseClient(): SupabaseClient {
  // Use import.meta.env for client-side (Vite build-time replacement)
  // Fall back to process.env for SSR (server-side rendering)
  const SUPABASE_URL =
    import.meta.env.VITE_SUPABASE_URL || process.env.SUPABASE_URL;
  const SUPABASE_PUBLISHABLE_KEY =
    import.meta.env.VITE_SUPABASE_PUBLISHABLE_KEY ||
    process.env.SUPABASE_PUBLISHABLE_KEY;

  if (!SUPABASE_URL || !SUPABASE_PUBLISHABLE_KEY) {
    const missing = [
      ...(!SUPABASE_URL ? ["SUPABASE_URL"] : []),
      ...(!SUPABASE_PUBLISHABLE_KEY ? ["SUPABASE_PUBLISHABLE_KEY"] : []),
    ];
    return makeStubClient(
      `Missing Supabase environment variable(s): ${missing.join(", ")}`,
    );
  }

  try {
    return createClient<Database>(SUPABASE_URL, SUPABASE_PUBLISHABLE_KEY, {
      auth: {
        storage: typeof window !== "undefined" ? localStorage : undefined,
        persistSession: true,
        autoRefreshToken: true,
      },
    });
  } catch (err) {
    return makeStubClient(
      `Supabase client init failed: ${(err as Error).message}`,
    );
  }
}

let _supabase: SupabaseClient | undefined;

// Import the supabase client like this:
// import { supabase } from "@/integrations/supabase/client";
export const supabase = new Proxy({} as SupabaseClient, {
  get(_, prop, receiver) {
    if (!_supabase) _supabase = createSupabaseClient();
    return Reflect.get(_supabase, prop, receiver);
  },
});
