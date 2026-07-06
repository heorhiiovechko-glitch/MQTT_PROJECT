// React context that owns the active demo session and exposes the
// AuthAdapter to the rest of the app. UI components must use this hook rather
// than touching the adapter or mock data directly.
//
// Only a non-sensitive demo session identifier is persisted to sessionStorage
// for demo convenience. No tokens, no credentials.

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";
import { mockAuthAdapter } from "@/features/auth/MockAuthAdapter";
import type { AuthAdapter } from "@/features/auth/AuthAdapter";
import type { DemoSession, DemoUser } from "@/features/auth/types";

type AuthContextValue = {
  adapter: AuthAdapter;
  session: DemoSession | null;
  user: DemoUser | null;
  users: DemoUser[];
  loading: boolean;
  refresh: () => Promise<void>;
  signIn: (username: string) => Promise<void>;
  signOut: () => Promise<void>;
  switchDemoUser: (username: string) => Promise<void>;
  stepUp: () => Promise<boolean>;
};

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const adapter = mockAuthAdapter;
  const [session, setSession] = useState<DemoSession | null>(null);
  const [users, setUsers] = useState<DemoUser[]>([]);
  const [loading, setLoading] = useState(true);

  const refresh = useCallback(async () => {
    const [s, u] = await Promise.all([
      adapter.getCurrentSession(),
      adapter.listUsers(),
    ]);
    setSession(s);
    setUsers(u);
  }, [adapter]);

  useEffect(() => {
    let cancelled = false;
    (async () => {
      await refresh();
      if (!cancelled) setLoading(false);
    })();
    return () => {
      cancelled = true;
    };
  }, [refresh]);

  const signIn = useCallback(
    async (username: string) => {
      await adapter.signInWithSecurityKey(username);
      await refresh();
    },
    [adapter, refresh],
  );

  const signOut = useCallback(async () => {
    await adapter.signOut();
    await refresh();
  }, [adapter, refresh]);

  const switchDemoUser = useCallback(
    async (username: string) => {
      await adapter.demoSwitchUser(username);
      await refresh();
    },
    [adapter, refresh],
  );

  const stepUp = useCallback(async () => {
    const result = await adapter.stepUpAuthentication();
    await refresh();
    return result.ok;
  }, [adapter, refresh]);

  const user = useMemo<DemoUser | null>(() => {
    if (!session) return null;
    return users.find((u) => u.id === session.userId) ?? null;
  }, [session, users]);

  const value = useMemo<AuthContextValue>(
    () => ({
      adapter,
      session,
      user,
      users,
      loading,
      refresh,
      signIn,
      signOut,
      switchDemoUser,
      stepUp,
    }),
    [adapter, session, user, users, loading, refresh, signIn, signOut, switchDemoUser, stepUp],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const v = useContext(AuthContext);
  if (!v) throw new Error("useAuth must be used inside <AuthProvider>");
  return v;
}
