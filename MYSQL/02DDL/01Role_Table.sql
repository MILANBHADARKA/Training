CREATE TABLE Roles (
    role_id INT AUTO_INCREMENT PRIMARY KEY,
    role_name VARCHAR(50) NOT NULL
);

DESCRIBE Roles;

SELECT * FROM Roles;

-- add a new column to the Roles table to indicate if the role is active or not
ALTER TABLE roles
ADD COLUMN is_active TINYINT(1) NOT NULL DEFAULT 1;

-- add a new role to the Roles table
UPDATE roles SET role_name = 'JrReconciler' WHERE role_name = 'Reconciler';
INSERT INTO roles (role_name, is_active) VALUES('SrReconciler', 1);