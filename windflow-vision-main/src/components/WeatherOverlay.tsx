import { useEffect, useMemo, useRef, useState } from "react";
import { useMap } from "react-leaflet";
import L from "leaflet";
import { useGridClimate, type GridClimate } from "@/lib/climate";

// Pane name + z-index. Tile pane is 200, overlay pane is 400, markers are 600.
// We sit at 410 so we cover the base tiles but never the turbine markers.
const WEATHER_PANE = "wfm-weather-pane";
const WEATHER_Z = 410;

type Mode = "temperature" | "wind";

const GRID_ROWS = 9;
const GRID_COLS = 9;
const PARTICLE_COUNT = 800;

// Temperature gradient. Linear interpolation between stops.
const TEMP_STOPS: Array<{ t: number; rgb: [number, number, number] }> = [
  { t: 0, rgb: [37, 99, 235] }, // deep blue
  { t: 10, rgb: [59, 130, 246] }, // blue
  { t: 18, rgb: [34, 211, 238] }, // cyan
  { t: 24, rgb: [16, 185, 129] }, // green
  { t: 30, rgb: [245, 158, 11] }, // amber
  { t: 36, rgb: [249, 115, 22] }, // orange
  { t: 44, rgb: [239, 68, 68] }, // red
];

function lerpRgb(
  a: [number, number, number],
  b: [number, number, number],
  t: number,
): [number, number, number] {
  return [
    Math.round(a[0] + (b[0] - a[0]) * t),
    Math.round(a[1] + (b[1] - a[1]) * t),
    Math.round(a[2] + (b[2] - a[2]) * t),
  ];
}

// The raw colour sequence (cold → hot) as an evenly-indexed ramp, decoupled
// from the absolute °C values above. Used for the adaptive colouring below.
const COLOR_RAMP: Array<[number, number, number]> = TEMP_STOPS.map((s) => s.rgb);

// Sample the ramp by a 0..1 fraction.
function rampColor(frac: number): [number, number, number] {
  const f = Math.max(0, Math.min(1, frac));
  const x = f * (COLOR_RAMP.length - 1);
  const i = Math.floor(x);
  if (i >= COLOR_RAMP.length - 1) return COLOR_RAMP[COLOR_RAMP.length - 1];
  return lerpRgb(COLOR_RAMP[i], COLOR_RAMP[i + 1], x - i);
}

// Smallest temperature window the adaptive ramp will stretch across. Below
// this, a near-uniform area would otherwise amplify sensor noise into a full
// rainbow. 2 °C keeps genuine sub-degree gradients visible without inventing
// contrast out of nothing.
const MIN_ADAPTIVE_SPAN_C = 2;

// Compute the [lo, hi] window the ramp should span for the current viewport.
// Centred on the mid-temperature so the average always lands mid-ramp.
function adaptiveWindow(tMin: number, tMax: number): { lo: number; hi: number } {
  const span = tMax - tMin;
  if (span >= MIN_ADAPTIVE_SPAN_C) return { lo: tMin, hi: tMax };
  const mid = (tMin + tMax) / 2;
  return { lo: mid - MIN_ADAPTIVE_SPAN_C / 2, hi: mid + MIN_ADAPTIVE_SPAN_C / 2 };
}

// Adaptive temperature → colour: maps c across [lo, hi] using the full ramp,
// so whatever spread is currently on screen uses the whole blue→red range.
// This is what makes subtle differences visible when zoomed in.
function tempToRgbAdaptive(
  c: number,
  lo: number,
  hi: number,
): [number, number, number] {
  const span = Math.max(hi - lo, 0.0001);
  return rampColor((c - lo) / span);
}

function windSpeedColor(kph: number): [number, number, number] {
  if (kph < 5) return [148, 163, 184];
  if (kph < 15) return [96, 165, 250];
  if (kph < 25) return [34, 211, 238];
  if (kph < 40) return [16, 185, 129];
  if (kph < 60) return [245, 158, 11];
  return [239, 68, 68];
}

