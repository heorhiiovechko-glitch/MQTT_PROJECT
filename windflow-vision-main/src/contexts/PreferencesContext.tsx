import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";

export type WindUnit = "kmh" | "mph" | "ms";
export type TempUnit = "c" | "f";
export type PowerUnit = "mw" | "kw";
export type Density = "comfortable" | "compact";

export type NotificationPrefs = {
  criticalAlarms: boolean;
  maintenance: boolean;
  digest: boolean;
  weather: boolean;
};

export type Preferences = {
  windUnit: WindUnit;
  tempUnit: TempUnit;
  powerUnit: PowerUnit;
  accent: "teal" | "slate" | "blue";
  density: Density;
  notifications: NotificationPrefs;
};

const DEFAULTS: Preferences = {
  windUnit: "kmh",
  tempUnit: "c",
  powerUnit: "mw",
  accent: "teal",
  density: "comfortable",
  notifications: {
    criticalAlarms: true,
    maintenance: true,
    digest: false,
    weather: false,
  },
};

const STORAGE_KEY = "windflow-prefs";

type Ctx = {
  prefs: Preferences;
  update: <K extends keyof Preferences>(key: K, value: Preferences[K]) => void;
  updateNotification: (key: keyof NotificationPrefs, value: boolean) => void;
  reset: () => void;
};

const PreferencesCtx = createContext<Ctx>({
  prefs: DEFAULTS,
  update: () => {},
  updateNotification: () => {},
  reset: () => {},
});

function loadPrefs(): Preferences {
  if (typeof window === "undefined") return DEFAULTS;
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) return DEFAULTS;
    const parsed = JSON.parse(raw);
    return {
      ...DEFAULTS,
      ...parsed,
      notifications: { ...DEFAULTS.notifications, ...(parsed?.notifications ?? {}) },
    };
  } catch {
    return DEFAULTS;
  }
}

export function PreferencesProvider({ children }: { children: ReactNode }) {
  const [prefs, setPrefs] = useState<Preferences>(DEFAULTS);

  // Hydrate from localStorage after mount (SSR-safe).
  useEffect(() => {
    setPrefs(loadPrefs());
  }, []);

  // Persist on every change.
  useEffect(() => {
    if (typeof window === "undefined") return;
    try {
      window.localStorage.setItem(STORAGE_KEY, JSON.stringify(prefs));
    } catch {
      /* ignore quota */
    }
  }, [prefs]);

  const update = useCallback(
    <K extends keyof Preferences>(key: K, value: Preferences[K]) => {
      setPrefs((p) => ({ ...p, [key]: value }));
    },
    [],
  );

  const updateNotification = useCallback(
    (key: keyof NotificationPrefs, value: boolean) => {
      setPrefs((p) => ({
        ...p,
        notifications: { ...p.notifications, [key]: value },
      }));
    },
    [],
  );

  const reset = useCallback(() => setPrefs(DEFAULTS), []);

  const value = useMemo(
    () => ({ prefs, update, updateNotification, reset }),
    [prefs, update, updateNotification, reset],
  );

  return (
    <PreferencesCtx.Provider value={value}>{children}</PreferencesCtx.Provider>
  );
}

export function usePreferences() {
  return useContext(PreferencesCtx);
}

// ---- Unit converters -------------------------------------------------------

export function convertWindKmh(
  valueKmh: number,
  unit: WindUnit,
): { value: number; suffix: string } {
  if (unit === "mph")
    return { value: +(valueKmh * 0.621371).toFixed(1), suffix: "mph" };
  if (unit === "ms")
    return { value: +(valueKmh / 3.6).toFixed(1), suffix: "m/s" };
  return { value: +valueKmh.toFixed(1), suffix: "km/h" };
}

export function convertTempC(
  valueC: number,
  unit: TempUnit,
): { value: number; suffix: string } {
  if (unit === "f")
    return { value: +((valueC * 9) / 5 + 32).toFixed(1), suffix: "°F" };
  return { value: +valueC.toFixed(1), suffix: "°C" };
}

export function convertPowerMw(
  valueMw: number,
  unit: PowerUnit,
): { value: number; suffix: string } {
  if (unit === "kw")
    return { value: Math.round(valueMw * 1000), suffix: "kW" };
  return { value: +valueMw.toFixed(2), suffix: "MW" };
}
