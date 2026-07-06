import { useEffect, useState } from "react";
import {
  Box,
  Card,
  CardContent,
  IconButton,
  Stack,
  Tooltip,
  Typography,
} from "@mui/material";
import FiberManualRecordIcon from "@mui/icons-material/FiberManualRecord";
import VideocamOffRoundedIcon from "@mui/icons-material/VideocamOffRounded";
import FullscreenRoundedIcon from "@mui/icons-material/FullscreenRounded";
import FullscreenExitRoundedIcon from "@mui/icons-material/FullscreenExitRounded";
import OpenInFullRoundedIcon from "@mui/icons-material/OpenInFullRounded";
import { getBackgroundVideoUrl } from "@/lib/videoStorage";
import { useFullscreen } from "@/lib/useFullscreen";
import { formatUtcTimestamp } from "@/lib/format";

type CameraDef = {
  id: string;
  label: string;
  channel: string;
};

const CAMERAS: CameraDef[] = [
  { id: "inside-room", label: "Inside Room", channel: "CH 01" },
  { id: "main-entrance", label: "Room Main Entrance", channel: "CH 02" },
  { id: "transformer-yard", label: "Transformer Yard", channel: "CH 03" },
  {
    id: "nacelle",
    label: "Top Tower Nacelle (Operational Monitoring)",
    channel: "CH 04",
  },
];

