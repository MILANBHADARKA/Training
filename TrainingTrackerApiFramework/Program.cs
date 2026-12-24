// Module Name: Program.cs
// Purpose: Console OWIN self-host launcher for TrainingTrackerApiFramework.
// Description: Starts the OWIN WebApp listener using the URL configured in App.config, displays
//              Swagger UI links and seeded PBKDF2 credentials, and supports launching Swagger UI.
// Author: Milan Bhadarka

using System;
using System.Diagnostics;
using Microsoft.Owin.Hosting;
using TrainingTrackerApiFramework.Helpers;

namespace TrainingTrackerApiFramework
{
    /// <summary>
    /// Application host entry point for the .NET Framework 4.8 Web API server.
    /// </summary>
    internal class Program
    {
        /// <summary>
        /// Boots the OWIN Web API self-host server and keeps it running until user exits.
        /// </summary>
        /// <remarks>
        /// Called from: CLR on startup (F5 in Visual Studio 2022 or dotnet run).
        /// Process Logic:
        /// 1. Reads ApiBaseUrl from App.config (default http://localhost:5050).
        /// 2. Starts OWIN server inside a 'using' disposable block via WebApp.Start&lt;Startup&gt;().
        /// 3. Displays Swagger URL, seeded accounts, and implemented N-Tier features.
        /// 4. Allows pressing 'B' to open Swagger UI in browser or Enter/other key to stop.
        /// </remarks>
        /// <param name="args">Optional CLI arguments (--headless skips ReadKey wait prompt details).</param>
        static void Main(string[] args)
        {
            string baseAddress = AppConfigHelper.GetApiBaseUrl().TrimEnd('/');
            string swaggerUrl = $"{baseAddress}/swagger/ui/index";

            Console.WriteLine("=====================================================================");
            Console.WriteLine("   TRAINING & RECONCILE TRACKER WEB API (.NET FRAMEWORK 4.8)         ");
            Console.WriteLine("   Architecture: CL*Controller -> BL* -> Db* | Author: Milan Bhadarka");
            Console.WriteLine("=====================================================================");

            try
            {
                using (WebApp.Start<Startup>(baseAddress))
                {
                    Console.WriteLine($"[LISTENING] Base URL   : {baseAddress}");
                    Console.WriteLine($"[SWAGGER]   Docs UI    : {swaggerUrl}");
                    Console.WriteLine($"[DATABASE]  Isolated   : {AppConfigHelper.GetTargetDatabaseName()} (from App.config)");
                    Console.WriteLine();
                    Console.WriteLine("Pre-seeded Test Accounts (Salted PBKDF2 Hashes):");
                    Console.WriteLine("  1. Admin        : milan@example.com        / admin123");
                    Console.WriteLine("  2. JrReconciler : reconciler@example.com   / pass123");
                    Console.WriteLine("  3. SrReconciler : srreconciler@example.com / pass123");
                    Console.WriteLine("  4. Trainee      : trainee@example.com      / pass123");
                    Console.WriteLine();
                    Console.WriteLine("Key Endpoints Ready to Test:");
                    Console.WriteLine("  * POST /api/auth/login                          (Returns signed JWT Bearer token)");
                    Console.WriteLine("  * GET/PUT /api/auth/me                          (Owner basic profile self-service)");
                    Console.WriteLine("  * CRUD /api/v1/roles & /api/v1/members          (Admin only)");
                    Console.WriteLine("  * CRUD /api/v1/batches & /api/v1/modules        (Plus topics & batch_modules)");
                    Console.WriteLine("  * GET  /api/v2/batches                          (API Versioning v2.0 contract)");
                    Console.WriteLine("  * GET  /api/v1/progress & /dashboard            (Non-paged filtered list + 2D %)");
                    Console.WriteLine("  * PUT  /api/v1/progress/{id}/reconcile/junior   (JrReconciler/Admin + remarks)");
                    Console.WriteLine("  * PUT  /api/v1/progress/{id}/reconcile/senior   (SrReconciler/Admin + remarks)");
                    Console.WriteLine("  * GET/POST /api/v1/discussions      (Threaded batch/topic Q&A)");
                    Console.WriteLine("=====================================================================");

                    if (Console.IsInputRedirected)
                    {
                        Console.WriteLine("Running in redirected input mode. Send newline to stop server...");
                        Console.ReadLine();
                    }
                    else
                    {
                        Console.WriteLine("Press 'B' to open Swagger UI in your default browser.");
                        Console.WriteLine("Press ANY OTHER KEY to shut down the Web API server...");
                        Console.WriteLine("=====================================================================");

                        ConsoleKeyInfo key = Console.ReadKey(intercept: true);
                        if (key.Key == ConsoleKey.B)
                        {
                            try
                            {
                                Process.Start(new ProcessStartInfo
                                {
                                    FileName = swaggerUrl,
                                    UseShellExecute = true
                                });
                                Console.WriteLine("\nOpened Swagger UI in default browser!");
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"\nCould not launch browser automatically: {ex.Message}");
                                Console.WriteLine($"Open manually: {swaggerUrl}");
                            }

                            Console.WriteLine("\nServer is running. Press any key to stop...");
                            Console.ReadKey(intercept: true);
                        }
                    }

                    Console.WriteLine("\nShutting down Web API server...");
                }

                Console.WriteLine("Web API server stopped cleanly.");
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[ERROR] Failed to start Web API Server: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
                }
                Console.ResetColor();
                if (!Console.IsInputRedirected)
                {
                    Console.WriteLine("\nPress any key to exit...");
                    Console.ReadKey();
                }
            }
        }
    }
}
