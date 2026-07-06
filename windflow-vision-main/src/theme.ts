import { createTheme, type ThemeOptions } from "@mui/material/styles";

const FONT = '"Inter", "SF Pro Text", -apple-system, system-ui, sans-serif';

export type Mode = "light" | "dark";

export const getTheme = (mode: Mode = "dark") => {
  const isDark = mode === "dark";

  const bg = isDark ? "#0B1018" : "#F8FAFC";
  const surface = isDark ? "#141A24" : "#FFFFFF";
  const textPrimary = isDark ? "#E2E8F0" : "#0F172A";
  const textSecondary = isDark ? "#94A3B8" : "#475569";
  const divider = isDark ? "rgba(226,232,240,0.08)" : "rgba(15,23,42,0.08)";
  const border = isDark ? "rgba(226,232,240,0.10)" : "rgba(15,23,42,0.08)";
  const borderStrong = isDark ? "rgba(226,232,240,0.18)" : "rgba(15,23,42,0.14)";

  const accent = "#0D9488"; // muted teal
  const accentHover = "#0F766E";
  const accentSoft = isDark ? "rgba(13,148,136,0.14)" : "rgba(13,148,136,0.10)";

  const options: ThemeOptions = {
    shape: { borderRadius: 6 },
    typography: {
      fontFamily: FONT,
      h1: { fontWeight: 700, letterSpacing: "-0.02em" },
      h2: { fontWeight: 700, letterSpacing: "-0.02em" },
      h3: { fontWeight: 700, letterSpacing: "-0.015em" },
      h4: { fontWeight: 700, letterSpacing: "-0.01em" },
      h5: { fontWeight: 600, letterSpacing: "-0.005em" },
      h6: { fontWeight: 600 },
      subtitle1: { fontWeight: 600 },
      subtitle2: { fontWeight: 600 },
      button: { textTransform: "none" as const, fontWeight: 600, letterSpacing: 0 },
    },
    palette: {
      mode,
      primary: {
        main: accent,
        light: "#14B8A6",
        dark: accentHover,
        contrastText: "#FFFFFF",
      },
      secondary: {
        main: isDark ? "#94A3B8" : "#64748B",
        contrastText: isDark ? "#0B1018" : "#FFFFFF",
      },
      success: { main: isDark ? "#22C55E" : "#16A34A" },
      warning: { main: isDark ? "#F59E0B" : "#D97706" },
      error: { main: isDark ? "#EF4444" : "#DC2626" },
      info: { main: isDark ? "#38BDF8" : "#0284C7" },
      background: { default: bg, paper: surface },
      text: { primary: textPrimary, secondary: textSecondary },
      divider,
    },
    components: {
      MuiCssBaseline: {
        styleOverrides: {
          body: { backgroundColor: bg },
          "::-webkit-scrollbar": { width: 10, height: 10 },
          "::-webkit-scrollbar-track": { background: "transparent" },
          "::-webkit-scrollbar-thumb": {
            background: isDark ? "rgba(148,163,184,0.22)" : "rgba(15,23,42,0.18)",
            borderRadius: 6,
            border: `2px solid ${bg}`,
          },
          "::-webkit-scrollbar-thumb:hover": {
            background: isDark ? "rgba(148,163,184,0.35)" : "rgba(15,23,42,0.28)",
          },
        },
      },
      MuiPaper: {
        styleOverrides: {
          root: {
            backgroundImage: "none",
            border: `1px solid ${border}`,
          },
        },
      },
      MuiCard: {
        defaultProps: { elevation: 0 },
        styleOverrides: {
          root: {
            background: surface,
            border: `1px solid ${border}`,
            boxShadow: isDark
              ? "0 1px 0 rgba(255,255,255,0.02) inset"
              : "0 1px 2px rgba(15,23,42,0.04)",
            transition: "border-color 180ms ease, box-shadow 180ms ease",
            "&:hover": {
              borderColor: borderStrong,
            },
          },
        },
      },
      MuiButton: {
        defaultProps: { disableElevation: true },
        styleOverrides: {
          root: ({ ownerState }) => ({
            borderRadius: 6,
            paddingInline: 14,
            paddingBlock: 6,
            ...(ownerState.variant === "contained" && ownerState.color === "primary"
              ? {
                  backgroundColor: accent,
                  "&:hover": { backgroundColor: accentHover },
                }
              : {}),
            ...(ownerState.variant === "outlined" && ownerState.color === "primary"
              ? {
                  borderColor: isDark ? "rgba(13,148,136,0.45)" : "rgba(13,148,136,0.4)",
                  color: accent,
                  "&:hover": {
                    borderColor: accent,
                    backgroundColor: accentSoft,
                  },
                }
              : {}),
            ...(ownerState.variant === "text"
              ? {
                  "&:hover": {
                    backgroundColor: isDark
                      ? "rgba(226,232,240,0.06)"
                      : "rgba(15,23,42,0.04)",
                  },
                }
              : {}),
          }),
        },
      },
      MuiChip: {
        styleOverrides: {
          root: { fontWeight: 500, borderRadius: 4 },
          outlined: { borderColor: divider },
        },
      },
      MuiLinearProgress: {
        styleOverrides: {
          root: {
            backgroundColor: isDark
              ? "rgba(226,232,240,0.08)"
              : "rgba(15,23,42,0.06)",
            borderRadius: 4,
            height: 6,
          },
          bar: { backgroundColor: accent, borderRadius: 4 },
        },
      },
      MuiTooltip: {
        styleOverrides: {
          tooltip: {
            background: isDark ? "#1E293B" : "#0F172A",
            color: "#F8FAFC",
            fontSize: 12,
            fontWeight: 500,
            border: isDark ? `1px solid ${border}` : "none",
            boxShadow: "0 6px 16px rgba(0,0,0,0.18)",
          },
        },
      },
      MuiIconButton: {
        styleOverrides: {
          root: {
            borderRadius: 6,
            "&:hover": {
              backgroundColor: isDark
                ? "rgba(226,232,240,0.06)"
                : "rgba(15,23,42,0.04)",
            },
          },
        },
      },
      MuiDivider: {
        styleOverrides: { root: { borderColor: divider } },
      },
    },
  };
  return createTheme(options);
};