export function LiveCameraFeed({
  turbineId,
  name,
}: {
  turbineId: number;
  name: string;
}) {
  const [now, setNow] = useState(() => new Date());
  const [videoUrl, setVideoUrl] = useState<string | null>(null);
  // Ordered list of cameras; [0] is the primary tile. Clicking a secondary
  // tile swaps it into position 0.
  const [order, setOrder] = useState<CameraDef[]>(CAMERAS);
  const {
    ref: fullscreenRef,
    isFullscreen,
    toggle: toggleFullscreen,
  } = useFullscreen<HTMLDivElement>();

  useEffect(() => {
    const t = window.setInterval(() => setNow(new Date()), 1000);
    return () => window.clearInterval(t);
  }, []);

  useEffect(() => {
    let alive = true;
    let url: string | null = null;
    getBackgroundVideoUrl().then((u) => {
      if (!alive) {
        if (u) URL.revokeObjectURL(u);
        return;
      }
      if (u) {
        url = u;
        setVideoUrl(u);
      }
    });
    return () => {
      alive = false;
      if (url) URL.revokeObjectURL(url);
    };
  }, []);

  function promoteToPrimary(id: string) {
    setOrder((prev) => {
      const idx = prev.findIndex((c) => c.id === id);
      if (idx <= 0) return prev;
      const next = [...prev];
      [next[0], next[idx]] = [next[idx], next[0]];
      return next;
    });
  }

  const primary = order[0];
  const secondary = order.slice(1);
  const turbineTag = `T-${String(turbineId).padStart(2, "0")}`;
  const stamp = formatUtcTimestamp(now);

  return (
    <Card sx={{ height: "100%", display: "flex", flexDirection: "column" }} >
      <CardContent
        sx={{ flex: 1, display: "flex", flexDirection: "column", gap: 1.5 }}
      >
        {/* Header row */}
        <Stack
          direction="row"
          sx={{
            alignItems: "center",
            justifyContent: "space-between",
            gap: 1,
            flexWrap: "wrap",
          }}
        >
          <Box>
            <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
              Real-time camera feeds
            </Typography>
            <Typography
              variant="caption"
              sx={{ color: "text.secondary", fontSize: 11.5 }}
            >
              {turbineTag} · 4-channel · click any side tile to enlarge
            </Typography>
          </Box>
          <Stack direction="row" spacing={0.75} sx={{ alignItems: "center" }}>
            <Box
              sx={{
                width: 6,
                height: 6,
                borderRadius: "50%",
                bgcolor: "success.main",
                animation: "wfm-pulse 1.6s ease-in-out infinite",
                "@keyframes wfm-pulse": {
                  "0%, 100%": { opacity: 0.4 },
                  "50%": { opacity: 1 },
                },
              }}
            />
            <Typography
              variant="caption"
              sx={{
                color: "text.secondary",
                fontFamily: "monospace",
                fontSize: 11.5,
              }}
            >
              LIVE
            </Typography>
          </Stack>
        </Stack>

        {/* CSS Grid layout. The container has `aspect-ratio: 16/9` on md+ so
            it derives a definite height from its width — that height is what
            the sibling map column (with `fill`) matches. Primary tile spans
            cols 1-3 / rows 1-3; the three secondaries take col 4 individually
            so their stack always lines up with the primary's height exactly.
            On xs / sm the layout collapses to a primary on top + a 3-up strip
            of secondaries beneath, each constrained by its own aspect ratio. */}
        <Box
          sx={{
            display: "grid",
            gap: 1.25,
            minWidth: 0,
            gridTemplateColumns: {
              xs: "repeat(3, minmax(0, 1fr))",
              md: "repeat(4, minmax(0, 1fr))",
            },
            gridTemplateRows: {
              xs: "auto auto",
              md: "repeat(3, minmax(0, 1fr))",
            },
            gridTemplateAreas: {
              xs: `"primary primary primary" "s1 s2 s3"`,
              md: `"primary primary primary s1" "primary primary primary s2" "primary primary primary s3"`,
            },
            aspectRatio: { md: "16 / 9" },
          }}
        >
          <Box
            sx={{
              gridArea: "primary",
              minWidth: 0,
              minHeight: 0,
              display: "flex",
              aspectRatio: { xs: "16 / 9", md: "auto" },
            }}
          >
            <PrimaryTile
              camera={primary}
              videoUrl={videoUrl}
              turbineName={name}
              turbineTag={turbineTag}
              stamp={stamp}
              fullscreenRef={fullscreenRef}
              isFullscreen={isFullscreen}
              onToggleFullscreen={toggleFullscreen}
            />
          </Box>
          {secondary.map((cam, i) => (
            <Box
              key={cam.id}
              sx={{
                gridArea: `s${i + 1}`,
                minWidth: 0,
                minHeight: 0,
                display: "flex",
                aspectRatio: { xs: "16 / 9", md: "auto" },
              }}
            >
              <SecondaryTile
                camera={cam}
                videoUrl={videoUrl}
                onPromote={() => promoteToPrimary(cam.id)}
              />
            </Box>
          ))}
        </Box>

        {/* Footer summary */}
        <Stack
          direction="row"
          sx={{
            justifyContent: "space-between",
            alignItems: "center",
            mt: 0.5,
          }}
        >
          <Typography
            variant="caption"
            sx={{ color: "text.secondary", fontSize: 11.5 }}
          >
            {videoUrl
              ? "Live · streaming from on-site DVR"
              : "No feed configured · upload a video in Settings"}
          </Typography>
          <Typography
            variant="caption"
            sx={{
              color: "text.secondary",
              fontSize: 11.5,
              fontFamily: "monospace",
            }}
          >
            1080p · 24 fps · H.264
          </Typography>
        </Stack>
      </CardContent>
    </Card>
  );
}

// ---------------------------------------------------------------------------
// Primary tile — big, with full HUD (REC, timestamp, channel, signal, fullscreen)
// ---------------------------------------------------------------------------

