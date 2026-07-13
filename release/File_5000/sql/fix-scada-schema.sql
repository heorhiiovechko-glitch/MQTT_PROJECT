-- Fix ChennaiSCADA schema mismatches blocking device_register updates and inserts.
-- Run as chennai_scada_app or root against va_master / customer DBs.

USE va_master;

-- Windows MySQL (lower_case_table_names=1) treats Status and status as the same column.
-- Rename the device enabled flag, then add the live telemetry cache columns the SCADA service expects.
ALTER TABLE device_register
  CHANGE COLUMN Status Register_Status tinyint unsigned NOT NULL DEFAULT 1;

ALTER TABLE device_register
  ADD COLUMN status varchar(64) NULL AFTER Register_Status,
  ADD COLUMN date_m varchar(16) NULL,
  ADD COLUMN time_m varchar(16) NULL,
  ADD COLUMN windspeed varchar(16) NULL,
  ADD COLUMN power varchar(16) NULL,
  ADD COLUMN Gen1_Max varchar(32) NULL,
  ADD COLUMN Gen2_Max varchar(32) NULL,
  ADD COLUMN Gen1_Hours_Max varchar(32) NULL,
  ADD COLUMN Gen2_Hours_Max varchar(32) NULL;

USE va_muthu;

-- Error-path status inserts omit date/time; allow empty defaults.
ALTER TABLE current_status
  MODIFY COLUMN date varchar(32) NULL DEFAULT '',
  MODIFY COLUMN time varchar(32) NULL DEFAULT '';

-- Some Type 6 devices append 'A' to phase current readings (e.g. 99.97A).
ALTER TABLE device_data_f6
  MODIFY COLUMN RPhase_Current varchar(16) NOT NULL DEFAULT '0',
  MODIFY COLUMN YPhase_Current varchar(16) NOT NULL DEFAULT '0',
  MODIFY COLUMN BPhase_Current varchar(16) NOT NULL DEFAULT '0';
