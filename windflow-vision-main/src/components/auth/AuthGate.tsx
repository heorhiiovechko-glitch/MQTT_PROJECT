// Gate the application behind a simulated sign-in. Until a demo session is
// active we render the login page instead of the protected app shell.

import type { ReactNode } from "react";
import { CircularProgress, Box } from "@mui/material";
import { useAuth } from "@/contexts/AuthContext";
import { LoginPage } from "./LoginPage";

export function AuthGate({ children }: { children: ReactNode }) {
  const { session, loading } = useAuth();
  if (loading) {
    return (
      <Box sx={{ minHeight: "100vh", display: "grid", placeItems: "center" }}>
        <CircularProgress size={28} />
      </Box>
    );
  }
  if (!session) return <LoginPage />;
  return <>{children}</>;
}
