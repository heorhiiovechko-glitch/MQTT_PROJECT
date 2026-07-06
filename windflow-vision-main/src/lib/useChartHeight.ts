import { useMediaQuery, useTheme } from "@mui/material";

// Responsive chart height. Pass per-breakpoint overrides; defaults give a
// compact but readable chart on every screen size:
//   xs (< 600px): 180
//   sm (< 900px): 220
//   md+ (>= 900px): 260
export function useChartHeight(
  overrides: { xs?: number; sm?: number; md?: number } = {},
): number {
  const theme = useTheme();
  const isXs = useMediaQuery(theme.breakpoints.down("sm"));
  const isSm = useMediaQuery(theme.breakpoints.down("md"));
  if (isXs) return overrides.xs ?? 180;
  if (isSm) return overrides.sm ?? 220;
  return overrides.md ?? 260;
}
