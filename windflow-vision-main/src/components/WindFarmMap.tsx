import { lazy, Suspense, useEffect, useState } from "react";
import { Box, Card, Skeleton } from "@mui/material";
import type { WindFarmMapProps } from "./WindFarmMap.impl";
export type { WindFarmMapProps } from "./WindFarmMap.impl";

const LazyMapImpl = lazy(() => import("./WindFarmMap.impl"));

export function WindFarmMap(props: WindFarmMapProps) {
  const [mounted, setMounted] = useState(false);
  useEffect(() => setMounted(true), []);

  const fill = props.fill ?? false;
  const height = props.height ?? 520;
  const containerHeight = fill
    ? "100%"
    : typeof height === "number"
      ? height
      : { xs: height.xs ?? 200, md: height.md ?? 570, lg: height.lg ?? 620 };

  const cardSx = fill
    ? { overflow: "hidden", flex: 1, display: "flex", flexDirection: "column" }
    : { overflow: "hidden" };

  if (!mounted) {
    return (
      <Card sx={cardSx}>
        <Box sx={{ height: containerHeight, flex: fill ? 1 : undefined }}>
          <Skeleton variant="rectangular" width="100%" height="100%" />
        </Box>
      </Card>
    );
  }

  return (
    <Suspense
      fallback={
        <Card sx={cardSx}>
          <Box sx={{ height: containerHeight, flex: fill ? 1 : undefined }}>
            <Skeleton variant="rectangular" width="100%" height="100%" />
          </Box>
        </Card>
      }
    >
      <LazyMapImpl {...props}>{props.children}</LazyMapImpl>
    </Suspense>
  );
}
