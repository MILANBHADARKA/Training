// Module Name: Program.cs
// Purpose: Primary console bootstrap for the Basic API (.NET Framework) training application.
// Description: Manages interactive top-level navigation, providing access to the Visual Studio
//              Debugging & Tooling Lab and hosting the OWIN Web API HTTP self-host server.
// Author: Milan Bhadarka

using System;
using System.Diagnostics;
using BasicApiDemoFramework.Debugging;
using Microsoft.Owin.Hosting;

namespace BasicApiDemoFramework
{
    /// <summary>
    /// Serves as the primary application bootstrap class.
    /// </summary>
    internal class Program
    {
        /// <summary>
        /// Application entry point.
        /// </summary>
        /// <remarks>
        /// Called from: CLR on startup.
        /// Process Logic:
        /// 1. Checks if headless server mode flag (--server) was supplied.
        /// 2. Presents root-level training options (Debugging Lab vs Web API Server).
        /// 3. Dispatches user requests to the respective module handler.
        /// 4. Maintains application execution loop until exit is requested.
        /// </remarks>
        /// <param name="args">Command-line arguments.</param>
        static void Main(string[] args)
        {
            if (args.Length > 0 && string.Equals(args[0], "--server", StringComparison.OrdinalIgnoreCase))
            {
                StartWebApiServer();
                return;
            }

            bool keepRunning = true;
            while (keepRunning)
            {
                if (!Console.IsInputRedirected)
                {
                    Console.Clear();
                }

                Console.WriteLine("=============================================================");
                Console.WriteLine("       BASIC API (.NET FRAMEWORK 4.8) - TRAINING DEMO        ");
                Console.WriteLine("       Trainee: Milan Bhadarka                               ");
                Console.WriteLine("=============================================================");
                Console.WriteLine(" 1. Debugging & Tooling Lab (Breakpoints, Stack, Watch, etc.)");
                Console.WriteLine(" 2. Start Web API 2 Self-Host Server (CORS, JWT, Swagger, etc)");
                Console.WriteLine(" 0. Exit Application                                         ");
                Console.WriteLine("=============================================================");
                Console.Write("Enter your selection: ");

                string? input = Console.ReadLine();
                Console.WriteLine();

                switch (input?.Trim())
                {
                    case "1":
                        DebuggingDemo.RunMenu();
                        break;
                    case "2":
                        StartWebApiServer();
                        break;
                    case "0":
                        keepRunning = false;
                        Console.WriteLine("Exiting application. Happy coding!");
                        break;
                    default:
                        Console.WriteLine("Invalid selection. Press Enter to retry...");
                        WaitForUser();
                        break;
                }
            }
        }

        /// <summary>
        /// Starts the OWIN self-host HTTP listener for ASP.NET Web API 2.
        /// </summary>
        /// <remarks>
        /// Called from: Program.Main()
        /// Process Logic:
        /// 1. Defines base URL (http://localhost:5000).
        /// 2. Launches OWIN self-host server using WebApp.Start&lt;Startup&gt;().
        /// 3. Displays active endpoints, Swagger UI link, and default test credentials.
        /// 4. Provides shortcut key 'B' to automatically open Swagger UI in default browser.
        /// 5. Keeps server listening until user presses a key to stop.
        /// </remarks>
        public static void StartWebApiServer()
        {
            string baseAddress = "http://localhost:5000";
            string swaggerUrl = $"{baseAddress}/swagger/ui/index";

            Console.WriteLine("=============================================================");
            Console.WriteLine("       STARTING WEB API 2 OWIN SELF-HOST SERVER...           ");
            Console.WriteLine("=============================================================");

            try
            {
                using (WebApp.Start<Startup>(baseAddress))
                {
                    Console.WriteLine($"[STATUS] Web API Server is listening on: {baseAddress}");
                    Console.WriteLine($"[SWAGGER] Interactive Docs: {swaggerUrl}");
                    Console.WriteLine();
                    Console.WriteLine("Pre-seeded Test User Accounts (training_demo_api_db):");
                    Console.WriteLine(" 1. Admin:      milan@example.com      / admin  (Full CRUD & Admin Rights)");
                    Console.WriteLine(" 2. Reconciler: reconciler@example.com / pass   (Reconciliation Reviews)");
                    Console.WriteLine(" 3. Trainee:    trainee@example.com    / pass   (Progress Log Edits)");
                    Console.WriteLine();
                    Console.WriteLine("Key Features Configured:");
                    Console.WriteLine(" * Cross-Origin Resource Sharing (CORS): Enabled (All Origins)");
                    Console.WriteLine(" * Authentication & Authorization: JWT Bearer Tokens (HMAC-SHA256)");
                    Console.WriteLine(" * Exception Handling: GlobalExceptionFilter with standard ApiResponse");
                    Console.WriteLine(" * HTTP Caching: Cache-Control, max-age, and MD5 ETags (304 Not Modified)");
                    Console.WriteLine(" * API Versioning: Microsoft.AspNet.WebApi.Versioning (v1 & v2)");
                    Console.WriteLine(" * OpenAPI / Swagger: Swashbuckle with Bearer Token Authorization");
                    Console.WriteLine("=============================================================");
                    Console.WriteLine("Press 'B' to open Swagger UI in your default browser.");
                    Console.WriteLine("Press ENTER or any key to stop the server and return to menu...");
                    Console.WriteLine("=============================================================");

                    if (Console.IsInputRedirected)
                    {
                        Console.ReadLine();
                    }
                    else
                    {
                        var key = Console.ReadKey(intercept: true);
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
                                Console.WriteLine($"\nCould not automatically open browser: {ex.Message}");
                                Console.WriteLine($"Please open manually in your browser: {swaggerUrl}");
                            }

                            Console.WriteLine("\nServer is still running. Press any key to stop server...");
                            Console.ReadKey(intercept: true);
                        }
                    }

                    Console.WriteLine("\nStopping Web API Server...");
                }

                Console.WriteLine("Web API Server stopped successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[ERROR] Failed to start Web API Server: {ex}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner Exception: {ex.InnerException}");
                }
                Console.WriteLine("\nIf you encounter an access denied error, either run Visual Studio / Terminal as Administrator or reserve the URL with netsh.");
            }

            Console.WriteLine("\nPress Enter to return to main menu...");
            WaitForUser();
        }

        /// <summary>
        /// Waits for user acknowledgement safely across interactive and redirected consoles.
        /// </summary>
        /// <remarks>
        /// Called from: Program.Main(), StartWebApiServer()
        /// Process Logic:
        /// 1. If input is redirected, performs Console.ReadLine().
        /// 2. If interactive terminal, performs Console.ReadKey().
        /// </remarks>
        public static void WaitForUser()
        {
            if (Console.IsInputRedirected)
            {
                Console.ReadLine();
            }
            else
            {
                Console.ReadKey();
            }
        }
    }
}
