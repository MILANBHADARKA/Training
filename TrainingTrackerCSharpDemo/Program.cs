// Module Name: Program.cs
// Purpose: Terminal presentation client demonstrating the full TrainingTracker project workflow.
// Description: Connects strictly through CL*Controllers (never calling DB or BL directly) to walk
//              through authentication, registration, batch/module setup, trainee progress logging,
//              Junior/Senior reconciliation order, 2D GROUP BY dashboard analytics, and discussions.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using TrainingTrackerCSharpDemo.Controllers;
using TrainingTrackerCSharpDemo.DB;
using TrainingTrackerCSharpDemo.Models;
using TrainingTrackerCSharpDemo.Models.DTO;
using TrainingTrackerCSharpDemo.Models.POCO;

namespace TrainingTrackerCSharpDemo
{
    /// <summary>
    /// Terminal entry point acting as the client UI over CL*Controllers.
    /// </summary>
    internal class Program
    {
        private static readonly CLAuthController AuthCtrl = new CLAuthController();
        private static readonly CLBatchController BatchCtrl = new CLBatchController();
        private static readonly CLModuleController ModuleCtrl = new CLModuleController();
        private static readonly CLProgressController ProgressCtrl = new CLProgressController();
        private static readonly CLDiscussionController DiscussionCtrl = new CLDiscussionController();

        private static dtoUserSession? _currentSession;

        /// <summary>
        /// Application entry point initializing the isolated demo schema and running the terminal flow.
        /// </summary>
        /// <remarks>
        /// Called from: CLR on startup.
        /// Process Logic:
        /// 1. Bootstraps isolated MySQL schema 'training_tracker_csharp_demo'.
        /// 2. Presents Login / Registration screen when unauthenticated.
        /// 3. Presents full project workflow menu once logged in.
        /// </remarks>
        /// <param name="args">Optional command-line arguments.</param>
        static void Main(string[] args)
        {
            try
            {
                Console.WriteLine("Initializing isolated MySQL schema 'training_tracker_csharp_demo'...");
                DbSchemaInitializer.Initialize();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[FATAL] Could not initialize MySQL database: {ex.Message}");
                Console.WriteLine("Check App.config connectionString (Uid/Pwd/Server) and ensure MySQL is running.");
                Console.ResetColor();
                return;
            }

            bool running = true;
            while (running)
            {
                if (_currentSession == null)
                {
                    running = ShowAuthMenu();
                }
                else
                {
                    running = ShowWorkflowMenu();
                }
            }

            Console.WriteLine("Goodbye!");
        }

        /// <summary>
        /// Displays the pre-login authentication and registration menu.
        /// </summary>
        /// <remarks>
        /// Called from: Program.Main()
        /// Process Logic:
        /// 1. Shows seeded sample accounts (Admin, Reconciler, Trainee).
        /// 2. Dispatches Login or RegisterMember through CLAuthController.
        /// </remarks>
        /// <returns>False when user chooses Exit; otherwise true.</returns>
        private static bool ShowAuthMenu()
        {
            Console.WriteLine();
            Console.WriteLine("=====================================================================");
            Console.WriteLine("   TRAINING & RECONCILE TRACKER - C# TERMINAL FLOW (CL/BL/DB DEMO)   ");
            Console.WriteLine("=====================================================================");
            Console.WriteLine(" Seeded Accounts (Stored as Salted PBKDF2 Hashes):");
            Console.WriteLine("   Admin      : milan@example.com      / admin123");
            Console.WriteLine("   Reconciler : reconciler@example.com / pass123");
            Console.WriteLine("   Trainee    : trainee@example.com    / pass123");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine(" 1. Login with Email & Password");
            Console.WriteLine(" 2. Register New Trainee (Demo Transaction: Member + Progress Rows)");
            Console.WriteLine(" 0. Exit");
            Console.WriteLine("=====================================================================");
            Console.Write("Select option: ");

            string? choice = Console.ReadLine()?.Trim();
            Console.WriteLine();

            switch (choice)
            {
                case "1":
                    HandleLogin();
                    return true;
                case "2":
                    HandleRegister();
                    return true;
                case "0":
                    return false;
                default:
                    Console.WriteLine("Invalid selection.");
                    return true;
            }
        }

