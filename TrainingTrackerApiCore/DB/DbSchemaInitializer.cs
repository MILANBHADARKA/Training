// Module Name: DbSchemaInitializer.cs
// Purpose: Initializes and migrates isolated 'training_tracker_core_demo' schema and seed accounts.
// Description: Mirrors the audited TrainingTracker schema with 4 roles (Admin, JrReconciler,
//              SrReconciler, Trainee), soft-delete is_active flags, Jr/Sr remarks, CHECK constraints,
//              trg_progress_completed trigger, vw_memberprogressdashboard view, and idempotent migrations.
// Author: Milan Bhadarka

using Microsoft.Extensions.Options;
using MySql.Data.MySqlClient;
using ServiceStack.OrmLite;
using TrainingTrackerApiCore.Helpers;
using TrainingTrackerApiCore.Models.Options;
using TrainingTrackerApiCore.Models.POCO;

namespace TrainingTrackerApiCore.DB
{
    /// <summary>
    /// Bootstraps and migrates the isolated .NET Core demo MySQL schema and baseline seed records.
    /// </summary>
    public class DbSchemaInitializer
    {
        private readonly DbConnectionHelper _connHelper;
        private readonly DatabaseOptions _dbOptions;
        private readonly PasswordHelper _passwordHelper;
        private readonly ILogger<DbSchemaInitializer> _logger;

        /// <summary>
        /// Initializes DbSchemaInitializer via DI.
        /// </summary>
        /// <param name="connHelper">MySQL and OrmLite connection factory.</param>
        /// <param name="dbOptions">Strongly typed database options containing TargetDatabase.</param>
        /// <param name="passwordHelper">PBKDF2 password hasher for seeded accounts.</param>
        /// <param name="logger">Structured logger for bootstrap diagnostics.</param>
        public DbSchemaInitializer(
            DbConnectionHelper connHelper,
            IOptions<DatabaseOptions> dbOptions,
            PasswordHelper passwordHelper,
            ILogger<DbSchemaInitializer> logger)
        {
            _connHelper = connHelper;
            _dbOptions = dbOptions.Value;
            _passwordHelper = passwordHelper;
            _logger = logger;
        }

