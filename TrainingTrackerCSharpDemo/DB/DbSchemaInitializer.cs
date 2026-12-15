// Module Name: DbSchemaInitializer.cs
// Purpose: Creates the isolated demo MySQL schema and seeds initial PBKDF2-secured records.
// Description: Bootstraps 'training_tracker_csharp_demo' with the audited production TrainingTracker
//              tables, foreign keys, CHECK constraints, trigger, dashboard view, and sample data.
// Author: Milan Bhadarka

using System;
using MySql.Data.MySqlClient;
using ServiceStack.OrmLite;
using TrainingTrackerCSharpDemo.Helpers;
using TrainingTrackerCSharpDemo.Models.POCO;

namespace TrainingTrackerCSharpDemo.DB
{
    /// <summary>
    /// Handles isolated MySQL database creation, DDL enforcement, and seed data initialization.
    /// </summary>
    public static class DbSchemaInitializer
    {
        /// <summary>
        /// Ensures the demo database, constraints, trigger, view, and baseline seed rows exist.
        /// </summary>
        /// <remarks>
        /// Called from: Program.Main() on startup
        /// Process Logic:
        /// 1. Connects at server level and creates target database if missing.
        /// 2. Creates normalized tables matching audited TrainingTracker schema (with batch_modules &amp; constraints).
        /// 3. Installs BEFORE UPDATE trigger trg_progress_completed and vw_memberprogressdashboard view.
        /// 4. Seeds default Roles, PBKDF2-hashed Members, Batch, Modules, Topics, Progress, and Discussions if empty.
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
    role_name VARCHAR(50) NOT NULL UNIQUE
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
    sr_reconciler_id INT DEFAULT NULL,
    sr_approved_on TIMESTAMP NULL DEFAULT NULL,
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
        SET NEW.sr_reconcile = 'Pending';
        SET NEW.sr_reconciler_id = NULL;
        SET NEW.sr_approved_on = NULL;
    END IF;

    IF NEW.jr_reconcile = 'Approved' AND OLD.jr_reconcile <> 'Approved' THEN
        SET NEW.jr_approved_on = CURRENT_TIMESTAMP();
    ELSEIF NEW.jr_reconcile <> 'Approved' THEN
        SET NEW.jr_approved_on = NULL;
        SET NEW.sr_reconcile = 'Pending';
        SET NEW.sr_reconciler_id = NULL;
        SET NEW.sr_approved_on = NULL;
    END IF;

    IF NEW.sr_reconcile = 'Approved' AND OLD.sr_reconcile <> 'Approved' THEN
        SET NEW.sr_approved_on = CURRENT_TIMESTAMP();
    ELSEIF NEW.sr_reconcile <> 'Approved' THEN
        SET NEW.sr_approved_on = NULL;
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
    p.sr_reconcile
FROM progress p
JOIN members m ON p.member_id = m.member_id
LEFT JOIN batches b ON m.batch_id = b.batch_id
JOIN topics t ON p.topic_id = t.topic_id
JOIN modules mo ON t.module_id = mo.module_id
WHERE m.is_active = 1
  AND mo.is_active = 1
  AND t.is_active = 1;");
            }

