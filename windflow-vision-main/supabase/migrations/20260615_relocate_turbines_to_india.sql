-- Relocate seed turbine coordinates from NYC to the Jaisalmer wind farm region
-- (Rajasthan, India). Uses deterministic offsets so runs are reproducible per id.

UPDATE public.turbines
SET
  lat = ROUND((26.9157 + ((id * 37) % 100 - 50) * 0.0008)::numeric, 5),
  lng = ROUND((70.9083 + ((id * 53) % 100 - 50) * 0.0009)::numeric, 5);
