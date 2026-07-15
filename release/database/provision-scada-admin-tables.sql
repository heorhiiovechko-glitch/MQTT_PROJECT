CREATE TABLE IF NOT EXISTS device_type (
  Device_Type_ID int unsigned NOT NULL AUTO_INCREMENT PRIMARY KEY,
  Device_Type varchar(64) NOT NULL DEFAULT '',
  Description varchar(255) NOT NULL DEFAULT '',
  Status tinyint NOT NULL DEFAULT 1
);

INSERT IGNORE INTO device_type (Device_Type_ID, Device_Type, Description, Status)
SELECT type_id, type_name, CONCAT('Target: ', target_table), is_active
FROM device_type_master;

CREATE TABLE IF NOT EXISTS user_type (
  User_Type_ID int unsigned NOT NULL PRIMARY KEY,
  User_Type varchar(64) NOT NULL DEFAULT '',
  User_Type_Description varchar(255) NOT NULL DEFAULT ''
);

INSERT IGNORE INTO user_type (User_Type_ID, User_Type, User_Type_Description) VALUES
(1, 'Owner', 'Fleet owner / system administrator'),
(2, 'Super Admin', 'Super administrator with full menu'),
(3, 'Admin', 'Customer administrator'),
(4, 'Customer', 'Site operator / customer user'),
(5, 'Demo', 'Demo account');
