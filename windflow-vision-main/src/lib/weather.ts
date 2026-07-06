// Open-Meteo client — no API key, no signup, generous free quota.
// https://open-meteo.com/

import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { KANNUPOTHAI } from "@/lib/data";

export type Coords = { lat: number; lng: number };

export type CurrentWeather = {
  time: string;
  temperature: number;
  apparentTemperature: number;
  humidity: number;
  precipitation: number;
  weatherCode: number;
  windSpeed: number; // m/s
  windDirection: number;
  surfacePressure: number;
};

export type HourlyPoint = {
  time: string;
  temperature: number;
  humidity: number;
  precipitation: number;
  windSpeed: number;
  weatherCode: number;
};

export type DailyPoint = {
  date: string;
  tempMax: number;
  tempMin: number;
  precipitationSum: number;
  windMax: number;
  weatherCode: number;
  sunrise: string;
  sunset: string;
  uvIndexMax: number;
};

export type WeatherResponse = {
  current: CurrentWeather;
  hourly: HourlyPoint[];
  daily: DailyPoint[];
  timezone: string;
};

const ENDPOINT = "https://api.open-meteo.com/v1/forecast";

async function fetchWeather(coords: Coords): Promise<WeatherResponse> {
  const params = new URLSearchParams({
    latitude: String(coords.lat),
    longitude: String(coords.lng),
    current:
      "temperature_2m,relative_humidity_2m,apparent_temperature,precipitation,weather_code,wind_speed_10m,wind_direction_10m,surface_pressure",
    hourly:
      "temperature_2m,relative_humidity_2m,precipitation,wind_speed_10m,weather_code",
    daily:
      "temperature_2m_max,temperature_2m_min,precipitation_sum,weather_code,wind_speed_10m_max,sunrise,sunset,uv_index_max",
    timezone: "auto",
    past_days: "7",
    forecast_days: "7",
    wind_speed_unit: "ms",
  });
  const res = await fetch(`${ENDPOINT}?${params.toString()}`);
  if (!res.ok) throw new Error(`Weather request failed: ${res.status}`);
  const j = await res.json();
  return {
    current: {
      time: j.current.time,
      temperature: j.current.temperature_2m,
      apparentTemperature: j.current.apparent_temperature,
      humidity: j.current.relative_humidity_2m,
      precipitation: j.current.precipitation,
      weatherCode: j.current.weather_code,
      windSpeed: j.current.wind_speed_10m,
      windDirection: j.current.wind_direction_10m,
      surfacePressure: j.current.surface_pressure,
    },
    hourly: (j.hourly.time as string[]).map((t, i) => ({
      time: t,
      temperature: j.hourly.temperature_2m[i],
      humidity: j.hourly.relative_humidity_2m[i],
      precipitation: j.hourly.precipitation[i],
      windSpeed: j.hourly.wind_speed_10m[i],
      weatherCode: j.hourly.weather_code[i],
    })),
    daily: (j.daily.time as string[]).map((d, i) => ({
      date: d,
      tempMax: j.daily.temperature_2m_max[i],
      tempMin: j.daily.temperature_2m_min[i],
      precipitationSum: j.daily.precipitation_sum[i],
      windMax: j.daily.wind_speed_10m_max[i],
      weatherCode: j.daily.weather_code[i],
      sunrise: j.daily.sunrise[i],
      sunset: j.daily.sunset[i],
      uvIndexMax: j.daily.uv_index_max[i],
    })),
    timezone: j.timezone,
  };
}

export function useWeather(coords: Coords | null) {
  return useQuery({
    queryKey: ["weather", coords?.lat, coords?.lng],
    queryFn: () => fetchWeather(coords!),
    enabled: !!coords,
    staleTime: 5 * 60 * 1000,
    refetchInterval: 10 * 60 * 1000,
  });
}

// ---- Geolocation -----------------------------------------------------------

export type GeoStatus = "pending" | "ready" | "denied" | "unavailable";

export function useGeolocation(fallback: Coords = KANNUPOTHAI): {
  coords: Coords;
  status: GeoStatus;
  request: () => void;
} {
  const [coords, setCoords] = useState<Coords>(fallback);
  const [status, setStatus] = useState<GeoStatus>("pending");

  const request = () => {
    if (typeof navigator === "undefined" || !navigator.geolocation) {
      setStatus("unavailable");
      return;
    }
    setStatus("pending");
    navigator.geolocation.getCurrentPosition(
      (pos) => {
        setCoords({ lat: pos.coords.latitude, lng: pos.coords.longitude });
        setStatus("ready");
      },
      () => setStatus("denied"),
      { timeout: 6000, maximumAge: 5 * 60 * 1000 },
    );
  };

  useEffect(() => {
    request();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  return { coords, status, request };
}

// ---- Reverse geocoding (Nominatim) -----------------------------------------

export function useLocationName(coords: Coords | null) {
  return useQuery({
    queryKey: ["location-name", coords?.lat?.toFixed(2), coords?.lng?.toFixed(2)],
    queryFn: async () => {
      const r = await fetch(
        `https://nominatim.openstreetmap.org/reverse?lat=${coords!.lat}&lon=${
          coords!.lng
        }&format=json&zoom=10`,
        { headers: { Accept: "application/json" } },
      );
      if (!r.ok) return null;
      const j = await r.json();
      const a = j.address ?? {};
      const place =
        a.city ||
        a.town ||
        a.village ||
        a.hamlet ||
        a.suburb ||
        a.county ||
        a.state_district ||
        "Unknown location";
      const region = a.state || a.country || "";
      return region ? `${place}, ${region}` : place;
    },
    enabled: !!coords,
    staleTime: 60 * 60 * 1000,
    retry: 1,
  });
}

// ---- WMO weather-code mapping ---------------------------------------------

export type WeatherIcon = "sun" | "cloud" | "rain" | "snow" | "storm" | "fog";

export function describeWeatherCode(code: number): {
  label: string;
  icon: WeatherIcon;
} {
  if (code === 0) return { label: "Clear sky", icon: "sun" };
  if (code === 1) return { label: "Mainly clear", icon: "sun" };
  if (code === 2) return { label: "Partly cloudy", icon: "cloud" };
  if (code === 3) return { label: "Overcast", icon: "cloud" };
  if (code === 45 || code === 48) return { label: "Foggy", icon: "fog" };
  if (code >= 51 && code <= 57) return { label: "Drizzle", icon: "rain" };
  if (code >= 61 && code <= 67) return { label: "Rain", icon: "rain" };
  if (code >= 71 && code <= 77) return { label: "Snow", icon: "snow" };
  if (code >= 80 && code <= 82) return { label: "Rain showers", icon: "rain" };
  if (code === 85 || code === 86) return { label: "Snow showers", icon: "snow" };
  if (code >= 95 && code <= 99) return { label: "Thunderstorm", icon: "storm" };
  return { label: "Unknown", icon: "cloud" };
}

export function cardinalDirection(deg: number): string {
  const dirs = [
    "N",
    "NNE",
    "NE",
    "ENE",
    "E",
    "ESE",
    "SE",
    "SSE",
    "S",
    "SSW",
    "SW",
    "WSW",
    "W",
    "WNW",
    "NW",
    "NNW",
  ];
  return dirs[Math.round(((deg % 360) + 360) % 360 / 22.5) % 16];
}
