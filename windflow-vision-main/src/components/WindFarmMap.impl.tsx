import { useEffect, useMemo, useRef, useState } from "react";
import {
  Box,
  Card,
  CardContent,
  Stack,
  Typography,
  Skeleton,
  IconButton,
  ToggleButton,
  ToggleButtonGroup,
  Tooltip,
  useTheme,
} from "@mui/material";
import MapRoundedIcon from "@mui/icons-material/MapRounded";
import SatelliteAltRoundedIcon from "@mui/icons-material/SatelliteAltRounded";
import ThermostatRoundedIcon from "@mui/icons-material/ThermostatRounded";
import AirRoundedIcon from "@mui/icons-material/AirRounded";
import FullscreenRoundedIcon from "@mui/icons-material/FullscreenRounded";
import FullscreenExitRoundedIcon from "@mui/icons-material/FullscreenExitRounded";
import { useFullscreen } from "@/lib/useFullscreen";
import { useNavigate } from "@tanstack/react-router";
import {
  MapContainer,
  TileLayer,
  Marker,
  Tooltip as LeafletTooltip,
  useMap,
} from "react-leaflet";
import L, { type Map as LeafletMap } from "leaflet";
import "leaflet/dist/leaflet.css";
import type { Turbine } from "@/lib/data";
import { REGIONS } from "@/lib/data";
import { TURBINE_STATUS_HEX, turbineColor } from "@/lib/status";
import { WeatherOverlay, WeatherLegend } from "./WeatherOverlay";

// Kannupothai — Radhapuram / Panagudi wind corridor, Tirunelveli district, Tamil Nadu.
const DEFAULT_CENTER: [number, number] = [8.4, 77.65];

// Pan/zoom is clamped to mainland India + island territories (Andaman &
// Nicobar to the east, Lakshadweep to the west). A small margin is added so
// the country's edges aren't flush against the viewport border. The user can
// never scroll away to another part of the world.
const INDIA_BOUNDS: [[number, number], [number, number]] = [
  [5.5, 67.0], // south-west (below Kanyakumari / Lakshadweep)
  [37.5, 98.0], // north-east (Kashmir / Arunachal / Andaman & Nicobar)
];

// Classic teardrop location-marker pin, status-coloured. Sized 0.9× the
// original wind-turbine glyph (28×32 → 25×29) so dense clusters stay readable
// once the user zooms in. The tip of the teardrop sits at the marker's
// geographic coordinate.
function makeTurbineIcon(color: string): L.DivIcon {
  const w = 25; // 28 × 0.9 ≈ 25
  const h = 29; // 32 × 0.9 ≈ 29
  const stroke = "#FFFFFF";
  // Drawn in a 24×38 viewBox: a head circle at (12,14) with a tapered tail
  // that closes at (12,38) so the tip touches the anchor point.
  const svg = `<svg viewBox="0 0 24 38" width="${w}" height="${h}" xmlns="http://www.w3.org/2000/svg">
    <g fill="${color}" stroke="${stroke}" stroke-width="1.4" stroke-linejoin="round">
      <!-- Teardrop: arc at the top, two curves meeting at the tip (12,38) -->
      <path d="M12 1
               C 5.4 1, 1 6, 1 12.5
               C 1 18.5, 6 23, 12 38
               C 18 23, 23 18.5, 23 12.5
               C 23 6, 18.6 1, 12 1 Z"/>
    </g>
    <!-- Inner white dot for contrast against the coloured head -->
    <circle cx="12" cy="13" r="4" fill="#FFFFFF"/>
  </svg>`;
  return L.divIcon({
    className: "wfm-place-pin",
    iconSize: [w, h],
    iconAnchor: [w / 2, h],
    tooltipAnchor: [0, -h + 4],
    html: svg,
  });
}

type LayerView = "admin" | "satellite" | "temperature" | "wind";

// Climate modes desaturate the tiles slightly so the canvas overlay (heatmap
// or arrows) reads as the primary information layer.
const VIEW_FILTER: Record<LayerView, string | undefined> = {
  admin: undefined,
  satellite: undefined,
  temperature: "saturate(0.55) brightness(1.04)",
  wind: "saturate(0.6) brightness(1.02)",
};

