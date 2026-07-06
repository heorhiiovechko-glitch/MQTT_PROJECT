-- Distribute the seeded turbines across the three southern-Tamil-Nadu wind
-- corridor regions (Kannupothai, Muppandal, Aralvaymozhi) instead of bunching
-- them all at one anchor. Assigns each turbine to a region by `id % 3` so the
-- split stays roughly 1/3 per region for any seed size, and applies a small
-- deterministic per-id offset so individual turbines don't overlap.
--
-- Region anchors here MUST match the REGIONS array in src/lib/data.ts.

UPDATE public.turbines
SET
  lat = CASE (id % 3)
    -- Kannupothai (region 0): 8.40, 77.65
    WHEN 0 THEN ROUND((8.40 + ((id * 37) % 100 - 50) * 0.0008)::numeric, 5)
    -- Muppandal     (region 1): 8.25, 77.55
    WHEN 1 THEN ROUND((8.25 + ((id * 37) % 100 - 50) * 0.0008)::numeric, 5)
    -- Aralvaymozhi  (region 2): 8.35, 77.45
    ELSE        ROUND((8.35 + ((id * 37) % 100 - 50) * 0.0008)::numeric, 5)
  END,
  lng = CASE (id % 3)
    WHEN 0 THEN ROUND((77.65 + ((id * 53) % 100 - 50) * 0.0009)::numeric, 5)
    WHEN 1 THEN ROUND((77.55 + ((id * 53) % 100 - 50) * 0.0009)::numeric, 5)
    ELSE        ROUND((77.45 + ((id * 53) % 100 - 50) * 0.0009)::numeric, 5)
  END;