function gridFromBounds(bounds: L.LatLngBounds, rows: number, cols: number) {
  const sw = bounds.getSouthWest();
  const ne = bounds.getNorthEast();
  const minLat = sw.lat;
  const maxLat = ne.lat;
  const minLng = sw.lng;
  const maxLng = ne.lng;
  const latStep = (maxLat - minLat) / Math.max(1, rows - 1);
  const lngStep = (maxLng - minLng) / Math.max(1, cols - 1);
  const out: Array<{ id: string; lat: number; lng: number }> = [];
  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) {
      const lat = +(minLat + r * latStep).toFixed(3);
      const lng = +(minLng + c * lngStep).toFixed(3);
      out.push({ id: `${r}-${c}`, lat, lng });
    }
  }
  return out;
}

function expandBounds(b: L.LatLngBounds, factor: number): L.LatLngBounds {
  const sw = b.getSouthWest();
  const ne = b.getNorthEast();
  const dLat = (ne.lat - sw.lat) * factor;
  const dLng = (ne.lng - sw.lng) * factor;
  return L.latLngBounds(
    [sw.lat - dLat, sw.lng - dLng],
    [ne.lat + dLat, ne.lng + dLng],
  );
}

// IDW scalar interpolation (p=2).
function idwScalar(
  px: number,
  py: number,
  samples: Array<{ x: number; y: number; v: number }>,
): number {
  let sum = 0;
  let weight = 0;
  for (const s of samples) {
    const dx = s.x - px;
    const dy = s.y - py;
    const d2 = dx * dx + dy * dy;
    if (d2 < 1) return s.v;
    const w = 1 / d2;
    sum += w * s.v;
    weight += w;
  }
  return weight === 0 ? 0 : sum / weight;
}

// IDW vector interpolation — sin/cos so the 0°/360° wrap doesn't break.
function idwVector(
  px: number,
  py: number,
  samples: Array<{
    x: number;
    y: number;
    sin: number;
    cos: number;
    spd: number;
  }>,
): { dir: number; spd: number } {
  let sumSin = 0;
  let sumCos = 0;
  let sumSpd = 0;
  let weight = 0;
  for (const s of samples) {
    const dx = s.x - px;
    const dy = s.y - py;
    const d2 = dx * dx + dy * dy;
    if (d2 < 1)
      return { dir: Math.atan2(s.sin, s.cos) * (180 / Math.PI), spd: s.spd };
    const w = 1 / d2;
    sumSin += w * s.sin;
    sumCos += w * s.cos;
    sumSpd += w * s.spd;
    weight += w;
  }
  if (weight === 0) return { dir: 0, spd: 0 };
  const dir = (Math.atan2(sumSin / weight, sumCos / weight) * 180) / Math.PI;
  return { dir: (dir + 360) % 360, spd: sumSpd / weight };
}

// Screen-space particle. Lives in container (viewport) coords — stays at a
// fixed screen position as the map pans; its velocity is sampled from the
// wind vector at its underlying geographic location.
type Particle = {
  x: number;
  y: number;
  age: number;
  maxAge: number;
};

function makeParticle(w: number, h: number): Particle {
  return {
    x: Math.random() * w,
    y: Math.random() * h,
    age: Math.random() * 80,
    maxAge: 80 + Math.random() * 80,
  };
}

// Shared data the rAF loop reads each frame. Stored in a ref so updating it
// never tears down the animation loop or rebinds map listeners — the loop
// just picks up new data on its next tick. This is the key fix for the
// previous flicker (the main effect used to redeploy on every fetch).
type SharedData = {
  samplePoints: Array<{ id: string; lat: number; lng: number }>;
  results: Array<GridClimate | null> | null;
};

