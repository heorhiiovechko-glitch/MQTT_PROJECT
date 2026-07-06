// Live local-climate hook backed by Open-Meteo's free forecast API. No API
// key is required. We hit the `current` endpoint per coordinate and cache the
// response with React Query so map view-switching and pan/zoom don't trigger
// duplicate network calls.
//
// Endpoint: https://open-meteo.com/en/docs

import { useQuery } from "@tanstack/react-query";
import { useMemo } from "react";

export type WeatherCondition =
  | "clear"
  | "partly_cloudy"
  | "cloudy"
  | "fog"
  | "drizzle"
  | "rain"
  | "rain_heavy"
  | "snow"
  | "thunderstorm";

export type HourlyPoint = {
  time: string; // ISO
  temperatureC: number;
  condition: WeatherCondition;
  precipitationProb: number;
};

export type LiveClimate = {
  temperatureC: number;
  feelsLikeC: number;
  humidity: number; // %
  windKph: number;
  windGustKph: number;
  windDirectionDeg: number;
  condition: WeatherCondition;
  observedAt: string; // ISO
  hourly: HourlyPoint[];
};

type OpenMeteoResponse = {
  current?: {
    time: string;
    temperature_2m: number;
    apparent_temperature: number;
    relative_humidity_2m: number;
    wind_speed_10m: number;
    wind_gusts_10m: number;
    wind_direction_10m: number;
    weather_code: number;
  };
  hourly?: {
    time: string[];
    temperature_2m: number[];
    weather_code: number[];
    precipitation_probability: number[];
  };
};

// WMO weather codes → simplified condition buckets.
// Reference: https://open-meteo.com/en/docs (weather_code values).
export function codeToCondition(code: number): WeatherCondition {
  if (code === 0) return "clear";
  if ([1, 2].includes(code)) return "partly_cloudy";
  if (code === 3) return "cloudy";
  if ([45, 48].includes(code)) return "fog";
  if ([51, 53, 55, 56, 57].includes(code)) return "drizzle";
  if ([61, 63, 80, 81].includes(code)) return "rain";
  if ([65, 66, 67, 82].includes(code)) return "rain_heavy";
  if ([71, 73, 75, 77, 85, 86].includes(code)) return "snow";
  if ([95, 96, 99].includes(code)) return "thunderstorm";
  return "cloudy";
}

export function conditionLabel(c: WeatherCondition): string {
  switch (c) {
    case "clear":
      return "Clear";
    case "partly_cloudy":
      return "Partly cloudy";
    case "cloudy":
      return "Cloudy";
    case "fog":
      return "Fog";
    case "drizzle":
      return "Drizzle";
    case "rain":
      return "Rain";
    case "rain_heavy":
      return "Heavy rain";
    case "snow":
      return "Snow";
    case "thunderstorm":
      return "Thunderstorm";
  }
}

/** Compass bearing → 16-point label (N, NNE, NE, …). */
export function compassFromDeg(deg: number): string {
  const dirs = [
    "N", "NNE", "NE", "ENE",
    "E", "ESE", "SE", "SSE",
    "S", "SSW", "SW", "WSW",
    "W", "WNW", "NW", "NNW",
  ];
  const i = Math.round(((deg % 360) / 22.5)) % 16;
  return dirs[i];
}

function climateUrl(lat: number, lng: number): string {
  const params = new URLSearchParams({
    latitude: lat.toFixed(4),
    longitude: lng.toFixed(4),
    current:
      "temperature_2m,apparent_temperature,relative_humidity_2m,wind_speed_10m,wind_gusts_10m,wind_direction_10m,weather_code",
    hourly: "temperature_2m,weather_code,precipitation_probability",
    forecast_hours: "12",
    wind_speed_unit: "kmh",
    timezone: "auto",
  });
  return `https://api.open-meteo.com/v1/forecast?${params.toString()}`;
}

async function fetchClimate(lat: number, lng: number): Promise<LiveClimate | null> {
  try {
    const res = await fetch(climateUrl(lat, lng));
    if (!res.ok) return null;
    const json = (await res.json()) as OpenMeteoResponse;
    if (!json.current) return null;

    const hourly: HourlyPoint[] = [];
    if (json.hourly) {
      const len = Math.min(
        json.hourly.time.length,
        json.hourly.temperature_2m.length,
        json.hourly.weather_code.length,
        json.hourly.precipitation_probability.length,
      );
      const nowMs = Date.parse(json.current.time);
      for (let i = 0; i < len; i++) {
        const t = Date.parse(json.hourly.time[i]);
        if (Number.isFinite(t) && t < nowMs) continue;
        hourly.push({
          time: json.hourly.time[i],
          temperatureC: json.hourly.temperature_2m[i],
          condition: codeToCondition(json.hourly.weather_code[i]),
          precipitationProb: json.hourly.precipitation_probability[i] ?? 0,
        });
        if (hourly.length >= 6) break;
      }
    }

    return {
      temperatureC: json.current.temperature_2m,
      feelsLikeC: json.current.apparent_temperature,
      humidity: json.current.relative_humidity_2m,
      windKph: json.current.wind_speed_10m,
      windGustKph: json.current.wind_gusts_10m,
      windDirectionDeg: json.current.wind_direction_10m,
      condition: codeToCondition(json.current.weather_code),
      observedAt: json.current.time,
      hourly,
    };
  } catch {
    return null;
  }
}