        /// <summary>
        /// Displays the authenticated workflow menu spanning all project modules.
        /// </summary>
        /// <remarks>
        /// Called from: Program.Main()
        /// Process Logic:
        /// 1. Prints active session banner (Name, Role, BatchId).
        /// 2. Executes chosen action via CL*Controllers and renders Response envelope.
        /// </remarks>
        /// <returns>False when user exits application; otherwise true.</returns>
        private static bool ShowWorkflowMenu()
        {
            Console.WriteLine();
            Console.WriteLine("=====================================================================");
            Console.WriteLine($" Logged in: {_currentSession!.MemberName} | Role: {_currentSession.RoleName} | BatchId: {(_currentSession.BatchId?.ToString() ?? "N/A")}");
            Console.WriteLine("=====================================================================");
            Console.WriteLine(" [Progress & Reconcile Flow]");
            Console.WriteLine("  1. View Topic Progress (Scoped to Trainee, Full for Staff)");
            Console.WriteLine("  2. Update Topic Progress (Hours & Status -> Not Started/In Progress/Completed)");
            Console.WriteLine("  3. View Pending Reconciliations (Reconciler / Admin)");
            Console.WriteLine("  4. Reconcile Topic Stage - Junior/Senior (Reconciler / Admin)");
            Console.WriteLine(" [Curriculum & Batch Setup - Admin]");
            Console.WriteLine("  5. View Batches, Modules & Topics");
            Console.WriteLine("  6. Create Batch / Module / Topic");
            Console.WriteLine("  7. Assign Module to Batch (batch_modules + Progress Seeding)");
            Console.WriteLine(" [Analytics & Discussions - All Roles]");
            Console.WriteLine("  8. Completion Dashboard (2D GROUP BY: Member x Module %)");
            Console.WriteLine("  9. Batch Doubt & Discussion Threads (View / Ask / Reply)");
            Console.WriteLine(" [Session]");
            Console.WriteLine(" 10. Logout / Switch User");
            Console.WriteLine("  0. Exit");
            Console.WriteLine("=====================================================================");
            Console.Write("Select action: ");

            string? choice = Console.ReadLine()?.Trim();
            Console.WriteLine();

            switch (choice)
            {
                case "1":
                    ShowProgressList();
                    return true;
                case "2":
                    HandleUpdateProgress();
                    return true;
                case "3":
                    ShowPendingReconciliations();
                    return true;
                case "4":
                    HandleReconcile();
                    return true;
                case "5":
                    ShowCurriculumCatalog();
                    return true;
                case "6":
                    HandleCreateCurriculum();
                    return true;
                case "7":
                    HandleAssignModuleToBatch();
                    return true;
                case "8":
                    ShowDashboard();
                    return true;
                case "9":
                    HandleDiscussions();
                    return true;
                case "10":
                    _currentSession = null;
                    Console.WriteLine("Logged out successfully.");
                    return true;
                case "0":
                    return false;
                default:
                    Console.WriteLine("Invalid option.");
                    return true;
            }
        }

        /// <summary>
        /// Prompts for credentials and authenticates through CLAuthController.
        /// </summary>
        private static void HandleLogin()
        {
            Console.Write("Email: ");
            string email = Console.ReadLine() ?? string.Empty;
            Console.Write("Password: ");
            string password = Console.ReadLine() ?? string.Empty;

            Response resp = AuthCtrl.Login(new dtoLogin { Email = email, Password = password });
            PrintResponseHeader(resp);

            if (!resp.IsError && resp.Data is dtoUserSession session)
            {
                _currentSession = session;
            }
        }

        /// <summary>
        /// Prompts for trainee details and calls CLAuthController.RegisterMember().
        /// </summary>
        private static void HandleRegister()
        {
            Console.Write("Full Name: ");
            string name = Console.ReadLine() ?? string.Empty;
            Console.Write("Email: ");
            string email = Console.ReadLine() ?? string.Empty;
            Console.Write("Password (min 4 chars): ");
            string password = Console.ReadLine() ?? string.Empty;
            Console.Write("Assign BatchId (default 1): ");
            int batchId = int.TryParse(Console.ReadLine(), out int bId) ? bId : 1;
            Console.Write("Phone (optional): ");
            string? phone = Console.ReadLine();

            var dto = new dtoRegisterMember
            {
                MemberName = name,
                Email = email,
                Password = password,
                RoleId = 3,
                BatchId = batchId,
                PhoneNo = phone
            };

            Response resp = AuthCtrl.RegisterMember(dto);
            PrintResponseHeader(resp);

            if (!resp.IsError && resp.Data is Member created)
            {
                Console.WriteLine($"  Created MemberId={created.MemberId}, Email={created.Email}, Password={created.Password}");
            }
        }

