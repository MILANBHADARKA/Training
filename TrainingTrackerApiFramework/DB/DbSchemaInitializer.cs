// Module Name: DbSchemaInitializer.cs
// Purpose: Creates and migrates isolated 'training_tracker_api_demo' MySQL schema and seed data.
// Description: Bootstraps normalized tables with 4 roles (Admin, JrReconciler, SrReconciler, Trainee),
//              roles.is_active, progress remarks and is_active, CHECK constraints, trigger
//              trg_progress_completed, view vw_memberprogressdashboard, and PBKDF2 seed accounts.
// Author: Milan Bhadarka

using System;
using MySql.Data.MySqlClient;
using ServiceStack.OrmLite;
using TrainingTrackerApiFramework.Helpers;
using TrainingTrackerApiFramework.Models.POCO;

namespace TrainingTrackerApiFramework.DB
{
    /// <summary>
    /// Bootstraps and migrates the isolated API database schema and initial sample data on server start.
    /// </summary>
    public static class DbSchemaInitializer
    {
        /// <summary>
        /// Ensures target database, new columns, constraints, triggers, views, and baseline rows exist.
        /// </summary>
        /// <remarks>
        /// Called from: Startup.Configuration()
        /// Process Logic:
        /// 1. Creates isolated target database if missing.
        /// 2. Creates normalized tables and runs idempotent ALTER TABLE column migrations.
        /// 3. Recreates trg_progress_completed trigger and vw_memberprogressdashboard view.
        /// 4. Migrates legacy Reconciler role to JrReconciler and ensures all 4 roles and seed accounts exist.
        /// </remarks>
        public static void Initialize()
        {
            string dbName = AppConfigHelper.GetTargetDatabaseName();
            string serverConn = AppConfigHelper.GetServerConnectionString();

            using (var conn = new MySqlConnection(serverConn))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = $"CREATE DATABASE IF NOT EXISTS `{dbName}` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;";
                    cmd.ExecuteNonQuery();
                }
            }

