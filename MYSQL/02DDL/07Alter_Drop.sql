DESCRIBE members;

ALTER TABLE members ADD phone_number varchar(13);

ALTER TABLE members RENAME COLUMN phone_number TO phone_no;

CREATE TABLE Dummy ( dummy_data INT PRIMARY KEY NOT NULL );

DESCRIBE Dummy;

DROP TABLE Dummy;

ALTER TABLE members ADD COLUMN is_active TINYINT NOT NULL DEFAULT 1;
-- Add is_active column to members table

ALTER TABLE modules ADD COLUMN is_active TINYINT NOT NULL DEFAULT 1;
-- Add is_active column to modules table

ALTER TABLE topics ADD COLUMN is_active TINYINT NOT NULL DEFAULT 1;
-- Add is_active column to topics table

ALTER TABLE discussions
ADD COLUMN updated_at TIMESTAMP NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
ADD COLUMN is_active TINYINT NOT NULL DEFAULT 1;
-- Add is_active column to discussions table and updated_at column to track the last update timestamp

DESCRIBE discussions;