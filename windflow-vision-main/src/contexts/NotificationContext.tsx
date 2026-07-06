// Lightweight toast + persistent notification feed used by demo flows.
// Toasts are ephemeral; the feed is preserved so important notices stay
// visible after the snackbar disappears (per the spec: don't rely on toasts
// alone to communicate important information).

import {
  createContext,
  useCallback,
  useContext,
  useMemo,
  useState,
  type ReactNode,
} from "react";
import { Alert, Snackbar } from "@mui/material";

export type NotificationSeverity = "info" | "success" | "warning" | "error";

export type AppNotification = {
  id: string;
  severity: NotificationSeverity;
  message: string;
  createdAt: string;
};

type NotificationContextValue = {
  notify: (severity: NotificationSeverity, message: string) => void;
  feed: AppNotification[];
  dismiss: (id: string) => void;
  clear: () => void;
};

const NotificationContext = createContext<NotificationContextValue | null>(null);

const MAX_FEED = 25;

export function NotificationProvider({ children }: { children: ReactNode }) {
  const [feed, setFeed] = useState<AppNotification[]>([]);
  const [toast, setToast] = useState<AppNotification | null>(null);

  const notify = useCallback((severity: NotificationSeverity, message: string) => {
    const n: AppNotification = {
      id: `n-${Date.now()}-${Math.random().toString(36).slice(2, 6)}`,
      severity,
      message,
      createdAt: new Date().toISOString(),
    };
    setFeed((prev) => [n, ...prev].slice(0, MAX_FEED));
    setToast(n);
  }, []);

  const dismiss = useCallback((id: string) => {
    setFeed((prev) => prev.filter((n) => n.id !== id));
  }, []);

  const clear = useCallback(() => setFeed([]), []);

  const value = useMemo<NotificationContextValue>(
    () => ({ notify, feed, dismiss, clear }),
    [notify, feed, dismiss, clear],
  );

  return (
    <NotificationContext.Provider value={value}>
      {children}
      {toast && (
        <Snackbar
          open
          autoHideDuration={4500}
          onClose={() => setToast(null)}
          anchorOrigin={{ vertical: "bottom", horizontal: "right" }}
        >
          <Alert
            severity={toast.severity}
            variant="filled"
            onClose={() => setToast(null)}
            sx={{ minWidth: 280 }}
          >
            {toast.message}
          </Alert>
        </Snackbar>
      )}
    </NotificationContext.Provider>
  );
}

export function useNotify(): NotificationContextValue {
  const v = useContext(NotificationContext);
  if (!v) throw new Error("useNotify must be used inside <NotificationProvider>");
  return v;
}