        /// <summary>
        /// Displays progress table retrieved from CLProgressController.
        /// </summary>
        private static void ShowProgressList()
        {
            Response resp = ProgressCtrl.GetProgress(_currentSession);
            PrintResponseHeader(resp);

            if (!resp.IsError && resp.Data is List<dtoProgressView> rows)
            {
                PrintProgressTable(rows);
            }
        }

        /// <summary>
        /// Prompts trainee for progress update and invokes CLProgressController.UpdateProgress().
        /// </summary>
        private static void HandleUpdateProgress()
        {
            ShowProgressList();
            Console.Write("\nEnter ProgressId to update: ");
            int progressId = int.TryParse(Console.ReadLine(), out int id) ? id : 0;
            Console.Write("Hours Spent (e.g. 4.5): ");
            decimal hours = decimal.TryParse(Console.ReadLine(), out decimal h) ? h : 0m;
            Console.Write("New Status (Not Started / In Progress / Completed): ");
            string status = Console.ReadLine()?.Trim() ?? string.Empty;

            Response resp = ProgressCtrl.UpdateProgress(_currentSession, new dtoProgressUpdate
            {
                ProgressId = progressId,
                HoursSpent = hours,
                Status = status
            });

            PrintResponseHeader(resp);
            if (!resp.IsError && resp.Data is Progress p)
            {
                Console.WriteLine($"  Progress #{p.ProgressId}: Status={p.Status}, Hours={p.HoursSpent}, CompletedOn={p.CompletedOn?.ToString("yyyy-MM-dd") ?? "null"}, Jr={p.JrReconcile}, Sr={p.SrReconcile}");
            }
        }