// Administrative — political boundaries, roads, place names. OpenStreetMap standard.
// `maxNativeZoom` is the deepest level the provider actually serves; beyond that
// Leaflet keeps zooming by upscaling the deepest tiles instead of returning 404,
// so the user can keep diving in past the tile cap to inspect individual pins.
const ADMIN_TILES = {
  url: "https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png",
  subdomains: ["a", "b", "c"],
  attribution:
    '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
  maxZoom: 23,
  maxNativeZoom: 19,
};
// Satellite — hybrid imagery (imagery + labels/roads in a single layer).
const SATELLITE_TILES = {
  url: "https://mt{s}.google.com/vt/lyrs=y&hl=en&x={x}&y={y}&z={z}",
  subdomains: ["0", "1", "2", "3"],
  attribution: "Imagery &copy; Google",
  maxZoom: 23,
  maxNativeZoom: 20,
};

function ViewSync({ center, zoom }: { center: [number, number]; zoom: number }) {
  const map = useMap();
  useEffect(() => {
    // Smooth fly to the new region — much nicer than a hard setView on change.
    map.flyTo(center, zoom, { duration: 0.8 });
  }, [map, center[0], center[1], zoom]);
  return null;
}

function FitToTurbines({ points }: { points: [number, number][] }) {
  const map = useMap();
  useEffect(() => {
    if (points.length < 2) return;
    const lats = points.map((p) => p[0]);
    const lngs = points.map((p) => p[1]);
    const bounds: [[number, number], [number, number]] = [
      [Math.min(...lats), Math.min(...lngs)],
      [Math.max(...lats), Math.max(...lngs)],
    ];
    map.fitBounds(bounds, { padding: [40, 40], maxZoom: 18 });
  }, [map, JSON.stringify(points)]);
  return null;
}

// ---- Region overlay --------------------------------------------------------
// Draws one translucent disc and a label per region so users can see how the
// ~1k generators are grouped into three distinct sites. Renders into a custom
// pane that sits below markers so the pins stay clickable on top.

const REGION_PANE = "wfm-region-pane";
const REGION_LABEL_PANE = "wfm-region-label-pane";

function RegionOverlay({ activeRegionId }: { activeRegionId?: string | null }) {
  const map = useMap();
  useEffect(() => {
    // Create panes once; they live for the map's lifetime.
    if (!map.getPane(REGION_PANE)) {
      const pane = map.createPane(REGION_PANE);
      pane.style.zIndex = "390"; // above overlayPane (400), below markers (600)
      pane.style.pointerEvents = "none";
    }
    if (!map.getPane(REGION_LABEL_PANE)) {
      const labelPane = map.createPane(REGION_LABEL_PANE);
      labelPane.style.zIndex = "650"; // above markers
      labelPane.style.pointerEvents = "none";
    }

    const layers: L.Layer[] = [];
    for (const r of REGIONS) {
      const isActive = !activeRegionId || activeRegionId === r.id;
      // Translucent disc — slightly stronger fill when this is the active
      // region, fainter when it's filtered out, so the visual hierarchy
      // matches the data the user is currently looking at.
      const circle = L.circle([r.lat, r.lng], {
        radius: r.radiusM,
        pane: REGION_PANE,
        color: r.color,
        weight: 1.25,
        opacity: isActive ? 0.55 : 0.25,
        fillColor: r.color,
        fillOpacity: isActive ? 0.08 : 0.03,
        interactive: false,
      });
      circle.addTo(map);
      layers.push(circle);

      // Region name pill sitting just above the disc — uses a divIcon so the
      // styling matches the rest of the app and doesn't depend on tile pane.
      const label = L.marker([r.lat, r.lng], {
        pane: REGION_LABEL_PANE,
        interactive: false,
        icon: L.divIcon({
          className: "wfm-region-label",
          iconSize: [0, 0],
          html: `<span style="
            display:inline-block;transform:translate(-50%,-160%);
            white-space:nowrap;padding:3px 8px;border-radius:999px;
            background:rgba(255,255,255,0.92);
            border:1px solid ${r.color};
            color:#0F172A;font-family:Inter,sans-serif;
            font-size:11px;font-weight:700;letter-spacing:0.02em;
            box-shadow:0 2px 6px rgba(15,23,42,0.18);
            opacity:${isActive ? 1 : 0.45};
          ">
            <span style="display:inline-block;width:7px;height:7px;border-radius:50%;background:${r.color};margin-right:6px;vertical-align:middle;"></span>${r.short}
          </span>`,
        }),
      });
      label.addTo(map);
      layers.push(label);
    }

    return () => {
      for (const l of layers) map.removeLayer(l);
    };
  }, [map, activeRegionId]);
  return null;
}

