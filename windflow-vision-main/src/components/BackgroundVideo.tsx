import { useCallback, useEffect, useRef, useState } from "react";
import { Box, Button, Stack, Typography } from "@mui/material";
import { getBackgroundVideoUrl } from "@/lib/videoStorage";

const SESSION_KEY = "windflow-bg-intro-played";

export function BackgroundVideo() {
  const [url, setUrl] = useState<string | null>(null);
  const [show, setShow] = useState(false);
  const [fading, setFading] = useState(false);
  const videoRef = useRef<HTMLVideoElement>(null);
  const objectUrlRef = useRef<string | null>(null);

  useEffect(() => {
    if (typeof window === "undefined") return;
    if (sessionStorage.getItem(SESSION_KEY) === "1") return;

    let alive = true;
    getBackgroundVideoUrl().then((u) => {
      if (!alive) {
        if (u) URL.revokeObjectURL(u);
        return;
      }
      if (u) {
        objectUrlRef.current = u;
        setUrl(u);
        setShow(true);
      }
    });

    return () => {
      alive = false;
      if (objectUrlRef.current) {
        URL.revokeObjectURL(objectUrlRef.current);
        objectUrlRef.current = null;
      }
    };
  }, []);

  const dismiss = useCallback(() => {
    setFading(true);
    try {
      sessionStorage.setItem(SESSION_KEY, "1");
    } catch {
      /* sessionStorage blocked — ignore */
    }
    window.setTimeout(() => {
      setShow(false);
      if (objectUrlRef.current) {
        URL.revokeObjectURL(objectUrlRef.current);
        objectUrlRef.current = null;
      }
    }, 600);
  }, []);

  // Auto-dismiss as a safety net if the video never fires `ended` (e.g. user
  // uploaded a 30-min film). Keep the intro under 12 s regardless.
  useEffect(() => {
    if (!show) return;
    const t = window.setTimeout(dismiss, 12_000);
    return () => window.clearTimeout(t);
  }, [show, dismiss]);

  if (!show || !url) return null;

  return (
    <Box
      sx={{
        position: "fixed",
        inset: 0,
        zIndex: 9500,
        backgroundColor: "#000",
        display: "grid",
        placeItems: "center",
        opacity: fading ? 0 : 1,
        transition: "opacity 600ms ease",
        cursor: "pointer",
      }}
      onClick={dismiss}
    >
      <video
        ref={videoRef}
        src={url}
        autoPlay
        muted
        playsInline
        onEnded={dismiss}
        onError={dismiss}
        style={{ width: "100%", height: "100%", objectFit: "cover" }}
      />
      <Box
        sx={{
          position: "absolute",
          inset: 0,
          background:
            "linear-gradient(180deg, rgba(0,0,0,0.35) 0%, rgba(0,0,0,0.1) 35%, rgba(0,0,0,0.6) 100%)",
          pointerEvents: "none",
        }}
      />
      <Box
        sx={{
          position: "absolute",
          top: 24,
          right: 24,
          zIndex: 1,
        }}
      >
        <Button
          variant="contained"
          size="small"
          onClick={(e) => {
            e.stopPropagation();
            dismiss();
          }}
          sx={{
            backgroundColor: "rgba(255,255,255,0.92)",
            color: "#0F172A",
            "&:hover": { backgroundColor: "#FFFFFF" },
          }}
        >
          Skip
        </Button>
      </Box>
      <Stack
        spacing={0.5}
        sx={{
          position: "absolute",
          bottom: 40,
          left: 0,
          right: 0,
          alignItems: "center",
          color: "#FFFFFF",
          textShadow: "0 2px 14px rgba(0,0,0,0.45)",
          pointerEvents: "none",
        }}
      >
        <Typography
          variant="h5"
          sx={{ fontWeight: 700, letterSpacing: "-0.015em" }}
        >
          Chennai WindOps
        </Typography>
        <Typography variant="caption" sx={{ opacity: 0.85, fontSize: 12 }}>
          Operations dashboard · Loading
        </Typography>
      </Stack>
    </Box>
  );
}
