import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { Outlet, createRootRouteWithContext, HeadContent, Scripts } from "@tanstack/react-router";
import { type ReactNode } from "react";

import appCss from "../styles.css?url";
import { ThemeModeProvider } from "@/contexts/ThemeModeContext";
import { PreferencesProvider } from "@/contexts/PreferencesContext";
import { RegionProvider } from "@/contexts/RegionContext";
import { AuthProvider } from "@/contexts/AuthContext";
import { NotificationProvider } from "@/contexts/NotificationContext";
import { AuthGate } from "@/components/auth/AuthGate";
import { AppShell } from "@/components/AppShell";
import { BackgroundVideo } from "@/components/BackgroundVideo";

export const Route = createRootRouteWithContext<{ queryClient: QueryClient }>()({
  head: () => ({
    meta: [
      { charSet: "utf-8" },
      { name: "viewport", content: "width=device-width, initial-scale=1" },
      { title: "Chennai WindOps — Wind Farm Management" },
      {
        name: "description",
        content: "Real-time monitoring, performance analytics and maintenance for wind farms.",
      },
    ],
    links: [
      { rel: "stylesheet", href: appCss },
      { rel: "preconnect", href: "https://fonts.googleapis.com" },
      { rel: "preconnect", href: "https://fonts.gstatic.com", crossOrigin: "" },
      {
        rel: "stylesheet",
        href: "https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700&display=swap",
      },
    ],
  }),
  shellComponent: RootShell,
  component: RootComponent,
});

function RootShell({ children }: { children: ReactNode }) {
  return (
    <html lang="en">
      <head>
        <HeadContent />
      </head>
      <body>
        {children}
        <Scripts />
      </body>
    </html>
  );
}

function RootComponent() {
  const { queryClient } = Route.useRouteContext();

  return (
    <QueryClientProvider client={queryClient}>
      <ThemeModeProvider>
        <PreferencesProvider>
          <RegionProvider>
            <AuthProvider>
              <NotificationProvider>
                <AuthGate>
                  <BackgroundVideo />
                  <AppShell>
                    <Outlet />
                  </AppShell>
                </AuthGate>
              </NotificationProvider>
            </AuthProvider>
          </RegionProvider>
        </PreferencesProvider>
      </ThemeModeProvider>
    </QueryClientProvider>
  );
}
