import { Card, CardContent, Typography, Stack, Box } from "@mui/material";
import type { ReactNode } from "react";

export function StatCard({
  label,
  value,
  unit,
  icon,
  trend,
  accent = "#0D9488",
}: {
  label: string;
  value: ReactNode;
  unit?: string;
  icon: ReactNode;
  trend?: { dir: "up" | "down"; text: string };
  /** Accent colour used for the icon tile + left ribbon + trend pill. */
  accent?: string;
}) {
  const isPositive = trend?.dir === "up";
  return (
    <Card
      sx={{
        height: "100%",
        width: "100%",
        position: "relative",
        overflow: "hidden",
        transition: "transform 160ms ease, border-color 160ms ease",
        "&:hover": {
          transform: "translateY(-1px)",
          borderColor: (t) =>
            t.palette.mode === "dark"
              ? "rgba(226,232,240,0.18)"
              : "rgba(15,23,42,0.14)",
        },
      }}
    >
      {/* Vertical accent ribbon on the left edge — gives every card its own colour ID. */}
      <Box
        sx={{
          position: "absolute",
          top: 12,
          bottom: 12,
          left: 0,
          width: 3,
          borderRadius: "0 3px 3px 0",
          backgroundColor: accent,
          opacity: 0.85,
        }}
      />

      <CardContent
        sx={{
          p: { xs: 1.75, md: 2 },
          pl: { xs: 2, md: 2.25 },
          display: "flex",
          flexDirection: "column",
          gap: 1.25,
          height: "100%",
          "&:last-child": { pb: { xs: 1.75, md: 2 } },
        }}
      >
        {/* Header — icon + trend pill */}
        <Stack
          direction="row"
          sx={{
            alignItems: "center",
            justifyContent: "space-between",
            gap: 1,
          }}
        >
          <Box
            sx={{
              width: 34,
              height: 34,
              borderRadius: "8px",
              display: "grid",
              placeItems: "center",
              backgroundColor: `${accent}1F`, // ~12% opacity
              color: accent,
              flexShrink: 0,
              "& svg": { fontSize: 18 },
            }}
          >
            {icon}
          </Box>
          {trend && (
            <Box
              sx={{
                display: "inline-flex",
                alignItems: "center",
                gap: 0.4,
                px: 0.85,
                py: 0.2,
                borderRadius: 999,
                backgroundColor: (t) =>
                  isPositive
                    ? t.palette.mode === "dark"
                      ? "rgba(34,197,94,0.14)"
                      : "rgba(22,163,74,0.10)"
                    : t.palette.mode === "dark"
                      ? "rgba(248,113,113,0.14)"
                      : "rgba(220,38,38,0.10)",
                color: isPositive ? "success.main" : "error.main",
                fontSize: 11,
                fontWeight: 700,
                lineHeight: 1.4,
                letterSpacing: "0.01em",
                whiteSpace: "nowrap",
              }}
            >
              <Box
                component="span"
                sx={{
                  fontSize: 12,
                  lineHeight: 1,
                  fontWeight: 800,
                }}
              >
                {isPositive ? "▲" : "▼"}
              </Box>
              {trend.text}
            </Box>
          )}
        </Stack>

        {/* Label */}
        <Typography
          sx={{
            color: "text.secondary",
            fontSize: 12,
            fontWeight: 600,
            letterSpacing: "0.02em",
            lineHeight: 1.25,
            mt: "auto",
          }}
        >
          {label}
        </Typography>

        {/* Value + unit — baseline aligned */}
        <Stack
          direction="row"
          spacing={0.6}
          sx={{
            alignItems: "baseline",
            mt: -0.25,
            minWidth: 0,
          }}
        >
          <Typography
            sx={{
              fontWeight: 700,
              color: "text.primary",
              letterSpacing: "-0.025em",
              fontSize: { xs: 24, md: 26 },
              lineHeight: 1,
              minWidth: 0,
              overflow: "hidden",
              textOverflow: "ellipsis",
              whiteSpace: "nowrap",
            }}
          >
            {value}
          </Typography>
          {unit && (
            <Typography
              sx={{
                color: "text.secondary",
                fontWeight: 600,
                fontSize: 12.5,
                lineHeight: 1,
                whiteSpace: "nowrap",
              }}
            >
              {unit}
            </Typography>
          )}
        </Stack>
      </CardContent>
    </Card>
  );
}