function PrimaryTile({
  camera,
  videoUrl,
  turbineName,
  turbineTag,
  stamp,
  fullscreenRef,
  isFullscreen,
  onToggleFullscreen,
}: {
  camera: CameraDef;
  videoUrl: string | null;
  turbineName: string;
  turbineTag: string;
  stamp: string;
  fullscreenRef: React.RefObject<HTMLDivElement | null>;
  isFullscreen: boolean;
  onToggleFullscreen: () => void;
}) {
  return (
    <Box
      ref={fullscreenRef}
      sx={{
        position: "relative",
        width: "100%",
        height: isFullscreen ? "100vh" : "100%",
        backgroundColor: "#000",
        borderRadius: isFullscreen ? 0 : "4px",
        overflow: "hidden",
        border: isFullscreen ? 0 : "1px solid",
        borderColor: "divider",
      }}
    >
      <VideoOrPlaceholder videoUrl={videoUrl} />

      {/* HUD — REC */}
      <Stack
        direction="row"
        spacing={0.75}
        sx={{
          position: "absolute",
          top: 10,
          left: 12,
          alignItems: "center",
          color: "#FFFFFF",
          textShadow: "0 1px 3px rgba(0,0,0,0.7)",
        }}
      >
        <FiberManualRecordIcon
          sx={{
            fontSize: 11,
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
            letterSpacing: "0.14em",
            fontSize: 11,
          }}
        >
          REC · LIVE
        </Typography>
      </Stack>

      {/* HUD — timestamp + fullscreen */}
      <Stack
        direction="row"
        spacing={0.5}
        sx={{
          position: "absolute",
          top: 10,
          right: 12,
          alignItems: "center",
        }}
      >
        <Box
          sx={{
            px: 0.85,
            py: 0.25,
            backgroundColor: "rgba(0,0,0,0.55)",
            borderRadius: "3px",
          }}
        >
          <Typography
            variant="caption"
            sx={{
              color: "#FFFFFF",
              fontFamily: "monospace",
              fontWeight: 600,
              fontSize: 11,
              letterSpacing: "0.04em",
            }}
          >
            {stamp}
          </Typography>
        </Box>
        <Tooltip title={isFullscreen ? "Exit fullscreen" : "Fullscreen"}>
          <IconButton
            size="small"
            onClick={onToggleFullscreen}
            sx={{
              p: 0.5,
              backgroundColor: "rgba(0,0,0,0.55)",
              color: "#FFFFFF",
              borderRadius: "3px",
              "&:hover": { backgroundColor: "rgba(0,0,0,0.75)" },
            }}
          >
            {isFullscreen ? (
              <FullscreenExitRoundedIcon sx={{ fontSize: 14 }} />
            ) : (
              <FullscreenRoundedIcon sx={{ fontSize: 14 }} />
            )}
          </IconButton>
        </Tooltip>
      </Stack>

      {/* HUD — camera label + turbine */}
      <Box
        sx={{
          position: "absolute",
          bottom: 10,
          left: 12,
          px: 0.85,
          py: 0.35,
          backgroundColor: "rgba(0,0,0,0.55)",
          borderRadius: "3px",
          maxWidth: "calc(100% - 110px)",
        }}
      >
        <Typography
          variant="caption"
          sx={{
            color: "#FFFFFF",
            fontFamily: "monospace",
            fontWeight: 700,
            fontSize: 11,
            letterSpacing: "0.04em",
            display: "block",
            lineHeight: 1.1,
            whiteSpace: "nowrap",
            overflow: "hidden",
            textOverflow: "ellipsis",
          }}
        >
          {camera.label.toUpperCase()}
        </Typography>
        <Typography
          variant="caption"
          sx={{
            color: "rgba(255,255,255,0.7)",
            fontFamily: "monospace",
            fontSize: 9.5,
            letterSpacing: "0.06em",
          }}
        >
          {turbineTag} · {camera.channel} · {turbineName.toUpperCase()}
        </Typography>
      </Box>

      {/* HUD — signal bars */}
      <Stack
        direction="row"
        spacing={0.25}
        sx={{
          position: "absolute",
          bottom: 10,
          right: 12,
          alignItems: "flex-end",
          height: 14,
          px: 0.85,
          py: 0.25,
          backgroundColor: "rgba(0,0,0,0.55)",
          borderRadius: "3px",
        }}
      >
        {[3, 6, 9, 12].map((h, i) => (
          <Box
            key={i}
            sx={{
              width: 2.5,
              height: h,
              bgcolor: "#FFFFFF",
              opacity: i < 3 ? 1 : 0.35,
            }}
          />
        ))}
      </Stack>
    </Box>
  );
}

// ---------------------------------------------------------------------------
// Secondary tile — small, click to swap into primary. Lighter HUD.
// ---------------------------------------------------------------------------