/** Live climate for a single coordinate. Refreshes every 10 minutes. */
export function useLiveClimate(lat: number | null, lng: number | null) {
  return useQuery({
    queryKey: ["climate", lat?.toFixed(3), lng?.toFixed(3)],
    queryFn: () => (lat == null || lng == null ? null : fetchClimate(lat, lng)),
    enabled: lat != null && lng != null,
    staleTime: 10 * 60_000,
    refetchInterval: 10 * 60_000,
    refetchOnWindowFocus: false,
  });
}

/** Map a temperature (°C) to a warm gradient. */
export function temperatureColor(c: number): string {
  if (c <= 10) return "#3B82F6";
  if (c <= 18) return "#22D3EE";
  if (c <= 24) return "#10B981";
  if (c <= 30) return "#F59E0B";
  if (c <= 36) return "#F97316";
  return "#EF4444";
}

/** Map a wind speed (km/h) to a cool gradient. */
export function windColor(kph: number): string {
  if (kph < 5) return "#94A3B8";
  if (kph < 15) return "#60A5FA";
  if (kph < 25) return "#22D3EE";
  if (kph < 40) return "#34D399";
  if (kph < 60) return "#FBBF24";
  return "#F97316";
}

/** Build an evenly-spaced lat/lng grid covering the supplied bounds. */
export function buildGrid(
  minLat: number,
  maxLat: number,
  minLng: number,
  maxLng: number,
  rows: number,
  cols: number,
): Array<{ id: string; lat: number; lng: number }> {
  const out: Array<{ id: string; lat: number; lng: number }> = [];
  const latStep = (maxLat - minLat) / Math.max(1, rows - 1);
  const lngStep = (maxLng - minLng) / Math.max(1, cols - 1);
  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) {
      const lat = +(minLat + r * latStep).toFixed(4);
      const lng = +(minLng + c * lngStep).toFixed(4);
      out.push({ id: `${r}-${c}`, lat, lng });
    }
  }
  return out;
}

/** Coarse climate values for the on-map grid (no hourly, no humidity). */
export type GridClimate = {
  temperatureC: number;
  windKph: number;
  windDirectionDeg: number;
};

type OpenMeteoGridResponse = {
  current?: {
    temperature_2m: number;
    wind_speed_10m: number;
    wind_direction_10m: number;
  };
};

/**
 * Live current values for a whole grid in ONE request. Open-Meteo accepts
 * comma-separated lat/lng pairs and returns an array — a 36-point overlay is
 * a single HTTP round-trip.
 */
export function useGridClimate(
  points: Array<{ id: string; lat: number; lng: number }>,
) {
  const key = useMemo(
    () =>
      points.map((p) => `${p.lat.toFixed(3)},${p.lng.toFixed(3)}`).join("|"),
    [points],
  );

  return useQuery({
    queryKey: ["climate-grid", key],
    queryFn: async (): Promise<Array<GridClimate | null>> => {
      if (points.length === 0) return [];
      const params = new URLSearchParams({
        latitude: points.map((p) => p.lat.toFixed(4)).join(","),
        longitude: points.map((p) => p.lng.toFixed(4)).join(","),
        current: "temperature_2m,wind_speed_10m,wind_direction_10m",
        wind_speed_unit: "kmh",
        timezone: "auto",
      });
      try {
        const res = await fetch(
          `https://api.open-meteo.com/v1/forecast?${params.toString()}`,
        );
        if (!res.ok) return points.map(() => null);
        const json = await res.json();
        const arr = Array.isArray(json) ? json : [json];
        return points.map((_, i) => {
          const entry = arr[i] as OpenMeteoGridResponse | undefined;
          if (!entry?.current) return null;
          return {
            temperatureC: entry.current.temperature_2m,
            windKph: entry.current.wind_speed_10m,
            windDirectionDeg: entry.current.wind_direction_10m,
          };
        });
      } catch {
        return points.map(() => null);
      }
    },
    staleTime: 10 * 60_000,
    refetchInterval: 10 * 60_000,
    refetchOnWindowFocus: false,
  });
}

/** Beaufort-style descriptive label for a given wind speed (km/h). */
export function windLabel(kph: number): string {
  if (kph < 1) return "Calm";
  if (kph < 6) return "Light air";
  if (kph < 12) return "Light breeze";
  if (kph < 20) return "Gentle";
  if (kph < 29) return "Moderate";
  if (kph < 39) return "Fresh";
  if (kph < 50) return "Strong";
  if (kph < 62) return "Near gale";
  return "Gale";
}