        /// <summary>
        /// Displays completed items awaiting Junior or Senior reconciliation.
        /// </summary>
        /// <returns>True when authorized and loaded cleanly; otherwise false.</returns>
        private static bool ShowPendingReconciliations()
        {
            Response resp = ProgressCtrl.GetPendingReconciliations(_currentSession);
            PrintResponseHeader(resp);

            if (!resp.IsError && resp.Data is List<dtoProgressView> rows)
            {
                PrintProgressTable(rows);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Prompts Reconciler/Admin for review stage and decision and calls CLProgressController.Reconcile().
        /// </summary>
        private static void HandleReconcile()
        {
            if (!ShowPendingReconciliations())
            {
                return;
            }
            Console.Write("\nEnter ProgressId to reconcile: ");
            int progressId = int.TryParse(Console.ReadLine(), out int id) ? id : 0;
            Console.Write("Tier (Junior / Senior): ");
            string tier = Console.ReadLine()?.Trim() ?? string.Empty;
            Console.Write("Decision (Approved / Rejected): ");
            string decision = Console.ReadLine()?.Trim() ?? string.Empty;

            Response resp = ProgressCtrl.Reconcile(_currentSession, new dtoReconcileProgress
            {
                ProgressId = progressId,
                Tier = tier,
                Decision = decision
            });

            PrintResponseHeader(resp);
            if (!resp.IsError && resp.Data is Progress p)
            {
                Console.WriteLine($"  Updated Progress #{p.ProgressId}: Jr={p.JrReconcile} (On: {p.JrApprovedOn}), Sr={p.SrReconcile} (On: {p.SrApprovedOn})");
            }
        }

        /// <summary>
        /// Lists active batches, modules, and topics through CLBatchController and CLModuleController.
        /// </summary>
        private static void ShowCurriculumCatalog()
        {
            Response batchResp = BatchCtrl.GetAll(_currentSession);
            PrintResponseHeader(batchResp);
            if (!batchResp.IsError && batchResp.Data is List<Batch> batches)
            {
                foreach (var b in batches)
                {
                    Console.WriteLine($"  Batch #{b.BatchId}: {b.BatchName} ({b.StartDate:yyyy-MM-dd} to {b.EndDate?.ToString("yyyy-MM-dd") ?? "Open"})");
                }
            }

            Response modResp = ModuleCtrl.GetAllModules(_currentSession);
            PrintResponseHeader(modResp);
            if (!modResp.IsError && modResp.Data is List<Module> modules)
            {
                foreach (var m in modules)
                {
                    Console.WriteLine($"  Module #{m.ModuleId}: {m.ModuleName} - {m.Description}");
                }
            }

            Response topResp = ModuleCtrl.GetTopics(_currentSession);
            PrintResponseHeader(topResp);
            if (!topResp.IsError && topResp.Data is List<Topic> topics)
            {
                foreach (var t in topics)
                {
                    Console.WriteLine($"  Topic #{t.TopicId} (Module #{t.ModuleId}): {t.TopicName} [Target: {t.TargetHours}h]");
                }
            }
        }

        /// <summary>
        /// Handles Admin creation of a new Batch, Module, or Topic.
        /// </summary>
        private static void HandleCreateCurriculum()
        {
            Console.WriteLine("Create: 1) Batch  2) Module  3) Topic");
            Console.Write("Choice: ");
            string? sub = Console.ReadLine()?.Trim();

            if (sub == "1")
            {
                Console.Write("Batch Name: ");
                string name = Console.ReadLine() ?? string.Empty;
                Response r = BatchCtrl.CreateBatch(_currentSession, new dtoBatch
                {
                    BatchName = name,
                    StartDate = DateTime.Today,
                    EndDate = DateTime.Today.AddDays(60)
                });
                PrintResponseHeader(r);
            }
            else if (sub == "2")
            {
                Console.Write("Module Name: ");
                string name = Console.ReadLine() ?? string.Empty;
                Console.Write("Description: ");
                string? desc = Console.ReadLine();
                Response r = ModuleCtrl.CreateModule(_currentSession, new dtoModule
                {
                    ModuleName = name,
                    Description = desc
                });
                PrintResponseHeader(r);
            }
            else if (sub == "3")
            {
                Console.Write("Parent ModuleId: ");
                int modId = int.TryParse(Console.ReadLine(), out int m) ? m : 0;
                Console.Write("Topic Name: ");
                string name = Console.ReadLine() ?? string.Empty;
                Console.Write("Target Hours: ");
                decimal hrs = decimal.TryParse(Console.ReadLine(), out decimal th) ? th : 2m;
                Response r = ModuleCtrl.CreateTopic(_currentSession, new dtoTopic
                {
                    ModuleId = modId,
                    TopicName = name,
                    TargetHours = hrs
                });
                PrintResponseHeader(r);
            }
            else
            {
                Console.WriteLine("Cancelled.");
            }
        }

        /// <summary>
        /// Assigns a module to a batch via CLBatchController.AssignModule().
        /// </summary>
        private static void HandleAssignModuleToBatch()
        {
            Console.Write("BatchId: ");
            int batchId = int.TryParse(Console.ReadLine(), out int b) ? b : 0;
            Console.Write("ModuleId: ");
            int moduleId = int.TryParse(Console.ReadLine(), out int m) ? m : 0;

            Response resp = BatchCtrl.AssignModule(_currentSession, new dtoAssignBatchModule
            {
                BatchId = batchId,
                ModuleId = moduleId
            });
            PrintResponseHeader(resp);
        }

        /// <summary>
        /// Displays the 2D GROUP BY Member x Module completion report.
        /// </summary>
        private static void ShowDashboard()
        {
            Response resp = ProgressCtrl.GetDashboard(_currentSession);
            PrintResponseHeader(resp);

            if (!resp.IsError && resp.Data is List<dtoDashboardSummary> rows)
            {
                Console.WriteLine("  -----------------------------------------------------------------------------------------");
                Console.WriteLine($"  {"Trainee",-20} | {"Module",-26} | {"Done",-7} | {"SrApp",-5} | {"Hours",-12} | {"%"}");
                Console.WriteLine("  -----------------------------------------------------------------------------------------");
                foreach (var r in rows)
                {
                    Console.WriteLine($"  {r.GroupLabel,-20} | {r.SecondaryLabel,-26} | {r.CompletedTopics}/{r.TotalTopics,-5} | {r.SrApprovedTopics,-5} | {r.TotalHoursSpent}/{r.TotalTargetHours,-7} | {r.CompletionPercent}%");
                }
                Console.WriteLine("  -----------------------------------------------------------------------------------------");
            }
        }

        /// <summary>
        /// Handles viewing, asking doubts, and replying inside batch discussion threads.
        /// </summary>
        private static void HandleDiscussions()
        {
            Response listResp = DiscussionCtrl.GetThreads(_currentSession, _currentSession?.BatchId);
            PrintResponseHeader(listResp);

            if (!listResp.IsError && listResp.Data is List<dtoDiscussionView> threads)
            {
                foreach (var d in threads)
                {
                    string indent = d.ParentId.HasValue ? $"    -> Reply to #{d.ParentId}" : $"Thread #{d.DiscussionId}";
                    string topicTag = string.IsNullOrWhiteSpace(d.TopicName) ? "General" : d.TopicName;
                    Console.WriteLine($"  {indent} [{d.AuthorName} ({d.AuthorRole}) | Topic: {topicTag}]: {d.Message}");
                }
            }

            Console.WriteLine("\nOptions: 1) Ask New Doubt  2) Reply to Thread  0) Back");
            Console.Write("Choice: ");
            string? act = Console.ReadLine()?.Trim();
            if (act != "1" && act != "2")
            {
                return;
            }

            int batchId = _currentSession?.BatchId ?? 1;
            if (!_currentSession!.BatchId.HasValue)
            {
                Console.Write("BatchId (default 1): ");
                batchId = int.TryParse(Console.ReadLine(), out int b) ? b : 1;
            }

            int? parentId = null;
            int? topicId = null;
            if (act == "2")
            {
                Console.Write("Parent DiscussionId to reply to: ");
                parentId = int.TryParse(Console.ReadLine(), out int p) ? p : null;
            }
            else
            {
                Console.Write("TopicId (leave blank for general): ");
                if (int.TryParse(Console.ReadLine(), out int t))
                {
                    topicId = t;
                }
            }

            Console.Write("Message: ");
            string message = Console.ReadLine() ?? string.Empty;

            Response postResp = DiscussionCtrl.PostMessage(_currentSession, new dtoDiscussion
            {
                BatchId = batchId,
                TopicId = topicId,
                ParentId = parentId,
                Message = message
            });
            PrintResponseHeader(postResp);
        }

        /// <summary>
        /// Renders a Response { IsError, Message, Data } status header cleanly in the terminal.
        /// </summary>
        /// <param name="resp">Controller response object.</param>
        private static void PrintResponseHeader(Response resp)
        {
            Console.ForegroundColor = resp.IsError ? ConsoleColor.Red : ConsoleColor.Green;
            Console.WriteLine($"[Response | IsError={resp.IsError}] {resp.Message}");
            Console.ResetColor();
        }

        /// <summary>
        /// Prints a formatted table of progress rows.
        /// </summary>
        /// <param name="rows">Joined progress rows.</param>
        private static void PrintProgressTable(List<dtoProgressView> rows)
        {
            Console.WriteLine("  -------------------------------------------------------------------------------------------------------------");
            Console.WriteLine($"  {"ID",-4} | {"Trainee",-16} | {"Module",-24} | {"Topic",-28} | {"Hrs",-6} | {"Status",-12} | {"Jr",-8} | {"Sr"}");
            Console.WriteLine("  -------------------------------------------------------------------------------------------------------------");
            foreach (var r in rows)
            {
                Console.WriteLine($"  {r.ProgressId,-4} | {Truncate(r.MemberName, 16),-16} | {Truncate(r.ModuleName, 24),-24} | {Truncate(r.TopicName, 28),-28} | {r.HoursSpent,-6} | {r.Status,-12} | {r.JrReconcile,-8} | {r.SrReconcile}");
            }
            Console.WriteLine("  -------------------------------------------------------------------------------------------------------------");
        }

        /// <summary>
        /// Safely truncates strings to fit tabular console columns.
        /// </summary>
        private static string Truncate(string value, int maxLen)
        {
            return value.Length <= maxLen ? value : value.Substring(0, maxLen - 2) + "..";
        }
    }
}
