import { QueryClient } from "@tanstack/react-query";
import { createRouter } from "@tanstack/react-router";
import { routeTree } from "./routeTree.gen.ts";
import { PageLoading } from "./components/PageLoading";

export const getRouter = () => {
  const queryClient = new QueryClient({
    defaultOptions: {
      queries: {
        // Treat data as fresh for 60s so tab switching doesn't refetch on
        // every navigation. Individual queries can override.
        staleTime: 60_000,
        // Keep cached pages instant when revisited.
        gcTime: 5 * 60_000,
        refetchOnWindowFocus: false,
        refetchOnReconnect: false,
        retry: 1,
      },
    },
  });

  const router = createRouter({
    routeTree,
    context: { queryClient },
    scrollRestoration: true,
    defaultPreloadStaleTime: 30_000,
    defaultPendingComponent: () => <PageLoading label="Loading view" />,
    // Only show the loading indicator if a route actually stalls past 120ms;
    // most navigations now resolve sync so this prevents a flash of spinner.
    defaultPendingMs: 120,
    defaultPendingMinMs: 0,
  });

  return router;
};
