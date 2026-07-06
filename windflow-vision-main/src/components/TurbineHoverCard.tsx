import { useEffect, useState } from "react";
import { Box, Button, Card, CardContent, Chip, IconButton, Stack, Typography } from "@mui/material";
import { useNavigate } from "@tanstack/react-router";
import CloseRoundedIcon from "@mui/icons-material/CloseRounded";
import FiberManualRecordIcon from "@mui/icons-material/FiberManualRecord";
import VideocamOffRoundedIcon from "@mui/icons-material/VideocamOffRounded";
import BoltRoundedIcon from "@mui/icons-material/BoltRounded";
import AirRoundedIcon from "@mui/icons-material/AirRounded";
import SpeedRoundedIcon from "@mui/icons-material/SpeedRounded";
import ThermostatRoundedIcon from "@mui/icons-material/ThermostatRounded";
import VerifiedRoundedIcon from "@mui/icons-material/VerifiedRounded";
import PlaceRoundedIcon from "@mui/icons-material/PlaceRounded";
import TrendingUpRoundedIcon from "@mui/icons-material/TrendingUpRounded";
import type { Turbine } from "@/lib/data";
import { turbineChipColor } from "@/lib/status";
import { formatUtcTimestamp } from "@/lib/format";

export function TurbineHoverCard({
  turbine,
  videoUrl,
  onClose,
}: {
  turbine: Turbine;
  videoUrl: string | null;
  onClose?: () => void;
}) {
  const [now, setNow] = useState(() => new Date());
  const navigate = useNavigate();
  useEffect(() => {
    const t = window.setInterval(() => setNow(new Date()), 1000);
    return () => window.clearInterval(t);
  }, []);

  const performancePct = Math.round(
    (turbine.power_mw / Math.max(turbine.capacity_mw, 0.01)) * 100,
  );
  const channel = `CAM-T${String(turbine.id).padStart(2, "0")}`;
  const stamp = formatUtcTimestamp(now);

  return (
    <Card
      sx={{
        boxShadow: (t) =>
          t.palette.mode === "dark"
            ? "0 18px 36px rgba(0,0,0,0.5), 0 6px 12px rgba(0,0,0,0.3)"
            : "0 18px 36px rgba(15,23,42,0.18), 0 6px 12px rgba(15,23,42,0.08)",
      }}
    >
      <CardContent sx={{ p: 1.75 }}>
        {/* Header */}
        <Stack
          direction="row"
          sx={{
            alignItems: "center",
            justifyContent: "space-between",
            mb: 1.25,
            gap: 1,
          }}
        >
          <Box sx={{ minWidth: 0 }}>
            <Typography
              variant="subtitle1"
              sx={{ fontWeight: 700, letterSpacing: "-0.01em", lineHeight: 1.1 }}
            >
              {turbine.name}
            </Typography>
            <Typography
              variant="caption"
              sx={{ color: "text.secondary", fontSize: 11 }}
            >
              {turbine.model} · ID #{String(turbine.id).padStart(2, "0")}
            </Typography>
          </Box>
          <Stack direction="row" spacing={0.5} sx={{ alignItems: "center" }}>
            <Chip
              size="small"
              label={turbine.status}
              color={turbineChipColor(turbine.status)}
              variant="outlined"
              sx={{ textTransform: "capitalize", fontWeight: 500 }}
            />
            {onClose && (
              <IconButton size="small" onClick={onClose} sx={{ p: 0.5 }}>
                <CloseRoundedIcon sx={{ fontSize: 16 }} />
              </IconButton>
            )}
          </Stack>
        </Stack>

        {/* Live camera feed */}
        <Box
          sx={{
            position: "relative",
            width: "100%",
            aspectRatio: "16 / 9",
            backgroundColor: "#000",
            borderRadius: "6px",
            overflow: "hidden",
            border: "1px solid",
            borderColor: "divider",
            mb: 1.5,
          }}
        >
          {videoUrl ? (
            <video
              key={turbine.id}
              src={videoUrl}
              autoPlay
              muted
              playsInline
              loop
              style={{
                width: "100%",
                height: "100%",
                objectFit: "cover",
                display: "block",
              }}
            />
          ) : (
            <Box
              sx={{
                position: "absolute",
                inset: 0,
                display: "grid",
                placeItems: "center",
                color: "rgba(226,232,240,0.55)",
                backgroundImage:
                  "repeating-linear-gradient(180deg, rgba(255,255,255,0.04) 0 1px, transparent 1px 3px)",
              }}
            >
              <Stack spacing={0.5} sx={{ alignItems: "center" }}>
                <VideocamOffRoundedIcon sx={{ fontSize: 22 }} />
                <Typography
                  variant="caption"
                  sx={{
                    fontFamily: "monospace",
                    letterSpacing: "0.16em",
                    fontSize: 10,
                  }}
                >
                  NO SIGNAL
                </Typography>
              </Stack>
            </Box>
          )}
          {/* REC */}
          <Stack
            direction="row"
            spacing={0.5}
            sx={{
              position: "absolute",
              top: 6,
              left: 8,
              alignItems: "center",
              color: "#FFFFFF",
              textShadow: "0 1px 3px rgba(0,0,0,0.7)",
            }}
          >
            <FiberManualRecordIcon
              sx={{
                fontSize: 9,
                color: "#FF3864",
                animation: "wfm-blink 1.2s steps(2,end) infinite",
                "@keyframes wfm-blink": {
                  "0%, 49%": { opacity: 1 },
                  "50%, 100%": { opacity: 0.2 },
                },
              }}
            />
            <Typography
              variant="caption"
              sx={{
                fontFamily: "monospace",
                fontWeight: 700,
                fontSize: 9,
                letterSpacing: "0.16em",
              }}
            >
              REC · LIVE
            </Typography>
          </Stack>
          {/* timestamp */}
          <Box
            sx={{
              position: "absolute",
              top: 6,
              right: 8,
              px: 0.5,
              py: 0.1,
              backgroundColor: "rgba(0,0,0,0.55)",
              borderRadius: "2px",
            }}
          >
            <Typography
              variant="caption"
              sx={{
                color: "#FFFFFF",
                fontFamily: "monospace",
                fontWeight: 600,
                fontSize: 9.5,
              }}
            >
              {stamp}
            </Typography>
          </Box>
          {/* channel */}
          <Box
            sx={{
              position: "absolute",
              bottom: 6,
              left: 8,
              px: 0.5,
              py: 0.1,
              backgroundColor: "rgba(0,0,0,0.55)",
              borderRadius: "2px",
            }}
          >
            <Typography
              variant="caption"
              sx={{
                color: "#FFFFFF",
                fontFamily: "monospace",
                fontWeight: 600,
                fontSize: 9.5,
              }}
            >
              {channel}
            </Typography>
          </Box>
        </Box>

        {/* KPI grid */}
        <Box
          sx={{
            display: "grid",
            gridTemplateColumns: "repeat(3, 1fr)",
            gap: 0.75,
          }}
        >
          <Kpi
            icon={BoltRoundedIcon}
            label="Power"
            value={turbine.power_mw}
            unit="MW"
          />
          <Kpi
            icon={AirRoundedIcon}
            label="Wind"
            value={turbine.wind_speed}
            unit="km/h"
          />
          <Kpi
            icon={SpeedRoundedIcon}
            label="Rotor"
            value={turbine.rpm}
            unit="RPM"
          />
          <Kpi
            icon={ThermostatRoundedIcon}
            label="Temp"
            value={turbine.temperature}
            unit="°C"
          />
          <Kpi
            icon={VerifiedRoundedIcon}
            label="Capacity"
            value={turbine.capacity_mw}
            unit="MW"
          />
          <Kpi
            icon={TrendingUpRoundedIcon}
            label="Perf"
            value={performancePct}
            unit="%"
          />
        </Box>

        {/* Location row */}
        <Stack
          direction="row"
          spacing={0.5}
          sx={{
            alignItems: "center",
            mt: 1.25,
            color: "text.secondary",
          }}
        >
          <PlaceRoundedIcon sx={{ fontSize: 13 }} />
          <Typography
            variant="caption"
            sx={{ fontFamily: "monospace", fontSize: 11 }}
          >
            {turbine.lat.toFixed(4)}, {turbine.lng.toFixed(4)}
          </Typography>
        </Stack>

        {/* CTA */}
        <Button
          fullWidth
          variant="outlined"
          size="small"
          onClick={() =>
            navigate({
              to: "/turbines/$turbineId",
              params: { turbineId: String(turbine.id) },
            })
          }
          sx={{ mt: 1.25 }}
        >
          View full details →
        </Button>
      </CardContent>
    </Card>
  );
}