// ---- Graticule -------------------------------------------------------------
// Subtle lat/lng grid lines drawn on top of the base tiles. Spacing adapts to
// the current zoom so the grid stays readable when you zoom in / out.
function Graticule({ color = "rgba(13,148,136,0.22)" }: { color?: string }) {
  const map = useMap();
  useEffect(() => {
    const GridLayerClass = L.GridLayer.extend({
      createTile(coords: L.Coords) {
        const tile = document.createElement("canvas");
        const size = (this as L.GridLayer).getTileSize();
        tile.width = size.x;
        tile.height = size.y;
        const ctx = tile.getContext("2d");
        if (!ctx) return tile;

        // Spacing in degrees per grid line — denser as zoom increases.
        const z = coords.z;
        let step = 1;
        if (z >= 14) step = 0.005;
        else if (z >= 12) step = 0.01;
        else if (z >= 10) step = 0.05;
        else if (z >= 8) step = 0.1;
        else if (z >= 6) step = 0.5;
        else step = 1;

        // Pixel bounds for this tile in lat/lng.
        const nwPoint = coords.scaleBy(size);
        const nw = map.unproject(nwPoint, z);
        const sePoint = nwPoint.add(size);
        const se = map.unproject(sePoint, z);

        const minLng = nw.lng;
        const maxLng = se.lng;
        const minLat = se.lat;
        const maxLat = nw.lat;

        ctx.strokeStyle = color;
        ctx.lineWidth = 0.5;
        ctx.beginPath();

        // Vertical lines (lines of constant longitude).
        const firstLng = Math.ceil(minLng / step) * step;
        for (let lng = firstLng; lng <= maxLng; lng += step) {
          const p = map.project([maxLat, lng], z).subtract(nwPoint);
          ctx.moveTo(p.x + 0.5, 0);
          ctx.lineTo(p.x + 0.5, size.y);
        }
        // Horizontal lines (lines of constant latitude).
        const firstLat = Math.ceil(minLat / step) * step;
        for (let lat = firstLat; lat <= maxLat; lat += step) {
          const p = map.project([lat, minLng], z).subtract(nwPoint);
          ctx.moveTo(0, p.y + 0.5);
          ctx.lineTo(size.x, p.y + 0.5);
        }
        ctx.stroke();
        return tile;
      },
    });
    const layer = new GridLayerClass({
      pane: "overlayPane",
      tileSize: 256,
      opacity: 1,
    });
    layer.addTo(map);
    return () => {
      map.removeLayer(layer);
    };
  }, [map, color]);
  return null;
}

// ---- Turbine marker layer --------------------------------------------------
// Pixel-grid clustering — the only practical way to keep 1 000 markers fast
// on the overview. A 65-pixel bucket gathers more turbines per cluster, so
// the overview shows a few large pills per region instead of many small ones
// — easier to read at a glance. As the user zooms in, clusters split into
// sub-clusters before resolving to per-turbine pins at zoom 16+.
const CLUSTER_PIXELS = 65;
const CLUSTER_UNTIL_ZOOM = 16;

function makeClusterIcon(count: number, color: string): L.DivIcon {
  const diameter = count >= 200 ? 52 : count >= 50 ? 44 : 36;
  const fontSize = count >= 200 ? 13 : 12.5;
  return L.divIcon({
    className: "wfm-cluster-pin",
    iconSize: [diameter, diameter],
    iconAnchor: [diameter / 2, diameter / 2],
    tooltipAnchor: [0, -diameter / 2],
    html: `<div style="
      width:${diameter}px;height:${diameter}px;border-radius:50%;
      background:${color};color:#fff;border:3px solid rgba(255,255,255,0.95);
      box-shadow:0 4px 14px rgba(15,23,42,0.32);
      display:grid;place-items:center;font-family:Inter,sans-serif;
      font-size:${fontSize}px;font-weight:700;letter-spacing:0.02em;
    ">${count}</div>`,
  });
}

