// Module Name: DbSchemaInitializer.cs
// Purpose: Creates isolated 'training_tracker_api_demo' MySQL schema and seeds baseline data.
// Description: Bootstraps normalized tables, batch_modules, foreign keys, CHECK constraints,
//              trigger trg_progress_completed, view vw_memberprogressdashboard, and PBKDF2 users.
// Author: Milan Bhadarka

using System;
using MySql.Data.MySqlClient;
using ServiceStack.OrmLite;
using TrainingTrackerApiFramework.Helpers;
using TrainingTrackerApiFramework.Models.POCO;

namespace TrainingTrackerApiFramework.DB
{
    /// <summary>
    /// Bootstraps the isolated API database schema and initial sample data on server start.
    /// </summary>
    public static class DbSchemaInitializer
    {
        /// <summary>
        /// Ensures target database, constraints, triggers, views, and baseline rows exist.
        /// </summary>
        /// <remarks>
        /// Called from: Startup.Configuration()
        /// Process Logic:
        /// 1. Creates database if not exists at MySQL server level.
        /// 2. Executes DDL statements for all 8 normalized tables, triggers, and dashboard view.
        /// 3. Seeds Roles, Batches, Modules, BatchModules, Topics, PBKDF2 Members, Progress, and Discussions if empty.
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
        /// Seeds baseline data once when tables are empty.
        /// </summary>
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
                        HoursSpent = 3.00m,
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
                        Message = "How does server-side paging keep DevExtreme DataGrid fast on large datasets?",
                        IsActive = true
                    }, selectIdentity: true);

                    db.Insert(new Discussion
                    {
                        BatchId = 1,
                        TopicId = 3,
                        MemberId = 2,
                        ParentId = (int)rootId,
                        Message = "MySQL executes WHERE filtering, ORDER BY sorting, and LIMIT/OFFSET paging on the server so only the requested page slice travels over HTTP.",
                        IsActive = true
                    });
                }
            }
        }
    }
}