function SecondaryTile({
  camera,
  videoUrl,
  onPromote,
}: {
  camera: CameraDef;
  videoUrl: string | null;
  onPromote: () => void;
}) {
  return (
    <Box
      onClick={onPromote}
      role="button"
      tabIndex={0}
      onKeyDown={(e) => {
        if (e.key === "Enter" || e.key === " ") {
          e.preventDefault();
          onPromote();
        }
      }}
      sx={{
        position: "relative",
        width: "100%",
        height: "100%",
        backgroundColor: "#000",
        borderRadius: "6px",
        overflow: "hidden",
        border: "1px solid",
        borderColor: "divider",
        cursor: "pointer",
        transition: "border-color 140ms ease, transform 140ms ease",
        "&:hover": {
          borderColor: "primary.main",
          "& .wfm-promote-cue": { opacity: 1 },
        },
        "&:focus-visible": {
          outline: "2px solid",
          outlineColor: "primary.main",
          outlineOffset: 2,
        },
      }}
    >
      <VideoOrPlaceholder videoUrl={videoUrl} muted />
      {/* Tiny REC dot */}
      <Box
        sx={{
          position: "absolute",
          top: 6,
          left: 8,
          display: "flex",
          alignItems: "center",
          gap: 0.5,
        }}
      >
        <FiberManualRecordIcon
          sx={{
            fontSize: 8,
            color: "#FF3864",
            animation: "wfm-blink 1.2s steps(2,end) infinite",
          }}
        />
        <Typography
          variant="caption"
          sx={{
            color: "#FFFFFF",
            fontFamily: "monospace",
            fontWeight: 700,
            fontSize: 9,
            letterSpacing: "0.12em",
            textShadow: "0 1px 2px rgba(0,0,0,0.7)",
          }}
        >
          {camera.channel}
        </Typography>
      </Box>

      {/* Camera label */}
      <Box
        sx={{
          position: "absolute",
          bottom: 6,
          left: 8,
          right: 8,
          px: 0.5,
          py: 0.25,
          backgroundColor: "rgba(0,0,0,0.55)",
          borderRadius: "3px",
        }}
      >
        <Typography
          variant="caption"
          sx={{
            color: "#FFFFFF",
            fontFamily: "monospace",
            fontWeight: 600,
            fontSize: 10,
            letterSpacing: "0.04em",
            whiteSpace: "nowrap",
            overflow: "hidden",
            textOverflow: "ellipsis",
            display: "block",
          }}
        >
          {camera.label.toUpperCase()}
        </Typography>
      </Box>

      {/* Promote cue */}
      <Box
        className="wfm-promote-cue"
        sx={{
          position: "absolute",
          top: 6,
          right: 6,
          display: "grid",
          placeItems: "center",
          width: 22,
          height: 22,
          borderRadius: "4px",
          backgroundColor: "rgba(0,0,0,0.55)",
          color: "#FFFFFF",
          opacity: 0,
          transition: "opacity 140ms ease",
        }}
      >
      </Box>
    </Box>
  );
}

// ---------------------------------------------------------------------------
// Video element with NO-SIGNAL placeholder when no source is uploaded.
// ---------------------------------------------------------------------------

function VideoOrPlaceholder({
  videoUrl,
  muted = true,
}: {
  videoUrl: string | null;
  muted?: boolean;
}) {
  if (videoUrl) {
    return (
      <video
        src={videoUrl}
        autoPlay
        muted={muted}
        playsInline
        loop
        style={{
          width: "100%",
          height: "100%",
          objectFit: "cover",
          display: "block",
        }}
      />
    );
  }
  return (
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
        <VideocamOffRoundedIcon sx={{ fontSize: 24 }} />
        <Typography
          variant="caption"
          sx={{
            fontFamily: "monospace",
            letterSpacing: "0.16em",
            fontWeight: 600,
            fontSize: 10,
          }}
        >
          NO SIGNAL
        </Typography>
      </Stack>
    </Box>
  );
}