function ClusteredMarkers({
  turbines,
  icons,
  onClick,
}: {
  turbines: Turbine[];
  icons: Record<string, L.DivIcon>;
  onClick: (turbineId: number) => void;
}) {
  const map = useMap();
  const [, setVersion] = useState(0);

  // Re-bucket whenever the viewport changes — projection depends on zoom.
  useEffect(() => {
    const bump = () => setVersion((v) => v + 1);
    map.on("moveend zoomend resize", bump);
    return () => {
      map.off("moveend zoomend resize", bump);
    };
  }, [map]);

  const zoom = map.getZoom();

  // Viewport culling — only consider turbines inside the current map bounds
  // (padded slightly so markers at the edges don't pop as the user pans).
  // This skips most of the fleet on a zoomed-in view, regardless of cluster
  // mode, and keeps both render paths cheap.
  const bounds = map.getBounds().pad(0.1);
  const visible = turbines.filter((t) => bounds.contains([t.lat, t.lng]));

  // Zoomed in: render every visible turbine individually with the location pin.
  if (zoom >= CLUSTER_UNTIL_ZOOM) {
    return (
      <>
        {visible.map((t) => (
          <Marker
            key={t.id}
            position={[t.lat, t.lng]}
            icon={icons[t.status] ?? icons.__fallback}
            eventHandlers={{ click: () => onClick(t.id) }}
          >
            <LeafletTooltip direction="top" opacity={1} sticky>
              <Box sx={{ color: "#0F172A", py: 0.25 }}>
                <Typography
                  variant="caption"
                  sx={{ fontWeight: 700, display: "block", fontSize: 12.5 }}
                >
                  {t.name}
                </Typography>
                <Typography
                  variant="caption"
                  sx={{ display: "block", fontSize: 11.5 }}
                >
                  <strong>{t.power_mw}</strong> MW ·{" "}
                  <strong>{t.wind_speed}</strong> km/h
                </Typography>
                <Typography
                  variant="caption"
                  sx={{
                    display: "block",
                    fontSize: 11,
                    textTransform: "capitalize",
                    color: turbineColor(t.status),
                    fontWeight: 600,
                  }}
                >
                  {t.status}
                </Typography>
              </Box>
            </LeafletTooltip>
          </Marker>
        ))}
      </>
    );
  }

  // Zoomed out: bucket by screen-pixel cell so density stays comprehensible.
  const buckets = new Map<
    string,
    {
      turbines: Turbine[];
      sumLat: number;
      sumLng: number;
      statusCounts: Record<string, number>;
    }
  >();
  for (const t of visible) {
    const p = map.project([t.lat, t.lng], zoom);
    const cx = Math.floor(p.x / CLUSTER_PIXELS);
    const cy = Math.floor(p.y / CLUSTER_PIXELS);
    const key = `${cx}:${cy}`;
    let bucket = buckets.get(key);
    if (!bucket) {
      bucket = { turbines: [], sumLat: 0, sumLng: 0, statusCounts: {} };
      buckets.set(key, bucket);
    }
    bucket.turbines.push(t);
    bucket.sumLat += t.lat;
    bucket.sumLng += t.lng;
    bucket.statusCounts[t.status] = (bucket.statusCounts[t.status] ?? 0) + 1;
  }

  return (
    <>
      {Array.from(buckets.values()).map((bucket) => {
        const count = bucket.turbines.length;
        const lat = bucket.sumLat / count;
        const lng = bucket.sumLng / count;
        if (count === 1) {
          const t = bucket.turbines[0];
          return (
            <Marker
              key={`b-${t.id}`}
              position={[t.lat, t.lng]}
              icon={icons[t.status] ?? icons.__fallback}
              eventHandlers={{ click: () => onClick(t.id) }}
            />
          );
        }
        const dominant = Object.entries(bucket.statusCounts).sort(
          (a, b) => b[1] - a[1],
        )[0][0];
        const color = turbineColor(dominant);
        return (
          <Marker
            key={`c-${bucket.turbines[0].id}-${count}`}
            position={[lat, lng]}
            icon={makeClusterIcon(count, color)}
            eventHandlers={{
              click: () => {
                const lats = bucket.turbines.map((x) => x.lat);
                const lngs = bucket.turbines.map((x) => x.lng);
                const bounds: [[number, number], [number, number]] = [
                  [Math.min(...lats), Math.min(...lngs)],
                  [Math.max(...lats), Math.max(...lngs)],
                ];
                map.fitBounds(bounds, { padding: [40, 40], maxZoom: 19 });
              },
            }}
          >
            <LeafletTooltip direction="top" opacity={1}>
              <Box sx={{ color: "#0F172A", py: 0.25 }}>
                <Typography
                  variant="caption"
                  sx={{ fontWeight: 700, display: "block", fontSize: 12.5 }}
                >
                  {count} turbines
                </Typography>
                <Typography
                  variant="caption"
                  sx={{ display: "block", fontSize: 11 }}
                >
                  {Object.entries(bucket.statusCounts)
                    .map(([k, v]) => `${k}: ${v}`)
                    .join(" · ")}
                </Typography>
                <Typography
                  variant="caption"
                  sx={{
                    display: "block",
                    fontSize: 10.5,
                    color: "#475569",
                    fontStyle: "italic",
                    mt: 0.25,
                  }}
                >
                  Click to zoom in →
                </Typography>
              </Box>
            </LeafletTooltip>
          </Marker>
        );
      })}
    </>
  );
}

