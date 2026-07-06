// Compact region selector used in every page header (PageHeader actions slot).
// Reads + writes the global RegionContext so navigating between pages preserves
// the selection. A coloured dot tracks the active region — same palette the
// map uses for region halos, so the connection is obvious.

import {
  MenuItem,
  Select,
  Stack,
  useMediaQuery,
  useTheme,
} from "@mui/material";
import PublicRoundedIcon from "@mui/icons-material/PublicRounded";
import { ALL_REGIONS_ID, REGIONS, regionColor } from "@/lib/data";
import { useRegion } from "@/contexts/RegionContext";

export function RegionSelector() {
  const { regionId, setRegionId } = useRegion();
  const theme = useTheme();
  const isXs = useMediaQuery(theme.breakpoints.down("sm"));

  const dotColor =
    regionId === ALL_REGIONS_ID ? "#64748B" : regionColor(regionId);

  return (
    <Select
      size="small"
      value={regionId}
      onChange={(e) => setRegionId(e.target.value)}
      renderValue={(value) => {
          const v = value as string;
          const label =
            v === ALL_REGIONS_ID
              ? "All Regions"
              : (REGIONS.find((r) => r.id === v)?.[isXs ? "short" : "name"] ??
                "All Regions");
          return (
            <Stack
              direction="row"
              spacing={1}
              sx={{ alignItems: "center", lineHeight: 1 }}
            >
              {v === ALL_REGIONS_ID ? (
                <PublicRoundedIcon
                  sx={{ fontSize: 16, color: "text.secondary" }}
                />
              ) : (
                <span
                  style={{
                    width: 8,
                    height: 8,
                    borderRadius: "50%",
                    background: dotColor,
                    display: "inline-block",
                  }}
                />
              )}
              <span>{label}</span>
            </Stack>
          );
        }}
        sx={{
          minWidth: { xs: 150, sm: 200 },
          fontWeight: 600,
          fontSize: 13.5,
          "& .MuiSelect-select": {
            py: 0.65,
            display: "flex",
            alignItems: "center",
          },
        }}
      >
        <MenuItem value={ALL_REGIONS_ID}>
          <Stack direction="row" spacing={1} sx={{ alignItems: "center" }}>
            <PublicRoundedIcon
              sx={{ fontSize: 16, color: "text.secondary" }}
            />
            <span>All Regions</span>
          </Stack>
        </MenuItem>
        {REGIONS.map((r) => (
          <MenuItem key={r.id} value={r.id}>
            <Stack direction="row" spacing={1} sx={{ alignItems: "center" }}>
              <span
                style={{
                  width: 8,
                  height: 8,
                  borderRadius: "50%",
                  background: r.color,
                  display: "inline-block",
                }}
              />
              <span>{isXs ? r.short : r.name}</span>
            </Stack>
          </MenuItem>
        ))}
    </Select>
  );
}
