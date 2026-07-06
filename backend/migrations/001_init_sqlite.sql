-- WindOps SQLite schema (local file DB for VPS quick start)

CREATE TABLE IF NOT EXISTS customers (
  id TEXT PRIMARY KEY DEFAULT (lower(hex(randomblob(16)))),
  name TEXT NOT NULL UNIQUE,
  created_at TEXT NOT NULL DEFAULT (datetime('now'))
);

CREATE TABLE IF NOT EXISTS turbines (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  customer_id TEXT REFERENCES customers(id) ON DELETE SET NULL,
  imei TEXT UNIQUE,
  id_number TEXT,
  name TEXT NOT NULL,
  model_type INTEGER NOT NULL,
  model_variant TEXT,
  status TEXT NOT NULL DEFAULT 'offline' CHECK (status IN ('online','offline','standby','maintenance')),
  raw_status TEXT,
  power_mw REAL NOT NULL DEFAULT 0,
  wind_speed REAL NOT NULL DEFAULT 0,
  capacity_mw REAL NOT NULL DEFAULT 2.0,
  rpm INTEGER NOT NULL DEFAULT 0,
  temperature REAL NOT NULL DEFAULT 0,
  lat REAL NOT NULL DEFAULT 0,
  lng REAL NOT NULL DEFAULT 0,
  model TEXT NOT NULL DEFAULT 'Wind Turbine',
  installed_at TEXT NOT NULL DEFAULT (date('now')),
  mqtt_username TEXT,
  is_active INTEGER NOT NULL DEFAULT 1,
  last_seen_at TEXT,
  created_at TEXT NOT NULL DEFAULT (datetime('now')),
  updated_at TEXT NOT NULL DEFAULT (datetime('now'))
);

CREATE TABLE IF NOT EXISTS telemetry_events (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  time TEXT NOT NULL DEFAULT (datetime('now')),
  imei TEXT NOT NULL,
  model_type INTEGER NOT NULL,
  message_type TEXT NOT NULL DEFAULT 'telemetry',
  payload TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_telemetry_imei_time ON telemetry_events (imei, time DESC);

CREATE TABLE IF NOT EXISTS alarms (
  id TEXT PRIMARY KEY DEFAULT (lower(hex(randomblob(16)))),
  turbine_id INTEGER REFERENCES turbines(id) ON DELETE CASCADE,
  imei TEXT,
  severity TEXT NOT NULL CHECK (severity IN ('critical','warning','info')),
  title TEXT NOT NULL,
  message TEXT NOT NULL,
  raw_status TEXT,
  acknowledged INTEGER NOT NULL DEFAULT 0,
  created_at TEXT NOT NULL DEFAULT (datetime('now'))
);

CREATE TABLE IF NOT EXISTS maintenance_tasks (
  id TEXT PRIMARY KEY DEFAULT (lower(hex(randomblob(16)))),
  turbine_id INTEGER REFERENCES turbines(id) ON DELETE CASCADE,
  task TEXT NOT NULL,
  status TEXT NOT NULL,
  technician TEXT,
  scheduled_for TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT (datetime('now'))
);

CREATE TABLE IF NOT EXISTS weather_forecast (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  forecast_date TEXT NOT NULL UNIQUE,
  temperature REAL NOT NULL,
  wind_speed REAL NOT NULL,
  wind_direction TEXT NOT NULL,
  humidity INTEGER NOT NULL,
  pressure INTEGER NOT NULL,
  condition_text TEXT NOT NULL,
  expected_energy_mwh REAL NOT NULL
);

INSERT OR IGNORE INTO customers (name) VALUES ('Demo Customer');

INSERT OR IGNORE INTO turbines (
  customer_id, imei, id_number, name, model_type, lat, lng, model, mqtt_username, is_active
)
SELECT c.id, '860123456789001', 'T-001', 'Turbine 01', 1, 8.40000, 77.65000, 'Type 1 WTV', 'device_860123456789001', 1
FROM customers c WHERE c.name = 'Demo Customer';

INSERT OR IGNORE INTO turbines (
  customer_id, imei, id_number, name, model_type, lat, lng, model, mqtt_username, is_active
)
SELECT c.id, '860123456789002', 'T-002', 'Turbine 02', 11, 8.40100, 77.65100, 'Type 11 WTS', 'device_860123456789002', 1
FROM customers c WHERE c.name = 'Demo Customer';

INSERT OR IGNORE INTO weather_forecast (
  forecast_date, temperature, wind_speed, wind_direction, humidity, pressure, condition_text, expected_energy_mwh
) VALUES
  (date('now'), 28.0, 8.5, 'SW', 62, 1012, 'Partly Cloudy', 45.0),
  (date('now', '+1 day'), 27.5, 9.0, 'SW', 65, 1010, 'Cloudy', 48.0);
