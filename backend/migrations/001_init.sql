-- WindOps Phase 1 schema: admin registry + live dashboard tables + time-series storage
-- Requires PostgreSQL 14+ and TimescaleDB extension

CREATE EXTENSION IF NOT EXISTS timescaledb;
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- ---------------------------------------------------------------------------
-- Customers (admin panel - Phase 2 UI; schema ready now)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS customers (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  name TEXT NOT NULL UNIQUE,
  created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- ---------------------------------------------------------------------------
-- Turbines / devices (IMEI registry + dashboard live view)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS turbines (
  id SERIAL PRIMARY KEY,
  customer_id UUID REFERENCES customers(id) ON DELETE SET NULL,
  imei TEXT UNIQUE,
  id_number TEXT,
  name TEXT NOT NULL,
  model_type SMALLINT NOT NULL CHECK (model_type BETWEEN 1 AND 11),
  model_variant TEXT,
  status TEXT NOT NULL CHECK (status IN ('online','offline','standby','maintenance')) DEFAULT 'offline',
  raw_status TEXT,
  power_mw NUMERIC(8,3) NOT NULL DEFAULT 0,
  wind_speed NUMERIC(6,2) NOT NULL DEFAULT 0,
  capacity_mw NUMERIC(6,2) NOT NULL DEFAULT 2.0,
  rpm INT NOT NULL DEFAULT 0,
  temperature NUMERIC(6,2) NOT NULL DEFAULT 0,
  lat NUMERIC(9,5) NOT NULL DEFAULT 0,
  lng NUMERIC(9,5) NOT NULL DEFAULT 0,
  model TEXT NOT NULL DEFAULT 'Wind Turbine',
  installed_at DATE NOT NULL DEFAULT CURRENT_DATE,
  mqtt_username TEXT,
  mqtt_password_hash TEXT,
  is_active BOOLEAN NOT NULL DEFAULT true,
  last_seen_at TIMESTAMPTZ,
  created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
  updated_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_turbines_customer ON turbines(customer_id);
CREATE INDEX IF NOT EXISTS idx_turbines_active ON turbines(is_active) WHERE is_active = true;

-- ---------------------------------------------------------------------------
-- High-volume telemetry (TimescaleDB hypertable)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS telemetry_events (
  time TIMESTAMPTZ NOT NULL,
  imei TEXT NOT NULL,
  model_type SMALLINT NOT NULL,
  message_type TEXT NOT NULL DEFAULT 'telemetry',
  payload JSONB NOT NULL
);

SELECT create_hypertable('telemetry_events', 'time', if_not_exists => TRUE);

CREATE INDEX IF NOT EXISTS idx_telemetry_imei_time ON telemetry_events (imei, time DESC);

ALTER TABLE telemetry_events SET (
  timescaledb.compress,
  timescaledb.compress_segmentby = 'imei',
  timescaledb.compress_orderby = 'time DESC'
);

SELECT add_compression_policy('telemetry_events', INTERVAL '7 days', if_not_exists => TRUE);

-- ---------------------------------------------------------------------------
-- Alarms (dashboard-compatible)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS alarms (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  turbine_id INT REFERENCES turbines(id) ON DELETE CASCADE,
  imei TEXT,
  severity TEXT NOT NULL CHECK (severity IN ('critical','warning','info')),
  title TEXT NOT NULL,
  message TEXT NOT NULL,
  raw_status TEXT,
  acknowledged BOOLEAN NOT NULL DEFAULT false,
  created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_alarms_turbine ON alarms(turbine_id, created_at DESC);

-- ---------------------------------------------------------------------------
-- Maintenance (dashboard-compatible, optional seed)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS maintenance_tasks (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  turbine_id INT REFERENCES turbines(id) ON DELETE CASCADE,
  task TEXT NOT NULL,
  status TEXT NOT NULL CHECK (status IN ('scheduled','in_progress','completed','critical')),
  technician TEXT,
  scheduled_for DATE NOT NULL,
  created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS weather_forecast (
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

-- ---------------------------------------------------------------------------
-- Demo seed: one customer + two registered test turbines (Kannupothai area)
-- ---------------------------------------------------------------------------
INSERT INTO customers (name)
VALUES ('Demo Customer')
ON CONFLICT (name) DO NOTHING;

INSERT INTO turbines (
  customer_id, imei, id_number, name, model_type, status,
  power_mw, wind_speed, capacity_mw, rpm, temperature, lat, lng, model,
  mqtt_username, is_active
)
SELECT
  c.id,
  v.imei,
  v.id_number,
  v.name,
  v.model_type,
  'offline',
  0, 0, 2.0, 0, 25,
  v.lat, v.lng,
  v.model,
  v.mqtt_username,
  true
FROM customers c
CROSS JOIN (VALUES
  ('860123456789001', 'T-001', 'Turbine 01', 1, 8.40000, 77.65000, 'Type 1 WTV', 'device_860123456789001'),
  ('860123456789002', 'T-002', 'Turbine 02', 11, 8.40100, 77.65100, 'Type 11 WTS', 'device_860123456789002')
) AS v(imei, id_number, name, model_type, lat, lng, model, mqtt_username)
WHERE c.name = 'Demo Customer'
ON CONFLICT (imei) DO NOTHING;

INSERT INTO weather_forecast (
  forecast_date, temperature, wind_speed, wind_direction,
  humidity, pressure, condition, expected_energy_mwh
)
VALUES
  (CURRENT_DATE, 28.0, 8.5, 'SW', 62, 1012, 'Partly Cloudy', 45.0),
  (CURRENT_DATE + 1, 27.5, 9.0, 'SW', 65, 1010, 'Cloudy', 48.0)
ON CONFLICT (forecast_date) DO NOTHING;