        /// <summary>
        /// Ensures database, tables, new columns, constraints, triggers, view, and seed rows exist.
        /// </summary>
        /// <remarks>
        /// Called from: Program.cs startup scope
        /// Process Logic:
        /// 1. Creates isolated target database if missing.
        /// 2. Creates core tables with updated columns (roles.is_active, progress remarks/is_active).
        /// 3. Runs idempotent ALTER TABLE migrations for pre-existing demo databases.
        /// 4. Recreates trg_progress_completed trigger and vw_memberprogressdashboard view.
        /// 5. Ensures 4 system roles and baseline seed accounts/data exist.
        /// </remarks>
        public async Task InitializeAsync()
        {
            string dbName = _dbOptions.TargetDatabase;
            _logger.LogInformation("Bootstrapping isolated MySQL database {DatabaseName}", dbName);

            using (var serverConn = new MySqlConnection(_connHelper.GetServerConnectionString()))
            {
                await serverConn.OpenAsync();
                using var cmd = serverConn.CreateCommand();
                cmd.CommandText = $"CREATE DATABASE IF NOT EXISTS `{dbName}` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;";
                await cmd.ExecuteNonQueryAsync();
            }

            using (var conn = await _connHelper.OpenMySqlConnectionAsync())
            {
                await ExecuteDdlAsync(conn, @"
CREATE TABLE IF NOT EXISTS roles (
    role_id INT AUTO_INCREMENT PRIMARY KEY,
    role_name VARCHAR(50) NOT NULL UNIQUE,
    is_active TINYINT(1) NOT NULL DEFAULT 1
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

                await ExecuteDdlAsync(conn, @"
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

                await ExecuteDdlAsync(conn, @"
CREATE TABLE IF NOT EXISTS modules (
    module_id INT AUTO_INCREMENT PRIMARY KEY,
    module_name VARCHAR(100) NOT NULL UNIQUE,
    description VARCHAR(255) DEFAULT NULL,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

                await ExecuteDdlAsync(conn, @"
CREATE TABLE IF NOT EXISTS batch_modules (
    batch_module_id INT AUTO_INCREMENT PRIMARY KEY,
    batch_id INT NOT NULL,
    module_id INT NOT NULL,
    assigned_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY uq_batch_module (batch_id, module_id),
    CONSTRAINT fk_bm_batch FOREIGN KEY (batch_id) REFERENCES batches(batch_id),
    CONSTRAINT fk_bm_module FOREIGN KEY (module_id) REFERENCES modules(module_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

                await ExecuteDdlAsync(conn, @"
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

                await ExecuteDdlAsync(conn, @"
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

                await ExecuteDdlAsync(conn, @"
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

                await ExecuteDdlAsync(conn, @"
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

                await ExecuteDdlAsync(conn, @"
CREATE TABLE IF NOT EXISTS refresh_tokens (
    refresh_token_id INT AUTO_INCREMENT PRIMARY KEY,
    member_id INT NOT NULL,
    token_hash VARCHAR(128) NOT NULL UNIQUE,
    expires_at DATETIME NOT NULL,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    revoked_at DATETIME DEFAULT NULL,
    replaced_by_token_hash VARCHAR(128) DEFAULT NULL,
    KEY idx_rt_member (member_id),
    CONSTRAINT fk_rt_member FOREIGN KEY (member_id) REFERENCES members(member_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

                // Idempotent column migrations for existing training_tracker_core_demo databases
                await EnsureColumnAsync(conn, dbName, "roles", "is_active", "TINYINT(1) NOT NULL DEFAULT 1");
                await EnsureColumnAsync(conn, dbName, "progress", "jr_remarks", "VARCHAR(500) DEFAULT NULL AFTER jr_approved_on");
                await EnsureColumnAsync(conn, dbName, "progress", "sr_remarks", "VARCHAR(500) DEFAULT NULL AFTER sr_approved_on");
                await EnsureColumnAsync(conn, dbName, "progress", "is_active", "TINYINT(1) NOT NULL DEFAULT 1 AFTER sr_remarks");

                await ExecuteDdlAsync(conn, "DROP TRIGGER IF EXISTS trg_progress_completed;");
                await ExecuteDdlAsync(conn, @"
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

                await ExecuteDdlAsync(conn, @"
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
        /// <remarks>
        /// Called from: DbSchemaInitializer.InitializeAsync()
        /// </remarks>
        /// <param name="conn">Open MySQL connection.</param>
        /// <param name="dbName">Target schema name.</param>
        /// <param name="tableName">Table name.</param>
        /// <param name="columnName">Column name to ensure exists.</param>
        /// <param name="columnDefinition">SQL column definition snippet.</param>
        private static async Task EnsureColumnAsync(
            MySqlConnection conn,
            string dbName,
            string tableName,
            string columnName,
            string columnDefinition)
        {
            using var checkCmd = conn.CreateCommand();
            checkCmd.CommandText = @"
SELECT COUNT(*)
FROM information_schema.COLUMNS
WHERE TABLE_SCHEMA = @DbName AND TABLE_NAME = @TableName AND COLUMN_NAME = @ColumnName;";
            checkCmd.Parameters.AddWithValue("@DbName", dbName);
            checkCmd.Parameters.AddWithValue("@TableName", tableName);
            checkCmd.Parameters.AddWithValue("@ColumnName", columnName);

            long count = Convert.ToInt64(await checkCmd.ExecuteScalarAsync());
            if (count == 0)
            {
                await ExecuteDdlAsync(conn, $"ALTER TABLE `{tableName}` ADD COLUMN `{columnName}` {columnDefinition};");
            }
        }

        /// <summary>
        /// Executes a single DDL SQL statement asynchronously against the demo database.
        /// </summary>
        /// <remarks>
        /// Called from: DbSchemaInitializer.InitializeAsync(), EnsureColumnAsync()
        /// </remarks>
        /// <param name="conn">Open MySQL connection.</param>
        /// <param name="sql">DDL command text.</param>
        private static async Task ExecuteDdlAsync(MySqlConnection conn, string sql)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
        }

        /// <summary>
        /// Migrates legacy Reconciler role to JrReconciler, ensures 4 system roles exist,
        /// and seeds baseline accounts, modules, topics, progress, and discussions idempotently.
        /// </summary>
        /// <remarks>
        /// Called from: DbSchemaInitializer.InitializeAsync()
        /// </remarks>
        private void SeedOrMigrateData()
        {
            using var db = _connHelper.OpenOrmLiteConnection();

            // Migrate legacy single 'Reconciler' role to 'JrReconciler' cleanly
            var legacyReconciler = db.Single<Role>(r => r.RoleName == "Reconciler");
            if (legacyReconciler != null && !db.Exists<Role>(r => r.RoleName == "JrReconciler"))
            {
                legacyReconciler.RoleName = "JrReconciler";
                legacyReconciler.IsActive = true;
                db.Update(legacyReconciler);
                _logger.LogInformation("Migrated legacy 'Reconciler' role to 'JrReconciler'.");
            }

            // Ensure all 4 system roles exist without relying on hardcoded IDs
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
                    BatchName = "2026 .NET Core Batch-01",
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
                    ModuleName = "ASP.NET Core Foundations",
                    Description = "Minimal Hosting, Middleware, DI, Options Pattern, Routing.",
                    IsActive = true
                });

                db.Insert(new Module
                {
                    ModuleId = 2,
                    ModuleName = "Minimal APIs, Rate Limiting & JSON",
                    Description = "MapGet/MapPost, Endpoint Filters, ProblemDetails, System.Text.Json.",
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
                db.Insert(new Topic { TopicId = 1, ModuleId = 1, TopicName = "Middleware & DI Lifetimes", TargetHours = 5.00m, IsActive = true });
                db.Insert(new Topic { TopicId = 2, ModuleId = 1, TopicName = "Options Pattern & Routing", TargetHours = 4.00m, IsActive = true });
                db.Insert(new Topic { TopicId = 3, ModuleId = 2, TopicName = "Minimal APIs & Endpoint Filters", TargetHours = 6.00m, IsActive = true });
                db.Insert(new Topic { TopicId = 4, ModuleId = 2, TopicName = "Rate Limiting & System.Text.Json", TargetHours = 5.00m, IsActive = true });
            }

            // Ensure baseline accounts exist (works for both fresh and migrated DBs!)
            if (!db.Exists<Member>(m => m.Email == "milan@example.com"))
            {
                db.Insert(new Member
                {
                    MemberName = "Milan Bhadarka (Admin)",
                    Email = "milan@example.com",
                    Password = _passwordHelper.HashPassword("admin123"),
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
                    Password = _passwordHelper.HashPassword("pass123"),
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
                    Password = _passwordHelper.HashPassword("pass123"),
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
                    Password = _passwordHelper.HashPassword("pass123"),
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
                    HoursSpent = 5.00m,
                    Status = "Completed",
                    CompletedOn = DateTime.Today.AddDays(-2),
                    JrReconcile = "Approved",
                    JrReconcilerId = jr.MemberId,
                    JrApprovedOn = DateTime.UtcNow.AddDays(-1),
                    JrRemarks = "Good understanding of DI lifetimes and middleware order.",
                    SrReconcile = "Pending",
                    IsActive = true
                });

                db.Insert(new Progress
                {
                    MemberId = trainee.MemberId,
                    TopicId = 2,
                    HoursSpent = 4.00m,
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
                    TopicId = 1,
                    MemberId = trainee.MemberId,
                    ParentId = null,
                    Message = "Why should BL classes be registered as Scoped instead of Singleton in ASP.NET Core DI?",
                    IsActive = true
                }, selectIdentity: true);

                db.Insert(new Discussion
                {
                    BatchId = 1,
                    TopicId = 1,
                    MemberId = jr.MemberId,
                    ParentId = (int)rootId,
                    Message = "Scoped creates one clean instance per HTTP request, avoiding captive dependencies and shared state across concurrent users.",
                    IsActive = true
                });
            }
        }
    }
}
