
CREATE TABLE public.turbines (
  id INT PRIMARY KEY,
  name TEXT NOT NULL,
  status TEXT NOT NULL CHECK (status IN ('online','offline','standby','maintenance')) DEFAULT 'online',
  power_mw NUMERIC(4,2) NOT NULL DEFAULT 0,
  wind_speed NUMERIC(4,1) NOT NULL DEFAULT 0,
  capacity_mw NUMERIC(4,2) NOT NULL DEFAULT 3.5,
  rpm INT NOT NULL DEFAULT 0,
  temperature NUMERIC(4,1) NOT NULL DEFAULT 18,
  lat NUMERIC(8,5) NOT NULL,
  lng NUMERIC(8,5) NOT NULL,
  model TEXT NOT NULL DEFAULT 'Vestas V150',
  installed_at DATE NOT NULL DEFAULT '2022-03-15',
  created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);
GRANT SELECT ON public.turbines TO anon, authenticated;
GRANT ALL ON public.turbines TO service_role;
ALTER TABLE public.turbines ENABLE ROW LEVEL SECURITY;
CREATE POLICY "Public read turbines" ON public.turbines FOR SELECT USING (true);

CREATE TABLE public.alarms (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  turbine_id INT REFERENCES public.turbines(id) ON DELETE CASCADE,
  severity TEXT NOT NULL CHECK (severity IN ('critical','warning','info')),
  title TEXT NOT NULL,
  message TEXT NOT NULL,
  acknowledged BOOLEAN NOT NULL DEFAULT false,
  created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);
GRANT SELECT ON public.alarms TO anon, authenticated;
GRANT ALL ON public.alarms TO service_role;
ALTER TABLE public.alarms ENABLE ROW LEVEL SECURITY;
CREATE POLICY "Public read alarms" ON public.alarms FOR SELECT USING (true);

CREATE TABLE public.maintenance_tasks (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  turbine_id INT REFERENCES public.turbines(id) ON DELETE CASCADE,
  task TEXT NOT NULL,
  status TEXT NOT NULL CHECK (status IN ('scheduled','in_progress','completed','critical')),
  technician TEXT,
  scheduled_for DATE NOT NULL,
  created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);
GRANT SELECT ON public.maintenance_tasks TO anon, authenticated;
GRANT ALL ON public.maintenance_tasks TO service_role;
ALTER TABLE public.maintenance_tasks ENABLE ROW LEVEL SECURITY;
CREATE POLICY "Public read maintenance" ON public.maintenance_tasks FOR SELECT USING (true);

CREATE TABLE public.weather_forecast (
  id SERIAL PRIMARY KEY,
  forecast_date DATE NOT NULL UNIQUE,
  temperature NUMERIC(4,1) NOT NULL,
  wind_speed NUMERIC(4,1) NOT NULL,
  wind_direction TEXT NOT NULL,
  humidity INT NOT NULL,
  pressure INT NOT NULL,
  condition TEXT NOT NULL,
  expected_energy_mwh NUMERIC(6,1) NOT NULL
);
GRANT SELECT ON public.weather_forecast TO anon, authenticated;
GRANT ALL ON public.weather_forecast TO service_role;
ALTER TABLE public.weather_forecast ENABLE ROW LEVEL SECURITY;
CREATE POLICY "Public read weather" ON public.weather_forecast FOR SELECT USING (true);

-- Seed turbines (30)
INSERT INTO public.turbines (id, name, status, power_mw, wind_speed, rpm, temperature, lat, lng)
SELECT 
  i,
  'Turbine ' || LPAD(i::text, 2, '0'),
  CASE WHEN i IN (15, 23) THEN 'maintenance' WHEN i = 7 THEN 'standby' ELSE 'online' END,
  CASE WHEN i IN (15, 23) THEN 0 WHEN i = 7 THEN 0.4 ELSE ROUND((2.8 + random()*0.6)::numeric, 2) END,
  ROUND((14 + random()*8)::numeric, 1),
  CASE WHEN i IN (15, 23) THEN 0 ELSE (12 + (random()*6)::int) END,
  ROUND((16 + random()*5)::numeric, 1),
  ROUND((40.7128 + (random()-0.5)*0.04)::numeric, 5),
  ROUND((-74.006 + (random()-0.5)*0.04)::numeric, 5)
FROM generate_series(1, 30) AS i;

-- Seed alarms
INSERT INTO public.alarms (turbine_id, severity, title, message) VALUES
  (15, 'critical', 'Gearbox Temperature High', 'Gearbox temperature exceeded 85°C threshold'),
  (23, 'warning', 'Vibration Anomaly', 'Tower vibration above normal range'),
  (7, 'warning', 'Reduced Output', 'Power output 60% below expected'),
  (3, 'info', 'Scheduled Inspection Due', 'Quarterly inspection due in 5 days'),
  (12, 'info', 'Software Update Available', 'Firmware v4.2.1 ready to install'),
  (19, 'warning', 'Yaw Misalignment', 'Yaw angle off by 8 degrees'),
  (4, 'info', 'Oil Level Low', 'Lubrication oil at 35% capacity'),
  (28, 'critical', 'Brake System Alert', 'Emergency brake pad wear detected');

-- Seed maintenance tasks
INSERT INTO public.maintenance_tasks (turbine_id, task, status, technician, scheduled_for) VALUES
  (15, 'Gearbox replacement', 'in_progress', 'M. Schmidt', CURRENT_DATE),
  (23, 'Blade inspection', 'in_progress', 'A. Johansson', CURRENT_DATE),
  (28, 'Brake pad replacement', 'critical', 'L. Müller', CURRENT_DATE + 1),
  (3, 'Quarterly inspection', 'scheduled', 'R. Tanaka', CURRENT_DATE + 5),
  (12, 'Firmware update', 'scheduled', 'S. Park', CURRENT_DATE + 7),
  (4, 'Oil refill', 'scheduled', 'M. Schmidt', CURRENT_DATE + 3),
  (1, 'Annual service', 'completed', 'A. Johansson', CURRENT_DATE - 14),
  (8, 'Sensor calibration', 'completed', 'R. Tanaka', CURRENT_DATE - 21),
  (22, 'Blade cleaning', 'completed', 'L. Müller', CURRENT_DATE - 7);

-- Seed weather (7 days)
INSERT INTO public.weather_forecast (forecast_date, temperature, wind_speed, wind_direction, humidity, pressure, condition, expected_energy_mwh) VALUES
  (CURRENT_DATE, 18.0, 18.0, 'NW', 56, 1015, 'Partly Cloudy', 192.7),
  (CURRENT_DATE+1, 17.5, 22.0, 'NW', 62, 1012, 'Windy', 245.3),
  (CURRENT_DATE+2, 19.2, 15.5, 'W', 58, 1018, 'Clear', 168.4),
  (CURRENT_DATE+3, 20.1, 12.0, 'SW', 65, 1020, 'Sunny', 142.8),
  (CURRENT_DATE+4, 16.8, 24.5, 'N', 70, 1009, 'Rainy', 268.1),
  (CURRENT_DATE+5, 15.5, 28.0, 'N', 72, 1005, 'Stormy', 295.6),
  (CURRENT_DATE+6, 17.0, 19.5, 'NW', 60, 1014, 'Cloudy', 210.2);
