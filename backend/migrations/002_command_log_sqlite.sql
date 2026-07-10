-- Phase C: command audit log

CREATE TABLE IF NOT EXISTS command_log (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  imei TEXT NOT NULL,
  command TEXT NOT NULL,
  channel TEXT NOT NULL,
  requested_by TEXT,
  result TEXT,
  created_at TEXT NOT NULL DEFAULT (datetime('now'))
);

CREATE INDEX IF NOT EXISTS idx_command_log_imei ON command_log (imei, created_at DESC);