export function WeatherOverlay({
  mode,
  onTempRange,
}: {
  mode: Mode;
  /** Reports the adaptive temperature colour window [lo, hi] for the current
   *  viewport so the legend can label the live range. Fired only when the
   *  rounded range changes, to avoid render churn during pans. */
  onTempRange?: (lo: number, hi: number) => void;
}) {
  const map = useMap();
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const paneRef = useRef<HTMLElement | null>(null);
  const particlesRef = useRef<Particle[]>([]);
  const dataRef = useRef<SharedData>({ samplePoints: [], results: null });
  const redrawRef = useRef<(() => void) | null>(null);
  // Keep the latest callback + last-reported range in refs so the draw loop
  // can call it without being a dependency of the main effect.
  const onTempRangeRef = useRef(onTempRange);
  onTempRangeRef.current = onTempRange;
  const lastRangeRef = useRef<{ lo: number; hi: number } | null>(null);

  // ---- Coverage area (lat/lng grid extent) ------------------------------
  // Bigger buffer (60%) means panning rarely reaches the edge of the data
  // before the next fetch lands — the overlay stays painted everywhere.
  const [fetchBounds, setFetchBounds] = useState<L.LatLngBounds>(() =>
    expandBounds(map.getBounds(), 0.6),
  );

  const samplePoints = useMemo(
    () => gridFromBounds(fetchBounds, GRID_ROWS, GRID_COLS),
    [fetchBounds],
  );
  const { data: results } = useGridClimate(samplePoints);

  // Keep dataRef in sync without re-running the animation effect.
  useEffect(() => {
    dataRef.current = { samplePoints, results: results ?? null };
  }, [samplePoints, results]);

  // ---- Mount the pane + canvas (once per map) ---------------------------
  useEffect(() => {
    if (!map.getPane(WEATHER_PANE)) {
      const pane = map.createPane(WEATHER_PANE);
      pane.style.zIndex = String(WEATHER_Z);
      pane.style.pointerEvents = "none";
    }
    const pane = map.getPane(WEATHER_PANE)!;
    paneRef.current = pane;

    const canvas = document.createElement("canvas");
    canvas.style.position = "absolute";
    canvas.style.left = "0";
    canvas.style.top = "0";
    canvas.style.pointerEvents = "none";
    canvasRef.current = canvas;
    pane.appendChild(canvas);

    return () => {
      if (canvas.parentElement) canvas.parentElement.removeChild(canvas);
      canvasRef.current = null;
      paneRef.current = null;
    };
  }, [map]);

  // ---- Refetch data when viewport drifts toward the edge of coverage ----
  useEffect(() => {
    const refresh = () => {
      const visible = map.getBounds();
      // If the visible area + 15% margin is no longer inside the coverage,
      // request a wider fetch centred on the new viewport.
      const padded = expandBounds(visible, 0.15);
      if (
        !fetchBounds.contains(padded.getNorthWest()) ||
        !fetchBounds.contains(padded.getSouthEast())
      ) {
        setFetchBounds(expandBounds(visible, 0.6));
      }
    };
    map.on("moveend", refresh);
    map.on("zoomend", refresh);
    return () => {
      map.off("moveend", refresh);
      map.off("zoomend", refresh);
    };
  }, [map, fetchBounds]);

  // ---- Main draw loop — depends ONLY on [mode, map] ---------------------
  // The fix for flicker: data updates flow through dataRef without rerunning
  // this effect, so map listeners + the rAF loop stay alive continuously.
  useEffect(() => {
    let rafId: number | null = null;
    let particleCanvasW = 0;
    let particleCanvasH = 0;

    function ensureCanvasSized(): {
      ctx: CanvasRenderingContext2D | null;
      w: number;
      h: number;
      dpr: number;
    } {
      const canvas = canvasRef.current;
      if (!canvas) return { ctx: null, w: 0, h: 0, dpr: 1 };
      // Read the REAL container dimensions, not map.getSize() — the latter is
      // cached by Leaflet and is stale if the container resized without an
      // invalidateSize() (flex layout settling, card expanding, fullscreen).
      // clientWidth/Height always reflect the current box.
      const container = map.getContainer();
      const w = container.clientWidth || map.getSize().x;
      const h = container.clientHeight || map.getSize().y;
      const dpr = Math.min(window.devicePixelRatio || 1, 2);
      const wantW = Math.max(1, Math.floor(w * dpr));
      const wantH = Math.max(1, Math.floor(h * dpr));
      if (canvas.width !== wantW || canvas.height !== wantH) {
        canvas.width = wantW;
        canvas.height = wantH;
        canvas.style.width = `${w}px`;
        canvas.style.height = `${h}px`;
      }
      // Reseed particles if the visible area shape changed materially, or if
      // we don't yet have a full set.
      if (
        particleCanvasW !== w ||
        particleCanvasH !== h ||
        particlesRef.current.length !== PARTICLE_COUNT
      ) {
        particleCanvasW = w;
        particleCanvasH = h;
        if (particlesRef.current.length !== PARTICLE_COUNT) {
          particlesRef.current = Array.from({ length: PARTICLE_COUNT }, () =>
            makeParticle(w, h),
          );
        }
      }
      return { ctx: canvas.getContext("2d"), w, h, dpr };
    }

    // Build sample list in container (viewport) coords. This means the same
    // (x, y) corresponds to the same pixel on the user's screen, regardless
    // of pan — exactly what we want for screen-locked indicators.
    function buildSamples(): {
      scalar: Array<{ x: number; y: number; t: number }>;
      vector: Array<{
        x: number;
        y: number;
        sin: number;
        cos: number;
        spd: number;
      }>;
      tMin: number;
      tMax: number;
    } {
      const { samplePoints: sps, results: rs } = dataRef.current;
      const scalar: Array<{ x: number; y: number; t: number }> = [];
      const vector: Array<{
        x: number;
        y: number;
        sin: number;
        cos: number;
        spd: number;
      }> = [];
      let tMin = Infinity;
      let tMax = -Infinity;
      if (!rs) return { scalar, vector, tMin: 0, tMax: 0 };
      for (let i = 0; i < sps.length; i++) {
        const d = rs[i];
        if (!d) continue;
        const sp = sps[i];
        const p = map.latLngToContainerPoint([sp.lat, sp.lng]);
        scalar.push({ x: p.x, y: p.y, t: d.temperatureC });
        const rad = (d.windDirectionDeg * Math.PI) / 180;
        vector.push({
          x: p.x,
          y: p.y,
          sin: Math.sin(rad),
          cos: Math.cos(rad),
          spd: d.windKph,
        });
        if (d.temperatureC < tMin) tMin = d.temperatureC;
        if (d.temperatureC > tMax) tMax = d.temperatureC;
      }
      return {
        scalar,
        vector,
        tMin: tMin === Infinity ? 0 : tMin,
        tMax: tMax === -Infinity ? 0 : tMax,
      };
    }

    // Keep the canvas element aligned to the viewport. The canvas lives inside
    // _mapPane, which Leaflet translates during pan — if we left the canvas at
    // a fixed pane offset, its rectangle would slide off-screen during a pan
    // and leave an uncovered strip. Instead we reposition the canvas to the
    // viewport's top-left (in layer coords) every draw, so it always covers
    // the visible area exactly. Then we can draw in plain container
    // coordinates with just a DPR scale.
    function setContextToContainerSpace(
      ctx: CanvasRenderingContext2D,
      dpr: number,
    ) {
      const canvas = canvasRef.current;
      if (canvas) {
        const topLeft = map.containerPointToLayerPoint([0, 0]);
        L.DomUtil.setPosition(canvas, topLeft);
      }
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    }

    // Report the adaptive colour window to the legend, but only when the
    // rounded range actually changes — calling setState on every pan frame
    // would reintroduce render churn.
    function reportRange(lo: number, hi: number) {
      const rLo = Math.round(lo);
      const rHi = Math.round(hi);
      const last = lastRangeRef.current;
      if (last && last.lo === rLo && last.hi === rHi) return;
      lastRangeRef.current = { lo: rLo, hi: rHi };
      onTempRangeRef.current?.(rLo, rHi);
    }

    // ---- TEMPERATURE -----------------------------------------------------
    function drawTemperature() {
      const { ctx, w, h, dpr } = ensureCanvasSized();
      if (!ctx) return;
      setContextToContainerSpace(ctx, dpr);
      ctx.clearRect(0, 0, w, h);

      const { scalar: samples, tMin, tMax } = buildSamples();
      if (samples.length === 0) return;

      // Adaptive colour window — stretch the full blue→red ramp across the
      // temperatures actually on screen. When zoomed in (small spread) this
      // exaggerates sub-degree differences into clearly distinct colours;
      // when zoomed out it behaves like a normal absolute map.
      const { lo, hi } = adaptiveWindow(tMin, tMax);
      reportRange(lo, hi);

      // Heatmap: render at low res then upscale with smoothing.
      const downscale = 8;
      const lowW = Math.max(2, Math.ceil(w / downscale));
      const lowH = Math.max(2, Math.ceil(h / downscale));
      const off = document.createElement("canvas");
      off.width = lowW;
      off.height = lowH;
      const offCtx = off.getContext("2d");
      if (!offCtx) return;
      const img = offCtx.createImageData(lowW, lowH);
      const data = img.data;
      for (let y = 0; y < lowH; y++) {
        for (let x = 0; x < lowW; x++) {
          const px = (x + 0.5) * downscale;
          const py = (y + 0.5) * downscale;
          const t = idwScalar(
            px,
            py,
            samples.map((s) => ({ x: s.x, y: s.y, v: s.t })),
          );
          const [r, g, b] = tempToRgbAdaptive(t, lo, hi);
          const i = (y * lowW + x) * 4;
          data[i] = r;
          data[i + 1] = g;
          data[i + 2] = b;
          // Bolder than before: 175 / 255 ≈ 69% opacity. Reads as a real
          // weather map instead of a pale tint.
          data[i + 3] = 175;
        }
      }
      offCtx.putImageData(img, 0, 0);
      ctx.imageSmoothingEnabled = true;
      ctx.imageSmoothingQuality = "high";
      ctx.drawImage(off, 0, 0, w, h);
      // Numeric temperature badges are intentionally not drawn — the colour
      // gradient alone conveys the temperature field, with the legend as the
      // scale reference.
    }

    // ---- WIND ANIMATION --------------------------------------------------
    function drawWindFrame(dt: number) {
      const { ctx, w, h, dpr } = ensureCanvasSized();
      if (!ctx) return;
      setContextToContainerSpace(ctx, dpr);

      // Soft trail: fade the previous frame's alpha by ~14% per frame.
      ctx.globalCompositeOperation = "destination-in";
      ctx.fillStyle = "rgba(0,0,0,0.86)";
      ctx.fillRect(0, 0, w, h);
      ctx.globalCompositeOperation = "source-over";

      const { vector: samples } = buildSamples();
      if (samples.length === 0) return;

      const particles = particlesRef.current;
      for (let i = 0; i < particles.length; i++) {
        const p = particles[i];
        const { dir, spd } = idwVector(p.x, p.y, samples);
        // Meteorological bearing: direction wind is coming FROM.
        // Arrow goes TO = bearing + 180°. Then subtract 90° because screen
        // y-axis is inverted vs. compass.
        const goingDeg = (dir + 180) % 360;
        const rad = ((goingDeg - 90) * Math.PI) / 180;
        const v = 0.4 + Math.min(spd / 60, 1) * 3.2;
        const vx = Math.cos(rad) * v;
        const vy = Math.sin(rad) * v;

        const prevX = p.x;
        const prevY = p.y;
        p.x += vx * dt;
        p.y += vy * dt;
        p.age += dt;

        if (
          p.age > p.maxAge ||
          p.x < -8 ||
          p.y < -8 ||
          p.x > w + 8 ||
          p.y > h + 8
        ) {
          p.x = Math.random() * w;
          p.y = Math.random() * h;
          p.age = 0;
          p.maxAge = 80 + Math.random() * 80;
          continue;
        }

        const [r, g, b] = windSpeedColor(spd);
        const lifeAlpha = Math.min(
          1,
          Math.min(p.age / 8, (p.maxAge - p.age) / 8),
        );

        ctx.strokeStyle = `rgba(${r},${g},${b},${0.85 * lifeAlpha})`;
        ctx.lineWidth = 1.3;
        ctx.lineCap = "round";
        ctx.beginPath();
        ctx.moveTo(prevX, prevY);
        ctx.lineTo(p.x, p.y);
        ctx.stroke();

        // Square particle head — "faint arrow or square shape" per the spec.
        ctx.fillStyle = `rgba(${r},${g},${b},${0.95 * lifeAlpha})`;
        ctx.fillRect(p.x - 1.5, p.y - 1.5, 3, 3);
      }
    }

    // ---- Driver ----------------------------------------------------------
    let lastTs = performance.now();

    function animate(ts: number) {
      const dt = Math.min(3, (ts - lastTs) / 16.67);
      lastTs = ts;
      drawWindFrame(dt);
      rafId = requestAnimationFrame(animate);
    }

    function startWind() {
      lastTs = performance.now();
      if (rafId == null) rafId = requestAnimationFrame(animate);
    }

    function stopAnimation() {
      if (rafId != null) {
        cancelAnimationFrame(rafId);
        rafId = null;
      }
    }

    // Subscribe to map events. For temperature we redraw discretely; for
    // wind the rAF loop already paints every frame so we only need resize.
    const onMoveTemp = () => drawTemperature();

    function clearCanvas() {
      const canvas = canvasRef.current;
      const ctx = canvas?.getContext("2d");
      if (canvas && ctx) {
        ctx.setTransform(1, 0, 0, 1, 0, 0);
        ctx.clearRect(0, 0, canvas.width, canvas.height);
      }
    }

    if (mode === "temperature") {
      stopAnimation();
      clearCanvas();
      drawTemperature();
      map.on("move", onMoveTemp);
      map.on("zoom", onMoveTemp);
      map.on("moveend", onMoveTemp);
      map.on("zoomend", onMoveTemp);
      map.on("resize", onMoveTemp);
    } else {
      clearCanvas();
      startWind();
    }

    // ResizeObserver on the actual map container — the robust fix for the
    // canvas getting stuck at a stale (sometimes zero) size. Whenever the
    // container box changes (flex settling, card expansion, fullscreen,
    // window resize) we tell Leaflet to recompute its own cached size, then
    // resize + repaint our canvas. This fires even when no Leaflet "resize"
    // event would, which is exactly the case that left the overlay blank.
    const container = map.getContainer();
    let roRaf = 0;
    const ro = new ResizeObserver(() => {
      // Coalesce bursts into one rAF so we don't thrash during animated
      // layout transitions.
      cancelAnimationFrame(roRaf);
      roRaf = requestAnimationFrame(() => {
        map.invalidateSize({ animate: false });
        ensureCanvasSized();
        if (mode === "temperature") drawTemperature();
      });
    });
    ro.observe(container);

    // First paint can race the container's final layout. Force one more
    // sizing + draw on the next frame so the initial render is never blank.
    const firstRaf = requestAnimationFrame(() => {
      ensureCanvasSized();
      if (mode === "temperature") drawTemperature();
    });

    // External hook so the data-update effect below can trigger a fresh
    // draw for the temperature mode without re-running this whole effect.
    redrawRef.current = () => {
      if (mode === "temperature") drawTemperature();
    };

    return () => {
      stopAnimation();
      redrawRef.current = null;
      cancelAnimationFrame(firstRaf);
      cancelAnimationFrame(roRaf);
      ro.disconnect();
      map.off("move", onMoveTemp);
      map.off("zoom", onMoveTemp);
      map.off("moveend", onMoveTemp);
      map.off("zoomend", onMoveTemp);
      map.off("resize", onMoveTemp);
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [mode, map]);

  // When data lands, ask for a single repaint (temperature only — wind is
  // already animating). Does not touch listeners or rAF.
  useEffect(() => {
    redrawRef.current?.();
  }, [results]);

  return null;
}

// ---- Compass / temperature legend ----------------------------------------
export function WeatherLegend({
  mode,
  tempRange,
}: {
  mode: Mode;
  tempRange?: { lo: number; hi: number } | null;
}) {
  if (mode === "temperature") return <TemperatureLegend range={tempRange} />;
  return <WindLegend />;
}

function TemperatureLegend({
  range,
}: {
  range?: { lo: number; hi: number } | null;
}) {
  // Gradient bar uses the colour ramp distributed evenly — matching the
  // adaptive heatmap colouring (which spreads the ramp across the live range).
  const stops = COLOR_RAMP.map((rgb, i) => {
    const pct = (i / (COLOR_RAMP.length - 1)) * 100;
    return `rgb(${rgb[0]},${rgb[1]},${rgb[2]}) ${pct.toFixed(1)}%`;
  }).join(", ");
  // Ticks reflect the live adaptive window so the colours are interpretable.
  // Fall back to a sensible absolute range before the first paint reports in.
  const lo = range?.lo ?? 10;
  const hi = range?.hi ?? 40;
  const ticks = [0, 0.25, 0.5, 0.75, 1].map((f) =>
    Math.round(lo + (hi - lo) * f),
  );
  return (
    <div
      style={{
        position: "absolute",
        right: 12,
        bottom: 12,
        zIndex: 950,
        background: "rgba(255,255,255,0.94)",
        border: "1px solid rgba(15,23,42,0.10)",
        borderRadius: 8,
        boxShadow: "0 4px 14px rgba(15,23,42,0.18)",
        padding: "8px 10px",
        fontFamily: "Inter, system-ui, sans-serif",
        backdropFilter: "blur(4px)",
        pointerEvents: "none",
      }}
    >
      <div
        style={{
          fontSize: 10.5,
          fontWeight: 700,
          color: "#0F172A",
          letterSpacing: "0.04em",
          textTransform: "uppercase",
          marginBottom: 4,
        }}
      >
        Temperature
      </div>
      <div
        style={{
          width: 180,
          height: 10,
          borderRadius: 4,
          background: `linear-gradient(to right, ${stops})`,
          border: "1px solid rgba(15,23,42,0.08)",
        }}
      />
      <div
        style={{
          display: "flex",
          justifyContent: "space-between",
          marginTop: 3,
          fontSize: 9.5,
          color: "#475569",
          fontVariantNumeric: "tabular-nums",
        }}
      >
        {ticks.map((t, i) => (
          <span key={i}>{t}°</span>
        ))}
      </div>
    </div>
  );
}

function WindLegend() {
  return (
    <div
      style={{
        position: "absolute",
        right: 12,
        bottom: 12,
        zIndex: 950,
        background: "rgba(255,255,255,0.94)",
        border: "1px solid rgba(15,23,42,0.10)",
        borderRadius: 8,
        boxShadow: "0 4px 14px rgba(15,23,42,0.18)",
        padding: "8px 10px",
        fontFamily: "Inter, system-ui, sans-serif",
        display: "flex",
        gap: 12,
        alignItems: "center",
        backdropFilter: "blur(4px)",
        pointerEvents: "none",
      }}
    >
      <svg width="44" height="44" viewBox="0 0 44 44">
        <circle
          cx="22"
          cy="22"
          r="20"
          fill="white"
          stroke="rgba(15,23,42,0.12)"
          strokeWidth="1"
        />
        <text
          x="22"
          y="9"
          fontSize="9"
          fontWeight={700}
          fill="#0F172A"
          textAnchor="middle"
          fontFamily="Inter"
        >
          N
        </text>
        <text
          x="22"
          y="41"
          fontSize="9"
          fontWeight={600}
          fill="#475569"
          textAnchor="middle"
          fontFamily="Inter"
        >
          S
        </text>
        <text
          x="6"
          y="25"
          fontSize="9"
          fontWeight={600}
          fill="#475569"
          textAnchor="middle"
          fontFamily="Inter"
        >
          W
        </text>
        <text
          x="38"
          y="25"
          fontSize="9"
          fontWeight={600}
          fill="#475569"
          textAnchor="middle"
          fontFamily="Inter"
        >
          E
        </text>
        <line
          x1="22"
          y1="14"
          x2="22"
          y2="30"
          stroke="#0D9488"
          strokeWidth="2"
          strokeLinecap="round"
        />
        <polygon points="22,12 19,18 25,18" fill="#0D9488" />
      </svg>
      <div style={{ fontSize: 10.5, color: "#0F172A" }}>
        <div
          style={{
            fontWeight: 700,
            letterSpacing: "0.04em",
            textTransform: "uppercase",
            marginBottom: 3,
            fontSize: 10,
          }}
        >
          Wind
        </div>
        <div style={{ color: "#475569", fontSize: 10 }}>
          Particles flow downwind
        </div>
        <div style={{ color: "#475569", fontSize: 10 }}>
          Color = speed band
        </div>
      </div>
    </div>
  );
}
