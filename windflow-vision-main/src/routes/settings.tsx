import { createFileRoute } from "@tanstack/react-router";
import {
  Card,
  CardContent,
  Grid,
  Stack,
  Typography,
  Switch,
  Divider,
  TextField,
  Button,
  FormControlLabel,
  MenuItem,
  Box,
  Alert,
} from "@mui/material";
import VideoLibraryRoundedIcon from "@mui/icons-material/VideoLibraryRounded";
import DeleteOutlineRoundedIcon from "@mui/icons-material/DeleteOutlineRounded";
import { useEffect, useRef, useState } from "react";
import { PageHeader } from "@/components/PageHeader";
import { useThemeMode } from "@/contexts/ThemeModeContext";
import { usePreferences } from "@/contexts/PreferencesContext";
import { formatBytes } from "@/lib/format";
import {
  clearBackgroundVideo,
  getBackgroundVideoMeta,
  saveBackgroundVideo,
  type VideoMeta,
} from "@/lib/videoStorage";

export const Route = createFileRoute("/settings")({
  head: () => ({ meta: [{ title: "Settings — Chennai WindOps" }] }),
  component: SettingsPage,
});


function SettingsPage() {
  const { mode, toggle } = useThemeMode();
  const { prefs, update, updateNotification, reset } = usePreferences();
  const fileRef = useRef<HTMLInputElement>(null);
  const [videoMeta, setVideoMeta] = useState<VideoMeta | null>(null);
  const [videoBusy, setVideoBusy] = useState(false);
  const [videoError, setVideoError] = useState<string | null>(null);

  useEffect(() => {
    getBackgroundVideoMeta().then(setVideoMeta);
  }, []);

  async function onVideoChange(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    e.target.value = "";
    if (!file) return;
    setVideoError(null);
    if (!file.type.startsWith("video/")) {
      setVideoError("Selected file is not a video.");
      return;
    }
    if (file.size > 200 * 1024 * 1024) {
      setVideoError("Video is larger than 200 MB — pick something smaller.");
      return;
    }
    setVideoBusy(true);
    try {
      await saveBackgroundVideo(file);
      setVideoMeta({ name: file.name, size: file.size, type: file.type });
      try {
        sessionStorage.removeItem("windflow-bg-intro-played");
      } catch {
        /* sessionStorage blocked — fine */
      }
    } catch {
      setVideoError("Couldn't save the video. Browser storage may be full.");
    } finally {
      setVideoBusy(false);
    }
  }

  async function onVideoRemove() {
    setVideoBusy(true);
    try {
      await clearBackgroundVideo();
      setVideoMeta(null);
      try {
        sessionStorage.removeItem("windflow-bg-intro-played");
      } catch {
        /* ignore */
      }
    } finally {
      setVideoBusy(false);
    }
  }

  return (
    <>
      <PageHeader title="Settings" subtitle="Preferences, units & integrations" />
      <Grid
        container
        spacing={{ xs: 1.5, md: 2.5 }}
        sx={{ alignItems: "stretch" }}
      >
        <Grid size={{ xs: 12, md: 6 }} sx={{ display: "flex" }}>
          <Card sx={{ height: "100%", width: "100%" }}>
            <CardContent>
              <Typography variant="h6" sx={{ fontWeight: 700, mb: 2 }}>
                Appearance
              </Typography>
              <FormControlLabel
                control={<Switch checked={mode === "dark"} onChange={toggle} />}
                label={`Dark mode (${mode === "dark" ? "on" : "off"})`}
              />
              <Divider sx={{ my: 2 }} />
              <TextField
                fullWidth
                select
                label="Accent"
                value={prefs.accent}
                onChange={(e) => update("accent", e.target.value as typeof prefs.accent)}
                sx={{ mb: 2 }}
              >
                <MenuItem value="teal">Teal</MenuItem>
                <MenuItem value="slate">Slate</MenuItem>
                <MenuItem value="blue">Blue</MenuItem>
              </TextField>
              <TextField
                fullWidth
                select
                label="Density"
                value={prefs.density}
                onChange={(e) =>
                  update("density", e.target.value as typeof prefs.density)
                }
              >
                <MenuItem value="comfortable">Comfortable</MenuItem>
                <MenuItem value="compact">Compact</MenuItem>
              </TextField>
            </CardContent>
          </Card>
        </Grid>

        <Grid size={{ xs: 12, md: 6 }} sx={{ display: "flex" }}>
          <Card sx={{ height: "100%", width: "100%" }}>
            <CardContent>
              <Typography variant="h6" sx={{ fontWeight: 700, mb: 2 }}>
                Units
              </Typography>
              <TextField
                fullWidth
                select
                label="Wind speed"
                value={prefs.windUnit}
                onChange={(e) =>
                  update("windUnit", e.target.value as typeof prefs.windUnit)
                }
                sx={{ mb: 2 }}
              >
                <MenuItem value="kmh">km/h</MenuItem>
                <MenuItem value="mph">mph</MenuItem>
                <MenuItem value="ms">m/s</MenuItem>
              </TextField>
              <TextField
                fullWidth
                select
                label="Temperature"
                value={prefs.tempUnit}
                onChange={(e) =>
                  update("tempUnit", e.target.value as typeof prefs.tempUnit)
                }
                sx={{ mb: 2 }}
              >
                <MenuItem value="c">Celsius (°C)</MenuItem>
                <MenuItem value="f">Fahrenheit (°F)</MenuItem>
              </TextField>
              <TextField
                fullWidth
                select
                label="Power"
                value={prefs.powerUnit}
                onChange={(e) =>
                  update("powerUnit", e.target.value as typeof prefs.powerUnit)
                }
              >
                <MenuItem value="mw">MW</MenuItem>
                <MenuItem value="kw">kW</MenuItem>
              </TextField>
            </CardContent>
          </Card>
        </Grid>

        <Grid size={{ xs: 12, md: 6 }} sx={{ display: "flex" }}>
          <Card sx={{ height: "100%", width: "100%" }}>
            <CardContent>
              <Stack
                direction="row"
                sx={{
                  alignItems: "center",
                  justifyContent: "space-between",
                  mb: 1.5,
                }}
              >
                <Typography variant="h6" sx={{ fontWeight: 700 }}>
                  Intro background video
                </Typography>
                <VideoLibraryRoundedIcon
                  sx={{ color: "text.secondary", fontSize: 20 }}
                />
              </Stack>
              <Typography
                variant="body2"
                sx={{ color: "text.secondary", mb: 2 }}
              >
                Upload a short MP4/WebM clip — it'll play as a full-screen intro
                the next time the site loads, and double as the placeholder feed
                on turbine detail pages.
              </Typography>

              {videoMeta ? (
                <Box
                  sx={{
                    p: 1.5,
                    borderRadius: "6px",
                    border: "1px solid",
                    borderColor: "divider",
                    mb: 1.5,
                  }}
                >
                  <Stack
                    direction="row"
                    sx={{
                      alignItems: "center",
                      justifyContent: "space-between",
                      gap: 1,
                    }}
                  >
                    <Box sx={{ minWidth: 0, flex: 1 }}>
                      <Typography
                        variant="body2"
                        sx={{
                          fontWeight: 600,
                          overflow: "hidden",
                          textOverflow: "ellipsis",
                          whiteSpace: "nowrap",
                        }}
                      >
                        {videoMeta.name}
                      </Typography>
                      <Typography
                        variant="caption"
                        sx={{ color: "text.secondary" }}
                      >
                        {formatBytes(videoMeta.size)} ·{" "}
                        {videoMeta.type || "video"}
                      </Typography>
                    </Box>
                    <Button
                      size="small"
                      color="error"
                      startIcon={<DeleteOutlineRoundedIcon />}
                      onClick={onVideoRemove}
                      disabled={videoBusy}
                    >
                      Remove
                    </Button>
                  </Stack>
                </Box>
              ) : (
                <Box
                  sx={{
                    p: 2,
                    borderRadius: "6px",
                    border: "1px dashed",
                    borderColor: "divider",
                    textAlign: "center",
                    color: "text.secondary",
                    mb: 1.5,
                  }}
                >
                  <Typography variant="caption">
                    No video selected — falls back to the static loading screen.
                  </Typography>
                </Box>
              )}

              <input
                ref={fileRef}
                type="file"
                accept="video/*"
                onChange={onVideoChange}
                style={{ display: "none" }}
              />
              <Stack direction="row" spacing={1}>
                <Button
                  variant="contained"
                  onClick={() => fileRef.current?.click()}
                  disabled={videoBusy}
                >
                  {videoMeta ? "Replace video" : "Upload video"}
                </Button>
              </Stack>

              {videoError && (
                <Alert severity="error" sx={{ mt: 1.5 }}>
                  {videoError}
                </Alert>
              )}
            </CardContent>
          </Card>
        </Grid>

        <Grid size={{ xs: 12, md: 6 }} sx={{ display: "flex" }}>
          <Card sx={{ height: "100%", width: "100%" }}>
            <CardContent>
              <Typography variant="h6" sx={{ fontWeight: 700, mb: 2 }}>
                Notifications
              </Typography>
              <FormControlLabel
                control={
                  <Switch
                    checked={prefs.notifications.criticalAlarms}
                    onChange={(e) =>
                      updateNotification("criticalAlarms", e.target.checked)
                    }
                  />
                }
                label="Critical alarms (email)"
              />
              <FormControlLabel
                control={
                  <Switch
                    checked={prefs.notifications.maintenance}
                    onChange={(e) =>
                      updateNotification("maintenance", e.target.checked)
                    }
                  />
                }
                label="Maintenance reminders"
              />
              <FormControlLabel
                control={
                  <Switch
                    checked={prefs.notifications.digest}
                    onChange={(e) =>
                      updateNotification("digest", e.target.checked)
                    }
                  />
                }
                label="Daily production digest"
              />
              <FormControlLabel
                control={
                  <Switch
                    checked={prefs.notifications.weather}
                    onChange={(e) =>
                      updateNotification("weather", e.target.checked)
                    }
                  />
                }
                label="Weather warnings (SMS)"
              />
              <Box sx={{ mt: 2 }}>
                <Button size="small" onClick={reset} variant="outlined">
                  Reset to defaults
                </Button>
              </Box>
            </CardContent>
          </Card>
        </Grid>

        <Grid size={{ xs: 12, md: 6 }} sx={{ display: "flex" }}>
          <Card sx={{ height: "100%", width: "100%" }}>
            <CardContent>
              <Typography variant="h6" sx={{ fontWeight: 700, mb: 2 }}>
                Integrations
              </Typography>
              <Stack spacing={1.5}>
                <Box sx={{ p: 2, borderRadius: '8px', border: "1px dashed", borderColor: "divider" }}>
                  <Stack
                    direction="row"
                    sx={{ alignItems: "center", justifyContent: "space-between" }}
                  >
                    <Box>
                      <Typography variant="body1" sx={{ fontWeight: 700 }}>
                        Google Maps
                      </Typography>
                      <Typography variant="caption" sx={{ color: "text.secondary" }}>
                        Replace map placeholder with satellite tiles + markers.
                      </Typography>
                    </Box>
                    <Button variant="outlined">Connect</Button>
                  </Stack>
                </Box>
                <Box sx={{ p: 2, borderRadius: '8px', border: "1px dashed", borderColor: "divider" }}>
                  <Stack
                    direction="row"
                    sx={{ alignItems: "center", justifyContent: "space-between" }}
                  >
                    <Box>
                      <Typography variant="body1" sx={{ fontWeight: 700 }}>
                        SCADA Endpoint
                      </Typography>
                      <Typography variant="caption" sx={{ color: "text.secondary" }}>
                        Stream live telemetry from turbines.
                      </Typography>
                    </Box>
                    <Button variant="outlined">Configure</Button>
                  </Stack>
                </Box>
              </Stack>
            </CardContent>
          </Card>
        </Grid>
      </Grid>
    </>
  );
}
