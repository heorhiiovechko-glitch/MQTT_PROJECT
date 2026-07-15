-- Fix ChennaiSCADA schema mismatches blocking device_register updates and inserts.
-- Idempotent: safe to run more than once after a production va_master import.
-- Requires device_register to already exist (import backup first).

USE va_master;

SET @rename_status = IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS
   WHERE TABLE_SCHEMA = 'va_master' AND TABLE_NAME = 'device_register' AND COLUMN_NAME = 'Register_Status') = 0
  AND (SELECT COUNT(*) FROM information_schema.COLUMNS
   WHERE TABLE_SCHEMA = 'va_master' AND TABLE_NAME = 'device_register' AND COLUMN_NAME = 'Status') = 1,
  'ALTER TABLE device_register CHANGE COLUMN Status Register_Status tinyint unsigned NOT NULL DEFAULT 1',
  'SELECT 1'
);
PREPARE stmt FROM @rename_status; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @add_status = IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS
   WHERE TABLE_SCHEMA = 'va_master' AND TABLE_NAME = 'device_register' AND COLUMN_NAME = 'status') = 0,
  'ALTER TABLE device_register ADD COLUMN status varchar(64) NULL AFTER Register_Status',
  'SELECT 1'
);
PREPARE stmt FROM @add_status; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @add_date_m = IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = 'va_master' AND TABLE_NAME = 'device_register' AND COLUMN_NAME = 'date_m') = 0,
  'ALTER TABLE device_register ADD COLUMN date_m varchar(16) NULL', 'SELECT 1');
PREPARE stmt FROM @add_date_m; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @add_time_m = IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = 'va_master' AND TABLE_NAME = 'device_register' AND COLUMN_NAME = 'time_m') = 0,
  'ALTER TABLE device_register ADD COLUMN time_m varchar(16) NULL', 'SELECT 1');
PREPARE stmt FROM @add_time_m; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @add_windspeed = IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = 'va_master' AND TABLE_NAME = 'device_register' AND COLUMN_NAME = 'windspeed') = 0,
  'ALTER TABLE device_register ADD COLUMN windspeed varchar(16) NULL', 'SELECT 1');
PREPARE stmt FROM @add_windspeed; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @add_power = IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = 'va_master' AND TABLE_NAME = 'device_register' AND COLUMN_NAME = 'power') = 0,
  'ALTER TABLE device_register ADD COLUMN power varchar(16) NULL', 'SELECT 1');
PREPARE stmt FROM @add_power; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @add_gen1 = IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = 'va_master' AND TABLE_NAME = 'device_register' AND COLUMN_NAME = 'Gen1_Max') = 0,
  'ALTER TABLE device_register ADD COLUMN Gen1_Max varchar(32) NULL', 'SELECT 1');
PREPARE stmt FROM @add_gen1; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @add_gen2 = IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = 'va_master' AND TABLE_NAME = 'device_register' AND COLUMN_NAME = 'Gen2_Max') = 0,
  'ALTER TABLE device_register ADD COLUMN Gen2_Max varchar(32) NULL', 'SELECT 1');
PREPARE stmt FROM @add_gen2; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @add_gen1h = IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = 'va_master' AND TABLE_NAME = 'device_register' AND COLUMN_NAME = 'Gen1_Hours_Max') = 0,
  'ALTER TABLE device_register ADD COLUMN Gen1_Hours_Max varchar(32) NULL', 'SELECT 1');
PREPARE stmt FROM @add_gen1h; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @add_gen2h = IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = 'va_master' AND TABLE_NAME = 'device_register' AND COLUMN_NAME = 'Gen2_Hours_Max') = 0,
  'ALTER TABLE device_register ADD COLUMN Gen2_Hours_Max varchar(32) NULL', 'SELECT 1');
PREPARE stmt FROM @add_gen2h; EXECUTE stmt; DEALLOCATE PREPARE stmt;

-- Customer DB patches (skip if va_muthu does not exist)
SET @has_va_muthu = (SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME = 'va_muthu');

SET @patch_cs = IF(@has_va_muthu = 1,
  'ALTER TABLE va_muthu.current_status MODIFY COLUMN date varchar(32) NULL DEFAULT '''', MODIFY COLUMN time varchar(32) NULL DEFAULT ''''',
  'SELECT 1');
PREPARE stmt FROM @patch_cs; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @patch_f6 = IF(@has_va_muthu = 1,
  'ALTER TABLE va_muthu.device_data_f6 MODIFY COLUMN RPhase_Current varchar(16) NOT NULL DEFAULT ''0'', MODIFY COLUMN YPhase_Current varchar(16) NOT NULL DEFAULT ''0'', MODIFY COLUMN BPhase_Current varchar(16) NOT NULL DEFAULT ''0''',
  'SELECT 1');
PREPARE stmt FROM @patch_f6; EXECUTE stmt; DEALLOCATE PREPARE stmt;
