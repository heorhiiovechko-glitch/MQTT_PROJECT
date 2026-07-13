-- Provision SCADA PHP dashboard auth tables in va_master
USE va_master;

CREATE TABLE IF NOT EXISTS user_master (
  Account_ID int unsigned NOT NULL AUTO_INCREMENT,
  Firstname varchar(50) NOT NULL DEFAULT '',
  Lastname varchar(50) NOT NULL DEFAULT '',
  Username varchar(50) NOT NULL,
  Password varchar(100) NOT NULL,
  E_Mail varchar(100) NOT NULL DEFAULT '',
  Phone varchar(20) DEFAULT NULL,
  User_Type_ID tinyint unsigned NOT NULL DEFAULT 4,
  AdminAccess varchar(20) NOT NULL DEFAULT 'Enabled',
  In_Time time NOT NULL DEFAULT '00:00:00',
  Out_Time time NOT NULL DEFAULT '23:59:59',
  Parent_ID int unsigned NOT NULL DEFAULT 0,
  Db_Name varchar(30) NOT NULL DEFAULT '',
  Valid_Till date DEFAULT NULL,
  api_key varchar(20) NOT NULL DEFAULT '0',
  Date_Stamp datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (Account_ID),
  UNIQUE KEY uk_user_master_username (Username)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS error_type (
  ID int unsigned NOT NULL AUTO_INCREMENT,
  Error varchar(100) NOT NULL,
  Machine_Status varchar(20) NOT NULL,
  PRIMARY KEY (ID),
  KEY idx_error_type_error (Error)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT IGNORE INTO error_type (Error, Machine_Status) VALUES
  ('run', 'Green'),
  ('running', 'Green'),
  ('normal', 'Green'),
  ('stop', 'Blue'),
  ('stopped', 'Blue'),
  ('idle', 'Blue'),
  ('grid fail', 'Orange'),
  ('grid failure', 'Orange'),
  ('fault', 'Orange'),
  ('warning', 'Orange'),
  ('error', 'Pink'),
  ('comm fail', 'Pink'),
  ('no data', 'Pink'),
  ('offline', 'Pink');

-- Account_ID matches device_register.Account_ID for dashboard device filtering
INSERT INTO user_master
  (Account_ID, Firstname, Lastname, Username, Password, E_Mail, User_Type_ID, AdminAccess, In_Time, Out_Time, Parent_ID, Db_Name, Valid_Till, api_key)
VALUES
  (1, 'Fleet', 'Operator', 'operator', 'Scada@2026', 'operator@localhost', 4, 'Enabled', '00:00:00', '23:59:59', 0, 'va_master', '2030-12-31', '0'),
  (2, 'Muthu', 'Operator', 'muthu', 'Scada@2026', 'muthu@localhost', 4, 'Enabled', '00:00:00', '23:59:59', 0, 'va_muthu', '2030-12-31', '0'),
  (99, 'System', 'Admin', 'admin', 'Scada@2026', 'admin@localhost', 2, 'Enabled', '00:00:00', '23:59:59', 0, 'va_master', '2030-12-31', '0')
ON DUPLICATE KEY UPDATE
  Firstname = VALUES(Firstname),
  Lastname = VALUES(Lastname),
  Password = VALUES(Password),
  User_Type_ID = VALUES(User_Type_ID),
  Db_Name = VALUES(Db_Name),
  AdminAccess = VALUES(AdminAccess);

ALTER TABLE user_master AUTO_INCREMENT = 100;