export type WindFarmMapProps = {
  turbines: Turbine[];
  height?: number | { xs?: number; md?: number; lg?: number };
  /** When true the card expands to fill its parent's height (flex child). */
  fill?: boolean;
  zoom?: number;
  /** Map upper zoom cap. Lower it on the overview so dispersed farms stay legible. */
  maxZoom?: number;
  center?: { lat: number; lng: number };
  showLegend?: boolean;
  /** Overlay a subtle lat/lng grid on top of the tiles. */
  showGraticule?: boolean;
  /** When set, the matching region halo / label is rendered at full opacity
   * and the other regions fade back — the visual "you are looking at this
   * group" cue. Leave undefined to highlight every region equally. */
  activeRegionId?: string | null;
  /** Whether to draw the region halos + labels at all. Defaults to true. */
  showRegions?: boolean;
  // When provided, marker click calls this instead of navigating to the
  // turbine's detail page. The overview page uses this to open the boat.
  onSelectTurbine?: (id: number) => void;
  /** Optional overlay rendered inside the Card (and therefore inside the
   *  Fullscreen API element) — used for the turbine preview boat so it stays
   *  visible when the user maximises the map. */
  children?: React.ReactNode;
};

export default function WindFarmMapImpl({
  turbines,
  height = 580,
  fill = false,
  zoom = 12,
  maxZoom = 23,
  center,
  showLegend = true,
  showGraticule = false,
  activeRegionId,
  showRegions = true,
  onSelectTurbine,
  children,
}: WindFarmMapProps) {
  const theme = useTheme();
  const navigate = useNavigate();

  const [mounted, setMounted] = useState(false);
  useEffect(() => setMounted(true), []);

  const mapRef = useRef<LeafletMap | null>(null);
  const {
    ref: fullscreenRef,
    isFullscreen,
    toggle: toggleFullscreen,
  } = useFullscreen<HTMLDivElement>();

  // Leaflet caches tile dimensions internally — when the container resizes
  // (entering or leaving fullscreen), tell the map to recompute or you get
  // grey strips where new tiles should be.
  useEffect(() => {
    if (!mapRef.current) return;
    const t = window.setTimeout(() => mapRef.current?.invalidateSize(), 120);
    return () => window.clearTimeout(t);
  }, [isFullscreen]);

  // Clamp the current zoom to maxZoom whenever the cap changes (e.g. user
  // switches regions). Without this, a previously zoomed-in view stays past
  // the new cap until the user interacts with the map.
  useEffect(() => {
    if (!mapRef.current) return;
    if (mapRef.current.getZoom() > maxZoom) {
      mapRef.current.setZoom(maxZoom);
    }
  }, [maxZoom]);

  const [view, setView] = useState<LayerView>("admin");

  const initialCenter: [number, number] = center
    ? [center.lat, center.lng]
    : DEFAULT_CENTER;

  // Satellite is its own base tile-set; temperature & wind tint the admin
  // tiles to evoke a weather overlay until a real meteorological tile service
  // is wired up.
  const baseTiles = view === "satellite" ? SATELLITE_TILES : ADMIN_TILES;
  const tileFilter = VIEW_FILTER[view];

  const icons = useMemo(() => {
    const map: Record<string, L.DivIcon> = {};
    for (const [status, color] of Object.entries(TURBINE_STATUS_HEX)) {
      map[status] = makeTurbineIcon(color);
    }
    map.__fallback = makeTurbineIcon("#64748B");
    return map;
  }, []);

  const containerHeight =
    typeof height === "number"
      ? height
      : { xs: height.xs ?? 380, md: height.md ?? 520 };

  // Live adaptive temperature colour window, reported by the overlay so the
  // legend can label the actual range currently on screen.
  const [tempRange, setTempRange] = useState<{ lo: number; hi: number } | null>(null);
  const climateModeOn = view === "temperature" || view === "wind";

  return (
    <Card
      ref={fullscreenRef}
      sx={{
        // overflow: "hidden",
        position: "relative",
        ...(fill ? { flex: 1, display: "flex", flexDirection: "column" } : {}),
        ...(isFullscreen
          ? { border: 0, borderRadius: 0, backgroundColor: "#000" }
          : {}),
      }}
    >
      <Box
        sx={{
          height: isFullscreen ? "100vh" : fill ? "100%" : containerHeight,
          // Even when filling a flex parent the map must never collapse to
          // zero on a short screen. These minimums kick in across breakpoints.
          minHeight: isFullscreen
            ? undefined
            : { xs: 280, sm: 320, md: 380, lg: 420 },
          ...(fill ? { flex: 1 } : {}),
          "& .leaflet-container": { height: "100%", width: "100%" },
          "& .leaflet-tile-pane": {
            filter: tileFilter,
            transition: "filter 280ms ease",
          },
          "& .wfm-place-pin, & .wfm-cluster-pin": {
            background: "transparent !important",
            border: "0 !important",
            cursor: "pointer",
          },
          // Soften the default Leaflet popup so it matches the design system.
          "& .leaflet-popup-content-wrapper": {
            borderRadius: "10px",
            padding: 0,
            boxShadow: "0 10px 28px rgba(15,23,42,0.22)",
            border: "1px solid rgba(15,23,42,0.10)",
          },
          "& .leaflet-popup-content": {
            margin: "12px 14px",
            fontFamily: "Inter, system-ui, sans-serif",
          },
          "& .leaflet-popup-tip": {
            boxShadow: "0 2px 4px rgba(15,23,42,0.18)",
          },
          "& .wfm-place-pin": {
            filter: "drop-shadow(0 2px 3px rgba(15,23,42,0.45))",
            transition: "transform 120ms ease",
          },
          "& .wfm-place-pin:hover": {
            transform: "translateY(-2px) scale(1.06)",
          },
          "& .wfm-cluster-pin": {
            transition: "transform 120ms ease",
          },
          "& .wfm-cluster-pin:hover": {
            transform: "scale(1.08)",
          },
          "& .leaflet-tooltip": {
            border: "1px solid rgba(15,23,42,0.12)",
            borderRadius: "6px",
            boxShadow: "0 4px 14px rgba(15,23,42,0.12)",
            padding: "6px 10px",
            fontFamily: theme.typography.fontFamily,
          },
        }}
      >
        {!mounted ? (
          <Skeleton variant="rectangular" width="100%" height="100%" />
        ) : (
          <MapContainer
            ref={mapRef}
            center={initialCenter}
            zoom={zoom}
            scrollWheelZoom
            zoomControl={false}
            attributionControl={false}
            // Zoom 4 lets the viewport encompass all of India (≈ lat 6–37° N,
            // lng 68–97° E) when the user zooms all the way out.
            minZoom={4}
            maxZoom={maxZoom}
            worldCopyJump={false}
            // Clamp panning to India. Viscosity 1.0 makes the edge a hard
            // wall (the map snaps straight back instead of rubber-banding).
            maxBounds={INDIA_BOUNDS}
            maxBoundsViscosity={1.0}
            style={{ height: "100%", width: "100%" }}
          >
            <TileLayer
              key={view}
              url={baseTiles.url}
              subdomains={baseTiles.subdomains}
              attribution={baseTiles.attribution}
              maxZoom={baseTiles.maxZoom}
              maxNativeZoom={baseTiles.maxNativeZoom}
            />
            {showRegions && view !== "satellite" && (
              <RegionOverlay activeRegionId={activeRegionId} />
            )}
            {showGraticule && view !== "satellite" && (
              <Graticule color="rgba(13,148,136,0.25)" />
            )}
            {center ? (
              <ViewSync center={initialCenter} zoom={zoom} />
            ) : (
              <FitToTurbines points={turbines.map((t) => [t.lat, t.lng])} />
            )}
            <ClusteredMarkers
              turbines={turbines}
              icons={icons}
              onClick={(id) => {
                if (onSelectTurbine) {
                  onSelectTurbine(id);
                } else {
                  navigate({
                    to: "/turbines/$turbineId",
                    params: { turbineId: String(id) },
                  });
                }
              }}
            />
            {climateModeOn && (
              <WeatherOverlay
                mode={view === "temperature" ? "temperature" : "wind"}
                onTempRange={(lo, hi) => setTempRange({ lo, hi })}
              />
            )}
          </MapContainer>
        )}
        {mounted && climateModeOn && (
          <WeatherLegend
            mode={view === "temperature" ? "temperature" : "wind"}
            tempRange={tempRange}
          />
        )}
      </Box>

      {/* Overlay slot — lives inside the same Card as the map, so the Fullscreen
          API keeps it visible when the user maximises the map. */}
      {children}

      {mounted && (
        <Card
          sx={{
            position: "absolute",
            top: 12,
            right: 12,
            zIndex: 1000,
            backgroundColor: "background.paper",
          }}
        >
          <ToggleButtonGroup
            value={view}
            exclusive
            size="small"
            onChange={(_, v: LayerView | null) => v && setView(v)}
            sx={{
              "& .MuiToggleButton-root": {
                px: 1,
                py: 0.5,
                border: 0,
                color: "text.secondary",
                "&.Mui-selected": {
                  color: "primary.main",
                  backgroundColor: (t) =>
                    t.palette.mode === "dark"
                      ? "rgba(13,148,136,0.16)"
                      : "rgba(13,148,136,0.10)",
                },
                "&:hover": {
                  backgroundColor: (t) =>
                    t.palette.mode === "dark"
                      ? "rgba(226,232,240,0.04)"
                      : "rgba(15,23,42,0.03)",
                },
              },
            }}
          >
            <Tooltip title="Administrative">
              <ToggleButton value="admin" aria-label="Administrative view">
                <MapRoundedIcon sx={{ fontSize: 18 }} />
              </ToggleButton>
            </Tooltip>
            <Tooltip title="Satellite">
              <ToggleButton value="satellite" aria-label="Satellite view">
                <SatelliteAltRoundedIcon sx={{ fontSize: 18 }} />
              </ToggleButton>
            </Tooltip>
            <Tooltip title="Temperature">
              <ToggleButton value="temperature" aria-label="Temperature view">
                <ThermostatRoundedIcon sx={{ fontSize: 18 }} />
              </ToggleButton>
            </Tooltip>
            <Tooltip title="Wind conditions">
              <ToggleButton value="wind" aria-label="Wind conditions view">
                <AirRoundedIcon sx={{ fontSize: 18 }} />
              </ToggleButton>
            </Tooltip>
          </ToggleButtonGroup>
        </Card>
      )}

      {mounted && (
        <Card
          sx={{
            position: "absolute",
            top: 56,
            right: 12,
            zIndex: 1000,
            backgroundColor: "background.paper",
          }}
        >
          <Tooltip title={isFullscreen ? "Exit fullscreen" : "Fullscreen"}>
            <IconButton
              size="small"
              onClick={toggleFullscreen}
              sx={{ borderRadius: 0, color: "text.secondary" }}
            >
              {isFullscreen ? (
                <FullscreenExitRoundedIcon sx={{ fontSize: 18 }} />
              ) : (
                <FullscreenRoundedIcon sx={{ fontSize: 18 }} />
              )}
            </IconButton>
          </Tooltip>
        </Card>
      )}

      {showLegend && view !== "satellite" && (
        <Card
          sx={{
            position: "absolute",
            bottom: 12,
            left: 12,
            zIndex: 1000,
            backgroundColor: "background.paper",
          }}
        >
          <CardContent sx={{ py: "8px !important", px: 1.5 }}>
            <Stack direction="row" spacing={2}>
              {Object.entries(TURBINE_STATUS_HEX).map(([k, c]) => (
                <Stack
                  key={k}
                  direction="row"
                  spacing={0.5}
                  sx={{ alignItems: "center" }}
                >
                  <Box sx={{ width: 8, height: 8, borderRadius: "50%", bgcolor: c }} />
                  <Typography
                    variant="caption"
                    sx={{ fontWeight: 500, textTransform: "capitalize" }}
                  >
                    {k}
                  </Typography>
                </Stack>
              ))}
            </Stack>
          </CardContent>
        </Card>
      )}
    </Card>
  );
}
