-- WindOps MySQL schema (Windows VPS fallback when PostgreSQL is not installed)

CREATE DATABASE IF NOT EXISTS windops CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE windops;

CREATE TABLE IF NOT EXISTS customers (
  id CHAR(36) PRIMARY KEY DEFAULT (UUID()),
  name VARCHAR(255) NOT NULL UNIQUE,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS turbines (
  id INT AUTO_INCREMENT PRIMARY KEY,
  customer_id CHAR(36) NULL,
  imei VARCHAR(20) UNIQUE,
  id_number VARCHAR(64) NULL,
  name VARCHAR(255) NOT NULL,
  model_type TINYINT NOT NULL,
  model_variant VARCHAR(8) NULL,
  status ENUM('online','offline','standby','maintenance') NOT NULL DEFAULT 'offline',
  raw_status VARCHAR(255) NULL,
  power_mw DECIMAL(8,3) NOT NULL DEFAULT 0,
  wind_speed DECIMAL(6,2) NOT NULL DEFAULT 0,
  capacity_mw DECIMAL(6,2) NOT NULL DEFAULT 2.0,
  rpm INT NOT NULL DEFAULT 0,
  temperature DECIMAL(6,2) NOT NULL DEFAULT 0,
  lat DECIMAL(9,5) NOT NULL DEFAULT 0,
  lng DECIMAL(9,5) NOT NULL DEFAULT 0,
  model VARCHAR(128) NOT NULL DEFAULT 'Wind Turbine',
  installed_at DATE NOT NULL DEFAULT (CURRENT_DATE),
  mqtt_username VARCHAR(64) NULL,
  is_active TINYINT(1) NOT NULL DEFAULT 1,
  last_seen_at TIMESTAMP NULL,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  CONSTRAINT fk_turbines_customer FOREIGN KEY (customer_id) REFERENCES customers(id) ON DELETE SET NULL
);

CREATE TABLE IF NOT EXISTS telemetry_events (
  id BIGINT AUTO_INCREMENT PRIMARY KEY,
  time TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  imei VARCHAR(20) NOT NULL,
  model_type TINYINT NOT NULL,
  message_type VARCHAR(32) NOT NULL DEFAULT 'telemetry',
  payload JSON NOT NULL,
  INDEX idx_telemetry_imei_time (imei, time DESC)
);

CREATE TABLE IF NOT EXISTS alarms (
  id CHAR(36) PRIMARY KEY DEFAULT (UUID()),
  turbine_id INT NULL,
  imei VARCHAR(20) NULL,
  severity ENUM('critical','warning','info') NOT NULL,
  title VARCHAR(255) NOT NULL,
  message TEXT NOT NULL,
  raw_status VARCHAR(255) NULL,
  acknowledged TINYINT(1) NOT NULL DEFAULT 0,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_alarms_turbine FOREIGN KEY (turbine_id) REFERENCES turbines(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS maintenance_tasks (
  id CHAR(36) PRIMARY KEY DEFAULT (UUID()),
  turbine_id INT NULL,
  task TEXT NOT NULL,
  status ENUM('scheduled','in_progress','completed','critical') NOT NULL,
  technician VARCHAR(128) NULL,
  scheduled_for DATE NOT NULL,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_maint_turbine FOREIGN KEY (turbine_id) REFERENCES turbines(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS weather_forecast (
  id INT AUTO_INCREMENT PRIMARY KEY,
  forecast_date DATE NOT NULL UNIQUE,
  temperature DECIMAL(4,1) NOT NULL,
  wind_speed DECIMAL(4,1) NOT NULL,
  wind_direction VARCHAR(16) NOT NULL,
  humidity INT NOT NULL,
  pressure INT NOT NULL,
  condition_text VARCHAR(64) NOT NULL,
  expected_energy_mwh DECIMAL(6,1) NOT NULL
);

INSERT INTO customers (name) VALUES ('Demo Customer')
ON DUPLICATE KEY UPDATE name = VALUES(name);

INSERT IGNORE INTO turbines (
  customer_id, imei, id_number, name, model_type, lat, lng, model, mqtt_username, is_active
)
SELECT c.id, v.imei, v.id_number, v.name, v.model_type, v.lat, v.lng, v.model, v.mqtt_username, 1
FROM customers c
JOIN (
  SELECT '860123456789001' imei, 'T-001' id_number, 'Turbine 01' name, 1 model_type, 8.40000 lat, 77.65000 lng, 'Type 1 WTV' model, 'device_860123456789001' mqtt_username
  UNION ALL
  SELECT '860123456789002', 'T-002', 'Turbine 02', 11, 8.40100, 77.65100, 'Type 11 WTS', 'device_860123456789002'
) v ON c.name = 'Demo Customer';

INSERT INTO weather_forecast (
  forecast_date, temperature, wind_speed, wind_direction, humidity, pressure, condition_text, expected_energy_mwh
) VALUES
  (CURDATE(), 28.0, 8.5, 'SW', 62, 1012, 'Partly Cloudy', 45.0),
  (DATE_ADD(CURDATE(), INTERVAL 1 DAY), 27.5, 9.0, 'SW', 65, 1010, 'Cloudy', 48.0)
ON DUPLICATE KEY UPDATE temperature = VALUES(temperature);
