// Module Name: DebuggingDemo.cs
// Purpose: Interactive lab for practicing Visual Studio debugging and tooling features.
// Description: Provides guided hands-on scenarios covering Call Stack, Conditional Breakpoints,
//              DataTips, Visualizers, and Conditional Compilation (#if DEBUG and [Conditional]).
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace BasicApiDemoFramework.Debugging
{
    /// <summary>
    /// Demonstrates Visual Studio debugging tools, diagnostic windows, and conditional compilation.
    /// </summary>
    public static class DebuggingDemo
    {
        /// <summary>
        /// Displays the interactive debugging lab menu and executes selected scenarios.
        /// </summary>
        /// <remarks>
        /// Called from: Program.Main()
        /// Process Logic:
        /// 1. Presents a console menu of debugging scenarios.
        /// 2. Reads user selection.
        /// 3. Executes corresponding demonstration scenario.
        /// 4. Loops until the user selects return to main menu.
        /// </remarks>
        public static void RunMenu()
        {
            bool exit = false;
            while (!exit)
            {
                if (!Console.IsInputRedirected)
                {
                    Console.Clear();
                }
                Console.WriteLine("=============================================================");
                Console.WriteLine("    VISUAL STUDIO DEBUGGING & TOOLING LAB (.NET Framework)   ");
                Console.WriteLine("=============================================================");
                Console.WriteLine(" 1. Call Stack Window & Step Navigation (F11, F10, Shift+F11)");
                //Console.WriteLine(" 2. Conditional Breakpoints & Hit Count (Loop Inspection)   ");
                //Console.WriteLine(" 3. Data Inspector, DataTips & JSON/XML Visualizers         ");
                //Console.WriteLine(" 4. Conditional Compilation (#if DEBUG & [Conditional])     ");
                Console.WriteLine(" 0. Return to Main Menu                                     ");
                Console.WriteLine("=============================================================");
                Console.Write("Enter your choice: ");

                string? choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        DemonstrateCallStack();
                        break;
                    case "2":
                        DemonstrateConditionalBreakpoints();
                        break;
                    case "3":
                        DemonstrateDataInspector();
                        break;
                    case "4":
                        DemonstrateConditionalCompilation();
                        break;
                    case "0":
                        exit = true;
                        continue;
                    default:
                        Console.WriteLine("Invalid option. Please try again.");
                        break;
                }

                if (!exit)
                {
                    Console.WriteLine("\nPress Enter to continue...");
                    Program.WaitForUser();
                }
            }
        }

        /// <summary>
        /// Demonstrates Call Stack hierarchy by walking through nested method calls.
        /// </summary>
        /// <remarks>
        /// Called from: DebuggingDemo.RunMenu()
        /// Process Logic:
        /// 1. Explains how to set a breakpoint at the innermost method (Level 3).
        /// 2. Calls Level 1 controller simulator.
        /// 3. Invokes Level 2 service simulator.
        /// 4. Reaches Level 3 repository simulator where execution is paused.
        /// </remarks>
        public static void DemonstrateCallStack()
        {
            Console.WriteLine("--- [Scenario 1: Call Stack Exploration] ---");
            Console.WriteLine("Instruction:");
            Console.WriteLine(" 1. Open this file (DebuggingDemo.cs) in Visual Studio.");
            Console.WriteLine(" 2. Place a breakpoint (F9) on line inside Level3_RepositoryQuery().");
            Console.WriteLine(" 3. When hit, open Call Stack Window via Ctrl + Alt + C.");
            Console.WriteLine(" 4. Double-click each stack frame to inspect caller state and scope.\n");

            Console.WriteLine("Initiating call chain: Controller -> Service -> Repository...");
            string result = Level1_ControllerAction("TRAIN_BATCH_01");
            Console.WriteLine($"Call chain completed successfully. Result: {result}");
        }

        /// <summary>
        /// Simulates an API controller action entry point.
        /// </summary>
        /// <remarks>
        /// Called from: DebuggingDemo.DemonstrateCallStack()
        /// Process Logic:
        /// 1. Validates incoming batch code parameter.
        /// 2. Delegates business logic processing to Level 2 service.
        /// </remarks>
        /// <param name="batchCode">Unique identifier of the training batch.</param>
        /// <returns>Processed outcome message.</returns>
        private static string Level1_ControllerAction(string batchCode)
        {
            // int requestId = new Random().Next(1000, 9999);
            int requestId = 99;
            Console.WriteLine($"[Level 1: Controller] Received request #{requestId} for batch: {batchCode}");
            return Level2_ServiceProcess(batchCode, requestId);
        }

        /// <summary>
        /// Simulates a business service layer processing a request.
        /// </summary>
        /// <remarks>
        /// Called from: DebuggingDemo.Level1_ControllerAction()
        /// Process Logic:
        /// 1. Applies simulated validation and transformation.
        /// 2. Calls Level 3 data repository method.
        /// </remarks>
        /// <param name="batchCode">Batch code to query.</param>
        /// <param name="requestId">Generated tracking request identifier.</param>
        /// <returns>Transformed repository response string.</returns>
        private static string Level2_ServiceProcess(string batchCode, int requestId)
        {
            string sanitizedCode = batchCode.Trim().ToUpperInvariant();
            Console.WriteLine($"[Level 2: Service] Processing business rules for request #{requestId}...");
            return Level3_RepositoryQuery(sanitizedCode, requestId);
        }

        /// <summary>
        /// Simulates a repository data access query.
        /// </summary>
        /// <remarks>
        /// Called from: DebuggingDemo.Level2_ServiceProcess()
        /// Process Logic:
        /// 1. Point of interest for breakpoint.
        /// 2. Evaluates Call Stack window (Ctrl+Alt+C) to view the return addresses.
        /// </remarks>
        /// <param name="sanitizedBatchCode">Cleaned batch code.</param>
        /// <param name="requestId">Active request identifier.</param>
        /// <returns>Simulated database record summary.</returns>
        private static string Level3_RepositoryQuery(string sanitizedBatchCode, int requestId)
        {
            // PLACE BREAKPOINT HERE (F9) to inspect the Call Stack window (Ctrl+Alt+C).
            Console.WriteLine($"[Level 3: Repository] Fetching records for batch {sanitizedBatchCode} from database.");
            return $"BatchRecord[Code={sanitizedBatchCode}, RequestId={requestId}, Status=Active]";
        }

        /// <summary>
        /// Demonstrates conditional breakpoints and hit count filtering inside loops.
        /// </summary>
        /// <remarks>
        /// Called from: DebuggingDemo.RunMenu()
        /// Process Logic:1
        /// 1. Iterates over 100 simulated progress tracking records.
        /// 2. Prompts user to configure a conditional breakpoint (e.g. currentId == 42).
        /// 3. Demonstrates how conditional breakpoints prevent repetitive manual stepping.
        /// </remarks>
        public static void DemonstrateConditionalBreakpoints()
        {
            Console.WriteLine("--- [Scenario 2: Conditional Breakpoints & Hit Count] ---");
            Console.WriteLine("Instruction:");
            Console.WriteLine(" 1. Set a breakpoint on the line inside the loop below.");
            Console.WriteLine(" 2. Right-click the red breakpoint dot -> select 'Conditions...'.");
            Console.WriteLine(" 3. Choose 'Conditional Expression' and enter: currentId == 42");
            Console.WriteLine(" 4. Alternatively, choose 'Hit Count' and enter: Multiple of 25.");
            Console.WriteLine(" 5. Notice how the debugger only pauses when the condition is met.\n");

            int totalProcessed = 0;
            for (int currentId = 1; currentId <= 100; currentId++)
            {
                // PLACE BREAKPOINT HERE (F9) -> Right click -> Conditions... -> currentId == 42
                totalProcessed++;
                if (currentId == 42)
                {
                    Console.WriteLine($"[Target Hit] Special condition matched for record ID: {currentId}");
                }
            }

            Console.WriteLine($"Loop completed. Total records processed: {totalProcessed}");
        }

        /// <summary>
        /// Demonstrates DataTips, QuickWatch, and Visualizers using JSON and structured models.
        /// </summary>
        /// <remarks>
        /// Called from: DebuggingDemo.RunMenu()
        /// Process Logic:
        /// 1. Constructs an object graph representing training tracker entities.
        /// 2. Formats a raw JSON payload string.
        /// 3. Guides user on using DataTips, Watch window, and Text/JSON Visualizers.
        /// </remarks>
        public static void DemonstrateDataInspector()
        {
            Console.WriteLine("--- [Scenario 3: Data Inspector & Visualizers] ---");
            Console.WriteLine("Instruction:");
            Console.WriteLine(" 1. Place a breakpoint on the Console.WriteLine below.");
            Console.WriteLine(" 2. Hover over 'sampleBatch' to see the DataTip inspection tooltip.");
            Console.WriteLine(" 3. Click the pin icon to keep the DataTip pinned.");
            Console.WriteLine(" 4. Hover over 'rawJsonPayload', click the magnifying glass icon to open the JSON Visualizer.");
            Console.WriteLine(" 5. Highlight an expression and press Shift + F9 to open QuickWatch.\n");

            var sampleBatch = new
            {
                BatchId = 101,
                BatchName = ".NET Framework API Fundamentals",
                Trainer = "Senior Architect",
                Trainee = "Milan Bhadarka",
                Modules = new List<string> { "Debugging & Tooling", "CORS & Auth", "HTTP Caching", "Swagger" },
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            string rawJsonPayload = "{\n" +
                "  \"batchId\": 101,\n" +
                "  \"batchName\": \".NET Framework API Fundamentals\",\n" +
                "  \"trainee\": \"Milan Bhadarka\",\n" +
                "  \"modules\": [\"Debugging\", \"Security\", \"Caching\", \"Versioning\"]\n" +
                "}";

            // PLACE BREAKPOINT HERE (F9) to inspect sampleBatch and rawJsonPayload
            Console.WriteLine($"Batch created: {sampleBatch.BatchName} for {sampleBatch.Trainee}");
            Console.WriteLine($"Payload length: {rawJsonPayload.Length} characters.");
        }

        /// <summary>
        /// Demonstrates conditional compilation using preprocessor directives and attributes.
        /// </summary>
        /// <remarks>
        /// Called from: DebuggingDemo.RunMenu()
        /// Process Logic:
        /// 1. Uses #if DEBUG to execute debug-only diagnostic code.
        /// 2. Invokes a method decorated with [Conditional("DEBUG")].
        /// 3. Explains how Release configuration removes calls at compile time.
        /// </remarks>
        public static void DemonstrateConditionalCompilation()
        {
            Console.WriteLine("--- [Scenario 4: Conditional Compilation] ---");

#if DEBUG
            Console.WriteLine("[Preprocessor Check] Currently running in DEBUG build configuration.");
            Console.WriteLine("  * Symbol 'DEBUG' is defined.");
            Console.WriteLine("  * Compiler optimizations are disabled.");
            Console.WriteLine("  * Diagnostic code blocks are actively compiled into IL.");
#else
            Console.WriteLine("[Preprocessor Check] Currently running in RELEASE build configuration.");
            Console.WriteLine("  * Symbol 'DEBUG' is not defined.");
            Console.WriteLine("  * Compiler optimizations are enabled.");
            Console.WriteLine("  * Debug-only code blocks are omitted by the compiler.");
#endif

            // Calling method decorated with [Conditional("DEBUG")]
            LogDiagnosticTrace("Milan Bhadarka started API training debugging session.");
        }

        /// <summary>
        /// Logs diagnostic trace information only when the DEBUG symbol is defined.
        /// </summary>
        /// <remarks>
        /// Called from: DebuggingDemo.DemonstrateConditionalCompilation()
        /// Process Logic:
        /// 1. Decorated with [Conditional("DEBUG")].
        /// 2. If compiled in Release mode, all calls to this method are completely omitted from the binary.
        /// </remarks>
        /// <param name="message">Diagnostic log message text.</param>
        [Conditional("DEBUG")]
        public static void LogDiagnosticTrace(string message)
        {
            Console.WriteLine($"[DIAGNOSTIC TRACE - DEBUG ONLY]: {message} (Timestamp: {DateTime.Now:HH:mm:ss.fff})");
        }
    }
}
