-- Relocate seed turbine coordinates to Kannupothai in the Radhapuram / Panagudi
-- wind corridor, Tirunelveli district, Tamil Nadu (replaces the earlier Jaisalmer
-- placement). Deterministic per-id offsets so runs are reproducible.

UPDATE public.turbines
SET
  lat = ROUND((8.4 + ((id * 37) % 100 - 50) * 0.0008)::numeric, 5),
  lng = ROUND((77.65 + ((id * 53) % 100 - 50) * 0.0009)::numeric, 5);