            using (var conn = DbConnectionHelper.OpenMySqlConnection())
            {
                ExecuteDdl(conn, @"
CREATE TABLE IF NOT EXISTS roles (
    role_id INT AUTO_INCREMENT PRIMARY KEY,
    role_name VARCHAR(50) NOT NULL UNIQUE,
    is_active TINYINT(1) NOT NULL DEFAULT 1
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

                ExecuteDdl(conn, @"
CREATE TABLE IF NOT EXISTS batches (
    batch_id INT AUTO_INCREMENT PRIMARY KEY,
    batch_name VARCHAR(100) NOT NULL UNIQUE,
    start_date DATE NOT NULL,
    end_date DATE DEFAULT NULL,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT check_batch_dates CHECK (end_date IS NULL OR end_date >= start_date)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

                ExecuteDdl(conn, @"
CREATE TABLE IF NOT EXISTS modules (
    module_id INT AUTO_INCREMENT PRIMARY KEY,
    module_name VARCHAR(100) NOT NULL UNIQUE,
    description VARCHAR(255) DEFAULT NULL,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

                ExecuteDdl(conn, @"
CREATE TABLE IF NOT EXISTS batch_modules (
    batch_module_id INT AUTO_INCREMENT PRIMARY KEY,
    batch_id INT NOT NULL,
    module_id INT NOT NULL,
    assigned_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY uq_batch_module (batch_id, module_id),
    CONSTRAINT fk_bm_batch FOREIGN KEY (batch_id) REFERENCES batches(batch_id),
    CONSTRAINT fk_bm_module FOREIGN KEY (module_id) REFERENCES modules(module_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

                ExecuteDdl(conn, @"
CREATE TABLE IF NOT EXISTS members (
    member_id INT AUTO_INCREMENT PRIMARY KEY,
    member_name VARCHAR(100) NOT NULL,
    email VARCHAR(100) NOT NULL UNIQUE,
    password VARCHAR(255) NOT NULL,
    batch_id INT DEFAULT NULL,
    role_id INT NOT NULL,
    phone_no VARCHAR(20) DEFAULT NULL,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT fk_member_batch FOREIGN KEY (batch_id) REFERENCES batches(batch_id),
    CONSTRAINT fk_member_role FOREIGN KEY (role_id) REFERENCES roles(role_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

                ExecuteDdl(conn, @"
CREATE TABLE IF NOT EXISTS topics (
    topic_id INT AUTO_INCREMENT PRIMARY KEY,
    module_id INT NOT NULL,
    topic_name VARCHAR(100) NOT NULL,
    target_hours DECIMAL(5,2) NOT NULL DEFAULT 1.00,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    UNIQUE KEY uq_topic_per_module (module_id, topic_name),
    CONSTRAINT fk_topic_module FOREIGN KEY (module_id) REFERENCES modules(module_id),
    CONSTRAINT check_target_hours CHECK (target_hours > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

                ExecuteDdl(conn, @"
CREATE TABLE IF NOT EXISTS progress (
    progress_id INT AUTO_INCREMENT PRIMARY KEY,
    member_id INT NOT NULL,
    topic_id INT NOT NULL,
    hours_spent DECIMAL(5,2) NOT NULL DEFAULT 0.00,
    status ENUM('Not Started','In Progress','Completed') NOT NULL DEFAULT 'Not Started',
    completed_on DATE DEFAULT NULL,
    jr_reconcile ENUM('Pending','Approved','Rejected') NOT NULL DEFAULT 'Pending',
    sr_reconcile ENUM('Pending','Approved','Rejected') NOT NULL DEFAULT 'Pending',
    jr_reconciler_id INT DEFAULT NULL,
    jr_approved_on TIMESTAMP NULL DEFAULT NULL,
    jr_remarks VARCHAR(500) DEFAULT NULL,
    sr_reconciler_id INT DEFAULT NULL,
    sr_approved_on TIMESTAMP NULL DEFAULT NULL,
    sr_remarks VARCHAR(500) DEFAULT NULL,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    UNIQUE KEY uq_progress_member_topic (member_id, topic_id),
    CONSTRAINT fk_progress_member FOREIGN KEY (member_id) REFERENCES members(member_id),
    CONSTRAINT fk_progress_topic FOREIGN KEY (topic_id) REFERENCES topics(topic_id),
    CONSTRAINT fk_jr_reconciler FOREIGN KEY (jr_reconciler_id) REFERENCES members(member_id),
    CONSTRAINT fk_sr_reconciler FOREIGN KEY (sr_reconciler_id) REFERENCES members(member_id),
    CONSTRAINT check_hours_spent CHECK (hours_spent >= 0),
    CONSTRAINT check_trainee_completion CHECK (jr_reconcile = 'Pending' OR status = 'Completed'),
    CONSTRAINT check_reconcile_order CHECK (sr_reconcile = 'Pending' OR jr_reconcile = 'Approved')
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

                ExecuteDdl(conn, @"
CREATE TABLE IF NOT EXISTS discussions (
    discussion_id INT AUTO_INCREMENT PRIMARY KEY,
    batch_id INT NOT NULL,
    topic_id INT DEFAULT NULL,
    member_id INT NOT NULL,
    parent_id INT DEFAULT NULL,
    message TEXT NOT NULL,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT fk_discussion_batch FOREIGN KEY (batch_id) REFERENCES batches(batch_id),
    CONSTRAINT fk_discussion_topic FOREIGN KEY (topic_id) REFERENCES topics(topic_id),
    CONSTRAINT fk_discussion_member FOREIGN KEY (member_id) REFERENCES members(member_id),
    CONSTRAINT fk_discussion_parent FOREIGN KEY (parent_id) REFERENCES discussions(discussion_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

                // Idempotent column migrations for existing training_tracker_api_demo databases
                EnsureColumn(conn, dbName, "roles", "is_active", "TINYINT(1) NOT NULL DEFAULT 1");
                EnsureColumn(conn, dbName, "progress", "jr_remarks", "VARCHAR(500) DEFAULT NULL AFTER jr_approved_on");
                EnsureColumn(conn, dbName, "progress", "sr_remarks", "VARCHAR(500) DEFAULT NULL AFTER sr_approved_on");
                EnsureColumn(conn, dbName, "progress", "is_active", "TINYINT(1) NOT NULL DEFAULT 1 AFTER sr_remarks");

                ExecuteDdl(conn, "DROP TRIGGER IF EXISTS trg_progress_completed;");
                ExecuteDdl(conn, @"
CREATE TRIGGER trg_progress_completed
BEFORE UPDATE ON progress
FOR EACH ROW
BEGIN
    IF NEW.status = 'Completed' AND OLD.status <> 'Completed' THEN
        SET NEW.completed_on = CURRENT_DATE();
    ELSEIF NEW.status <> 'Completed' THEN
        SET NEW.completed_on = NULL;
        SET NEW.jr_reconcile = 'Pending';
        SET NEW.jr_reconciler_id = NULL;
        SET NEW.jr_approved_on = NULL;
        SET NEW.jr_remarks = NULL;
        SET NEW.sr_reconcile = 'Pending';
        SET NEW.sr_reconciler_id = NULL;
        SET NEW.sr_approved_on = NULL;
        SET NEW.sr_remarks = NULL;
    END IF;

    IF NEW.jr_reconcile = 'Approved' AND OLD.jr_reconcile <> 'Approved' THEN
        SET NEW.jr_approved_on = CURRENT_TIMESTAMP();
    ELSEIF NEW.jr_reconcile <> 'Approved' THEN
        SET NEW.jr_approved_on = NULL;
        SET NEW.sr_reconcile = 'Pending';
        SET NEW.sr_reconciler_id = NULL;
        SET NEW.sr_approved_on = NULL;
        SET NEW.sr_remarks = NULL;
    END IF;

    IF NEW.jr_reconcile = 'Pending' THEN
        SET NEW.jr_remarks = NULL;
    END IF;

    IF NEW.sr_reconcile = 'Approved' AND OLD.sr_reconcile <> 'Approved' THEN
        SET NEW.sr_approved_on = CURRENT_TIMESTAMP();
    ELSEIF NEW.sr_reconcile <> 'Approved' THEN
        SET NEW.sr_approved_on = NULL;
    END IF;

    IF NEW.sr_reconcile = 'Pending' THEN
        SET NEW.sr_remarks = NULL;
    END IF;
END;");

                ExecuteDdl(conn, @"
CREATE OR REPLACE VIEW vw_memberprogressdashboard AS
SELECT
    m.member_id,
    m.member_name,
    COALESCE(b.batch_name, 'Unassigned') AS batch_name,
    mo.module_name,
    t.topic_name,
    p.status,
    p.hours_spent,
    t.target_hours,
    p.jr_reconcile,
    p.jr_remarks,
    p.sr_reconcile,
    p.sr_remarks
FROM progress p
JOIN members m ON p.member_id = m.member_id
LEFT JOIN batches b ON m.batch_id = b.batch_id
JOIN topics t ON p.topic_id = t.topic_id
JOIN modules mo ON t.module_id = mo.module_id
WHERE m.is_active = 1
  AND mo.is_active = 1
  AND t.is_active = 1
  AND p.is_active = 1;");
            }

            SeedOrMigrateData();
        }

        /// <summary>
        /// Checks information_schema.COLUMNS and adds a missing column idempotently.
        /// </summary>
        private static void EnsureColumn(
            MySqlConnection conn,
            string dbName,
            string tableName,
            string columnName,
            string columnDefinition)
        {
            using (var checkCmd = conn.CreateCommand())
            {
                checkCmd.CommandText = @"
SELECT COUNT(*)
FROM information_schema.COLUMNS
WHERE TABLE_SCHEMA = @DbName AND TABLE_NAME = @TableName AND COLUMN_NAME = @ColumnName;";
                checkCmd.Parameters.AddWithValue("@DbName", dbName);
                checkCmd.Parameters.AddWithValue("@TableName", tableName);
                checkCmd.Parameters.AddWithValue("@ColumnName", columnName);

                long count = Convert.ToInt64(checkCmd.ExecuteScalar());
                if (count == 0)
                {
                    ExecuteDdl(conn, $"ALTER TABLE `{tableName}` ADD COLUMN `{columnName}` {columnDefinition};");
                }
            }
        }

        /// <summary>
        /// Executes a DDL statement on an opened MySQL connection.
        /// </summary>
        private static void ExecuteDdl(MySqlConnection conn, string sql)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Migrates legacy Reconciler role to JrReconciler and seeds 4 roles and baseline data idempotently.
        /// </summary>
        private static void SeedOrMigrateData()
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var legacyReconciler = db.Single<Role>(r => r.RoleName == "Reconciler");
                if (legacyReconciler != null && !db.Exists<Role>(r => r.RoleName == "JrReconciler"))
                {
                    legacyReconciler.RoleName = "JrReconciler";
                    legacyReconciler.IsActive = true;
                    db.Update(legacyReconciler);
                }

                foreach (string requiredRole in new[] { "Admin", "JrReconciler", "SrReconciler", "Trainee" })
                {
                    if (!db.Exists<Role>(r => r.RoleName == requiredRole))
                    {
                        db.Insert(new Role { RoleName = requiredRole, IsActive = true });
                    }
                }

                int adminRoleId = db.Single<Role>(r => r.RoleName == "Admin").RoleId;
                int jrRoleId = db.Single<Role>(r => r.RoleName == "JrReconciler").RoleId;
                int srRoleId = db.Single<Role>(r => r.RoleName == "SrReconciler").RoleId;
                int traineeRoleId = db.Single<Role>(r => r.RoleName == "Trainee").RoleId;

                if (db.Count<Batch>() == 0)
                {
                    db.Insert(new Batch
                    {
                        BatchId = 1,
                        BatchName = "2026 .NET Framework Batch-01",
                        StartDate = DateTime.Today.AddDays(-14),
                        EndDate = DateTime.Today.AddDays(46),
                        IsActive = true
                    });
                }

                if (db.Count<Module>() == 0)
                {
                    db.Insert(new Module
                    {
                        ModuleId = 1,
                        ModuleName = "MySQL & Database Design",
                        Description = "Normalization, Constraints, Triggers, Views, and Transactions.",
                        IsActive = true
                    });

                    db.Insert(new Module
                    {
                        ModuleId = 2,
                        ModuleName = "Web API (.NET Framework 4.8)",
                        Description = "OWIN, CORS, JWT Auth, Global Exception Handling, Caching, Versioning, Swagger.",
                        IsActive = true
                    });
                }

                if (db.Count<BatchModule>() == 0)
                {
                    db.Insert(new BatchModule { BatchId = 1, ModuleId = 1 });
                    db.Insert(new BatchModule { BatchId = 1, ModuleId = 2 });
                }

                if (db.Count<Topic>() == 0)
                {
                    db.Insert(new Topic { TopicId = 1, ModuleId = 1, TopicName = "ER Modeling & Foreign Keys", TargetHours = 4.00m, IsActive = true });
                    db.Insert(new Topic { TopicId = 2, ModuleId = 1, TopicName = "Triggers, Views & Transactions", TargetHours = 5.00m, IsActive = true });
                    db.Insert(new Topic { TopicId = 3, ModuleId = 2, TopicName = "CL/BL/DB Pattern & JWT Auth", TargetHours = 6.00m, IsActive = true });
                    db.Insert(new Topic { TopicId = 4, ModuleId = 2, TopicName = "HTTP Caching, Versioning & Swagger", TargetHours = 4.00m, IsActive = true });
                }

                if (!db.Exists<Member>(m => m.Email == "milan@example.com"))
                {
                    db.Insert(new Member
                    {
                        MemberName = "Milan Bhadarka (Admin)",
                        Email = "milan@example.com",
                        Password = PasswordHelper.HashPassword("admin123"),
                        RoleId = adminRoleId,
                        BatchId = null,
                        PhoneNo = "+91-9999999999",
                        IsActive = true
                    });
                }

                if (!db.Exists<Member>(m => m.Email == "reconciler@example.com"))
                {
                    db.Insert(new Member
                    {
                        MemberName = "Rohan Jr Reconciler",
                        Email = "reconciler@example.com",
                        Password = PasswordHelper.HashPassword("pass123"),
                        RoleId = jrRoleId,
                        BatchId = null,
                        PhoneNo = "+91-8888888888",
                        IsActive = true
                    });
                }

                if (!db.Exists<Member>(m => m.Email == "srreconciler@example.com"))
                {
                    db.Insert(new Member
                    {
                        MemberName = "Sanya Sr Reconciler",
                        Email = "srreconciler@example.com",
                        Password = PasswordHelper.HashPassword("pass123"),
                        RoleId = srRoleId,
                        BatchId = null,
                        PhoneNo = "+91-8888888899",
                        IsActive = true
                    });
                }

                if (!db.Exists<Member>(m => m.Email == "trainee@example.com"))
                {
                    db.Insert(new Member
                    {
                        MemberName = "Aarav Trainee",
                        Email = "trainee@example.com",
                        Password = PasswordHelper.HashPassword("pass123"),
                        RoleId = traineeRoleId,
                        BatchId = 1,
                        PhoneNo = "+91-7777777777",
                        IsActive = true
                    });
                }

                var trainee = db.Single<Member>(m => m.Email == "trainee@example.com");
                var jr = db.Single<Member>(m => m.Email == "reconciler@example.com");

                if (db.Count<Progress>() == 0 && trainee != null && jr != null)
                {
                    db.Insert(new Progress
                    {
                        MemberId = trainee.MemberId,
                        TopicId = 1,
                        HoursSpent = 4.00m,
                        Status = "Completed",
                        CompletedOn = DateTime.Today.AddDays(-2),
                        JrReconcile = "Approved",
                        JrReconcilerId = jr.MemberId,
                        JrApprovedOn = DateTime.UtcNow.AddDays(-1),
                        JrRemarks = "Good understanding of ER modeling and foreign keys.",
                        SrReconcile = "Pending",
                        IsActive = true
                    });

                    db.Insert(new Progress
                    {
                        MemberId = trainee.MemberId,
                        TopicId = 2,
                        HoursSpent = 5.00m,
                        Status = "Completed",
                        CompletedOn = DateTime.Today.AddDays(-1),
                        JrReconcile = "Pending",
                        SrReconcile = "Pending",
                        IsActive = true
                    });

                    db.Insert(new Progress
                    {
                        MemberId = trainee.MemberId,
                        TopicId = 3,
                        HoursSpent = 3.00m,
                        Status = "In Progress",
                        JrReconcile = "Pending",
                        SrReconcile = "Pending",
                        IsActive = true
                    });

                    db.Insert(new Progress
                    {
                        MemberId = trainee.MemberId,
                        TopicId = 4,
                        HoursSpent = 0.00m,
                        Status = "Not Started",
                        JrReconcile = "Pending",
                        SrReconcile = "Pending",
                        IsActive = true
                    });
                }

                if (db.Count<Discussion>() == 0 && trainee != null && jr != null)
                {
                    long rootId = db.Insert(new Discussion
                    {
                        BatchId = 1,
                        TopicId = 3,
                        MemberId = trainee.MemberId,
                        ParentId = null,
                        Message = "How does the CL/BL/DB pattern separate responsibilities in Web API?",
                        IsActive = true
                    }, selectIdentity: true);

                    db.Insert(new Discussion
                    {
                        BatchId = 1,
                        TopicId = 3,
                        MemberId = jr.MemberId,
                        ParentId = (int)rootId,
                        Message = "Controllers handle HTTP and RBAC, BL enforces rules and transactions, and DB executes parameterized SQL queries.",
                        IsActive = true
                    });
                }
            }
        }
    }
}