            SeedInitialData();
        }

        /// <summary>
        /// Executes a single DDL command against the demo database.
        /// </summary>
        /// <remarks>
        /// Called from: DbSchemaInitializer.Initialize()
        /// Process Logic:
        /// 1. Wraps SQL statement in MySqlCommand.
        /// 2. Executes non-query DDL.
        /// </remarks>
        /// <param name="conn">Active MySQL connection.</param>
        /// <param name="sql">SQL statement text.</param>
        private static void ExecuteDdl(MySqlConnection conn, string sql)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Seeds initial baseline roles, PBKDF2-hashed accounts, batch, syllabus, progress, and discussion records.
        /// </summary>
        /// <remarks>
        /// Called from: DbSchemaInitializer.Initialize()
        /// Process Logic:
        /// 1. Inserts Roles (Admin, Reconciler, Trainee) if table is empty.
        /// 2. Inserts Batch 1 and Modules/Topics + BatchModule assignments if empty.
        /// 3. Inserts Admin, Reconciler, and Trainee accounts using salted PBKDF2 hashes.
        /// 4. Inserts initial Progress records and sample Discussion thread.
        /// </remarks>
        private static void SeedInitialData()
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                if (db.Count<Role>() == 0)
                {
                    db.Insert(new Role { RoleId = 1, RoleName = "Admin" });
                    db.Insert(new Role { RoleId = 2, RoleName = "Reconciler" });
                    db.Insert(new Role { RoleId = 3, RoleName = "Trainee" });
                }

                if (db.Count<Batch>() == 0)
                {
                    db.Insert(new Batch
                    {
                        BatchId = 1,
                        BatchName = "2026 .NET FullStack Batch-01",
                        StartDate = DateTime.Today.AddDays(-10),
                        EndDate = DateTime.Today.AddDays(50),
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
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
                        ModuleName = "C# & .NET Architecture",
                        Description = "CL/BL/DB N-Tier Pattern, OrmLite, Security, and Web API.",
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
                    db.Insert(new Topic { TopicId = 3, ModuleId = 2, TopicName = "N-Tier CL/BL/DB & OrmLite", TargetHours = 6.00m, IsActive = true });
                    db.Insert(new Topic { TopicId = 4, ModuleId = 2, TopicName = "PBKDF2 Auth & RBAC Security", TargetHours = 4.00m, IsActive = true });
                }

                if (db.Count<Member>() == 0)
                {
                    db.Insert(new Member
                    {
                        MemberName = "Milan Bhadarka (Admin)",
                        Email = "milan@example.com",
                        Password = PasswordHelper.HashPassword("admin123"),
                        RoleId = 1,
                        BatchId = null,
                        PhoneNo = "+91-9999999999",
                        IsActive = true
                    });

                    db.Insert(new Member
                    {
                        MemberName = "Rohan Reconciler",
                        Email = "reconciler@example.com",
                        Password = PasswordHelper.HashPassword("pass123"),
                        RoleId = 2,
                        BatchId = null,
                        PhoneNo = "+91-8888888888",
                        IsActive = true
                    });

                    db.Insert(new Member
                    {
                        MemberName = "Aarav Trainee",
                        Email = "trainee@example.com",
                        Password = PasswordHelper.HashPassword("pass123"),
                        RoleId = 3,
                        BatchId = 1,
                        PhoneNo = "+91-7777777777",
                        IsActive = true
                    });
                }

                if (db.Count<Progress>() == 0)
                {
                    db.Insert(new Progress
                    {
                        MemberId = 3,
                        TopicId = 1,
                        HoursSpent = 4.00m,
                        Status = "Completed",
                        CompletedOn = DateTime.Today.AddDays(-2),
                        JrReconcile = "Approved",
                        JrReconcilerId = 2,
                        JrApprovedOn = DateTime.UtcNow.AddDays(-1),
                        SrReconcile = "Pending"
                    });

                    db.Insert(new Progress
                    {
                        MemberId = 3,
                        TopicId = 2,
                        HoursSpent = 5.00m,
                        Status = "Completed",
                        CompletedOn = DateTime.Today.AddDays(-1),
                        JrReconcile = "Pending",
                        SrReconcile = "Pending"
                    });

                    db.Insert(new Progress
                    {
                        MemberId = 3,
                        TopicId = 3,
                        HoursSpent = 2.50m,
                        Status = "In Progress",
                        JrReconcile = "Pending",
                        SrReconcile = "Pending"
                    });

                    db.Insert(new Progress
                    {
                        MemberId = 3,
                        TopicId = 4,
                        HoursSpent = 0.00m,
                        Status = "Not Started",
                        JrReconcile = "Pending",
                        SrReconcile = "Pending"
                    });
                }

                if (db.Count<Discussion>() == 0)
                {
                    long rootId = db.Insert(new Discussion
                    {
                        BatchId = 1,
                        TopicId = 3,
                        MemberId = 3,
                        ParentId = null,
                        Message = "Why do we separate CL controllers from BL lifecycle classes instead of putting OrmLite calls directly in controllers?",
                        IsActive = true
                    }, selectIdentity: true);

                    db.Insert(new Discussion
                    {
                        BatchId = 1,
                        TopicId = 3,
                        MemberId = 2,
                        ParentId = (int)rootId,
                        Message = "Good question! CL handles HTTP/Request/Response only; BL runs ValidateBeforePresave, Presave, ValidateBeforeSave, Save, and AfterSave consistently across all modules.",
                        IsActive = true
                    });
                }
            }
        }
    }
}