function Kpi({
  icon: Icon,
  label,
  value,
  unit,
}: {
  icon: React.ElementType;
  label: string;
  value: number | string;
  unit?: string;
}) {
  return (
    <Box
      sx={{
        p: 0.75,
        borderRadius: "6px",
        border: "1px solid",
        borderColor: "divider",
        backgroundColor: (t) =>
          t.palette.mode === "dark"
            ? "rgba(226,232,240,0.04)"
            : "rgba(15,23,42,0.03)",
      }}
    >
      <Stack direction="row" spacing={0.5} sx={{ alignItems: "center", mb: 0.25 }}>
        <Icon sx={{ fontSize: 12, color: "text.secondary" }} />
        <Typography
          variant="caption"
          sx={{
            color: "text.secondary",
            fontSize: 9.5,
            textTransform: "uppercase",
            letterSpacing: "0.06em",
            fontWeight: 600,
          }}
        >
          {label}
        </Typography>
      </Stack>
      <Stack
        direction="row"
        spacing={0.25}
        sx={{ alignItems: "baseline" }}
      >
        <Typography
          variant="body2"
          sx={{
            fontWeight: 700,
            fontSize: 13.5,
            fontFamily: "ui-monospace, SFMono-Regular, Menlo, monospace",
            letterSpacing: "-0.01em",
          }}
        >
          {value}
        </Typography>
        {unit && (
          <Typography
            variant="caption"
            sx={{
              color: "text.secondary",
              fontSize: 10,
            }}
          >
            {unit}
          </Typography>
        )}
      </Stack>
    </Box>
  );
}
