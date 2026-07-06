// Global region selector.
//
// One context value powers every page so the numbers and the map both follow
// the same filter — no more drift between a turbine list filtered one way and
// a chart computed against a different scope. The current region id is
// persisted to localStorage so navigation and reloads preserve user intent.

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";
import {
  ALL_REGIONS_ID,
  REGIONS,
  regionForCoords,
  type Region,
  type Turbine,
} from "@/lib/data";

const STORAGE_KEY = "windflow.region";

type RegionContextValue = {
  regionId: string;
  setRegionId: (id: string) => void;
  /** Selected region object, or null when "All Regions" is active. */
  region: Region | null;
  /** True when the user is viewing every region at once. */
  isAll: boolean;
  /** Filter a turbine list down to whatever region is currently active. */
  filterTurbines: (turbines: Turbine[]) => Turbine[];
};

const RegionContext = createContext<RegionContextValue | null>(null);

export function RegionProvider({ children }: { children: ReactNode }) {
  const [regionId, setRegionIdState] = useState<string>(ALL_REGIONS_ID);

  // Pick up the persisted value on mount (deferred to the client because the
  // initial server render must not read localStorage).
  useEffect(() => {
    try {
      const saved = window.localStorage.getItem(STORAGE_KEY);
      if (saved && (saved === ALL_REGIONS_ID || REGIONS.some((r) => r.id === saved))) {
        setRegionIdState(saved);
      }
    } catch {
      // localStorage may be blocked in restrictive sandboxes — ignore.
    }
  }, []);

  const setRegionId = useCallback((id: string) => {
    setRegionIdState(id);
    try {
      window.localStorage.setItem(STORAGE_KEY, id);
    } catch {
      // ignore
    }
  }, []);

  const region = useMemo<Region | null>(() => {
    if (regionId === ALL_REGIONS_ID) return null;
    return REGIONS.find((r) => r.id === regionId) ?? null;
  }, [regionId]);

  const filterTurbines = useCallback(
    (turbines: Turbine[]) => {
      if (regionId === ALL_REGIONS_ID) return turbines;
      return turbines.filter((t) => regionForCoords(t.lat, t.lng).id === regionId);
    },
    [regionId],
  );

  const value = useMemo<RegionContextValue>(
    () => ({
      regionId,
      setRegionId,
      region,
      isAll: regionId === ALL_REGIONS_ID,
      filterTurbines,
    }),
    [regionId, setRegionId, region, filterTurbines],
  );

  return <RegionContext.Provider value={value}>{children}</RegionContext.Provider>;
}

export function useRegion(): RegionContextValue {
  const v = useContext(RegionContext);
  if (!v) throw new Error("useRegion must be used inside <RegionProvider>");
  return v;
}
