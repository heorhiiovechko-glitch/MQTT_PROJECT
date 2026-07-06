// Compact button group letting the user choose a time range for a chart.
// Pairs with `useFleetSeries` which understands the same RangeId set.

import { ToggleButton, ToggleButtonGroup } from "@mui/material";
import { RANGES, type RangeId } from "@/lib/data";

export function RangeControls({
  value,
  onChange,
  size = "small",
}: {
  value: RangeId;
  onChange: (next: RangeId) => void;
  size?: "small" | "medium";
}) {
  return (
    <ToggleButtonGroup
      value={value}
      exclusive
      size={size}
      onChange={(_, next: RangeId | null) => next && onChange(next)}
      sx={{
        "& .MuiToggleButton-root": {
          px: 1.25,
          py: 0.25,
          fontSize: 11.5,
          fontWeight: 600,
          textTransform: "none",
          color: "text.secondary",
          border: "1px solid",
          borderColor: "divider",
          "&.Mui-selected": {
            color: "primary.main",
            backgroundColor: (t) =>
              t.palette.mode === "dark"
                ? "rgba(13,148,136,0.16)"
                : "rgba(13,148,136,0.10)",
            borderColor: "primary.main",
          },
        },
      }}
    >
      {(Object.keys(RANGES) as RangeId[]).map((id) => (
        <ToggleButton key={id} value={id}>
          {RANGES[id].label}
        </ToggleButton>
      ))}
    </ToggleButtonGroup>
  );
}
