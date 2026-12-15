// Module Name: DatabaseInitializer.cs
// Purpose: Automatic database schema creation and data seeding.
// Description: Automatically executes OrmLite DDL scripts on startup to ensure all tables
//              (roles, batches, members, modules, topics, progress) exist, and seeds baseline
//              records if tables are empty.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using BasicApiDemoFramework.Models;
using ServiceStack.OrmLite;

namespace BasicApiDemoFramework.Data
{
    /// <summary>
    /// Initializes database tables and default sample records.
    /// </summary>
    public static class DatabaseInitializer
    {
        /// <summary>
        /// Executes schema migration and seeding procedures.
        /// </summary>
        /// <remarks>
        /// Called from: Program.Main() or Startup.Configuration()
        /// Process Logic:
        /// 1. Opens connection to training_demo_api_db.
        /// 2. Creates tables if they do not exist.
        /// 3. Populates initial roles and seed users if table is empty.
        /// 4. Populates sample batches, syllabus modules, topics, and progress records.
        /// </remarks>
        public static void Initialize()
        {
            using (var db = DatabaseConfig.OpenDbConnection())
            {
                // Create tables in dependency order
                db.CreateTableIfNotExists<Role>();
                db.CreateTableIfNotExists<Batch>();
                db.CreateTableIfNotExists<Member>();
                db.CreateTableIfNotExists<Module>();
                db.CreateTableIfNotExists<Topic>();
                db.CreateTableIfNotExists<Progress>();

                // Seed Roles
                if (db.Count<Role>() == 0)
                {
                    db.Insert(new Role { RoleId = 1, RoleName = "Admin" });
                    db.Insert(new Role { RoleId = 2, RoleName = "Reconciler" });
                    db.Insert(new Role { RoleId = 3, RoleName = "Trainee" });
                }

                // Seed Default Admin and Users
                if (db.Count<Member>() == 0)
                {
                    db.Insert(new Member
                    {
                        MemberName = "Milan Bhadarka",
                        Email = "milan@example.com",
                        Password = "admin", // Simple plaintext for demo; production would use bcrypt/Argon2
                        RoleId = 1,
                        PhoneNo = "+91-9999999999",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });

                    db.Insert(new Member
                    {
                        MemberName = "Senior Reconciler",
                        Email = "reconciler@example.com",
                        Password = "pass",
                        RoleId = 2,
                        PhoneNo = "+91-8888888888",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });

                    db.Insert(new Member
                    {
                        MemberName = "John Trainee",
                        Email = "trainee@example.com",
                        Password = "pass",
                        RoleId = 3,
                        BatchId = 1,
                        PhoneNo = "+91-7777777777",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                // Seed Default Batch
                if (db.Count<Batch>() == 0)
                {
                    db.Insert(new Batch
                    {
                        BatchId = 1,
                        BatchName = ".NET Framework API Fundamentals",
                        StartDate = DateTime.Today.AddDays(-14),
                        EndDate = DateTime.Today.AddDays(45),
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                // Seed Default Modules
                if (db.Count<Module>() == 0)
                {
                    db.Insert(new Module
                    {
                        ModuleId = 1,
                        ModuleName = "Debugging & Tooling",
                        Description = "Visual Studio debugging tools, breakpoints, call stack, and conditional compilation.",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });

                    db.Insert(new Module
                    {
                        ModuleId = 2,
                        ModuleName = "Web API Core Features",
                        Description = "CORS, JWT Authentication, Exception Handling, HTTP Caching, API Versioning, and Swagger.",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                // Seed Topics
                if (db.Count<Topic>() == 0)
                {
                    db.Insert(new Topic { TopicId = 1, ModuleId = 1, TopicName = "Breakpoints and Call Stack", TargetHours = 4.0m, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
                    db.Insert(new Topic { TopicId = 2, ModuleId = 1, TopicName = "Conditional Breakpoints & Visualizers", TargetHours = 4.0m, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
                    db.Insert(new Topic { TopicId = 3, ModuleId = 2, TopicName = "CORS & JWT Authentication", TargetHours = 8.0m, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
                    db.Insert(new Topic { TopicId = 4, ModuleId = 2, TopicName = "Global Exception Handling in APIs", TargetHours = 4.0m, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
                    db.Insert(new Topic { TopicId = 5, ModuleId = 2, TopicName = "HTTP Caching & ETags", TargetHours = 6.0m, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
                    db.Insert(new Topic { TopicId = 6, ModuleId = 2, TopicName = "API Versioning & Swagger Docs", TargetHours = 6.0m, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
                }

                // Seed Progress
                if (db.Count<Progress>() == 0)
                {
                    db.Insert(new Progress
                    {
                        MemberId = 3,
                        TopicId = 1,
                        HoursSpent = 4.0m,
                        Status = "Completed",
                        CompletedOn = DateTime.Today.AddDays(-5),
                        JrReconcile = "Approved",
                        SrReconcile = "Approved",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });

                    db.Insert(new Progress
                    {
                        MemberId = 3,
                        TopicId = 3,
                        HoursSpent = 6.5m,
                        Status = "In Progress",
                        JrReconcile = "Pending",
                        SrReconcile = "Pending",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
            }
        }
    }
}
