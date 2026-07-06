import { useEffect, useRef, useState } from "react";
import { Box, CircularProgress, Stack, Typography } from "@mui/material";
import CycloneIcon from '@mui/icons-material/Cyclone';
import { getBackgroundVideoUrl } from "@/lib/videoStorage";

export function PageLoading({
  label = "Loading…",
  fullscreen = false,
}: {
  label?: string;
  fullscreen?: boolean;
}) {
  // If the user has uploaded a background video, play it muted/looped behind
  // the spinner during data-loading delays. Falls back to a quiet gradient.
  const [videoUrl, setVideoUrl] = useState<string | null>(null);
  const urlRef = useRef<string | null>(null);

  useEffect(() => {
    let alive = true;
    getBackgroundVideoUrl().then((u) => {
      if (!alive) {
        if (u) URL.revokeObjectURL(u);
        return;
      }
      if (u) {
        urlRef.current = u;
        setVideoUrl(u);
      }
    });
    return () => {
      alive = false;
      if (urlRef.current) {
        URL.revokeObjectURL(urlRef.current);
        urlRef.current = null;
      }
    };
  }, []);
  return (
    <Box
      sx={{
        display: "flex",
        flexDirection: "column",
        alignItems: "center",
        justifyContent: "center",
        gap: 2.5,
        overflow: "hidden",
        ...(fullscreen
          ? {
            position: "fixed",
            inset: 0,
            backgroundColor: "background.default",
            zIndex: 9000,
          }
          : { position: "relative", minHeight: "60vh", width: "100%" }),
      }}
    >
      {videoUrl && (
        <>
          <Box
            component="video"
            src={videoUrl}
            autoPlay
            muted
            playsInline
            loop
            sx={{
              position: "absolute",
              inset: 0,
              width: "100%",
              height: "100%",
              objectFit: "cover",
              opacity: 0.35,
              zIndex: 0,
              pointerEvents: "none",
            }}
          />
          <Box
            sx={{
              position: "absolute",
              inset: 0,
              background: (t) =>
                t.palette.mode === "dark"
                  ? "radial-gradient(circle, rgba(11,16,24,0.55) 0%, rgba(11,16,24,0.85) 100%)"
                  : "radial-gradient(circle, rgba(248,250,252,0.55) 0%, rgba(248,250,252,0.85) 100%)",
              zIndex: 0,
              pointerEvents: "none",
            }}
          />
        </>
      )}
      <Box
        sx={{
          position: "relative",
          zIndex: 1,
          width: 76,
          height: 76,
          display: "grid",
          placeItems: "center",
        }}
      >
        <CircularProgress
          size={76}
          thickness={2}
          sx={{
            color: "primary.main",
            position: "absolute",
            opacity: 0.4,
          }}
          variant="indeterminate"
        />
        <Box
          sx={{
            position: "absolute",
            inset: 0,
            display: "grid",
            placeItems: "center",
            color: "primary.main",
            animation: "wfm-spin 3.2s linear infinite",
            "@keyframes wfm-spin": {
              "0%": { transform: "rotate(0deg)" },
              "100%": { transform: "rotate(360deg)" },
            },
          }}
        >
          <CycloneIcon sx={{ fontSize: 32 }} />
        </Box>
      </Box>
      <Stack
        spacing={0.5}
        sx={{ alignItems: "center", position: "relative", zIndex: 1 }}
      >
        <Typography
          variant="subtitle1"
          sx={{ fontWeight: 700, letterSpacing: "-0.01em" }}
        >
          Chennai WindOps
        </Typography>
        <Typography
          variant="caption"
          sx={{
            color: "text.secondary",
            fontSize: 12,
            display: "inline-flex",
            alignItems: "baseline",
            "& .wfm-dots::after": {
              content: '""',
              display: "inline-block",
              animation: "wfm-dots 1.4s steps(4, end) infinite",
              "@keyframes wfm-dots": {
                "0%": { content: '""' },
                "25%": { content: '"."' },
                "50%": { content: '".."' },
                "75%": { content: '"..."' },
                "100%": { content: '""' },
              },
            },
          }}
        >
          {label}
          <Box component="span" className="wfm-dots" />
        </Typography>
      </Stack>
    </Box>
  );
}
