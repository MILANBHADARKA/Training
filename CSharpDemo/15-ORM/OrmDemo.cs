// Module Name: OrmDemo
// Purpose: Interactive console workshop and menu driver for all 12 ServiceStack.OrmLite modules.
// Description: Provides interactive selection routing and batch execution for POCO, Connection, Insert, Save, Update, Select, Delete, Aggregate, Join, GroupBy/Having, Raw SQL, and Table Schema API demos.
// Author: Milan Bhadarka

using System;

namespace CSharpDemo.ORM;

/// <summary>
/// Interactive console driver providing navigation and execution for all ORMLite workshop demonstration modules.
/// </summary>
public class OrmDemo
{
    /// <summary>
    /// Displays the ORMLite interactive menu loop and routes user selections to corresponding module runners.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method17()
    /// Process Logic:
    /// 1. Render interactive 12-topic selection menu.
    /// 2. Read and parse numeric selection.
    /// 3. Invoke chosen demo module or trigger full sequential suite run.
    /// 4. Capture and display detailed exception diagnostics if any database error occurs.
    /// </remarks>
    public void Run()
    {
        while (true)
        {
            Console.Clear();
            Console.WriteLine("=================================================");
            Console.WriteLine("        ORMLITE IN-DEPTH WORKSHOP (MYSQL)       ");
            Console.WriteLine("=================================================");
            Console.WriteLine(" 1.  00-Poco.cs             (Data Annotations & Models)");
            Console.WriteLine(" 2.  01-Connection.cs       (Factory & Connection Lifecycle)");
            Console.WriteLine(" 3.  02-Insert.cs           (Insert, InsertAll, Identity Return)");
            Console.WriteLine(" 4.  03-Save.cs             (Upsert Semantics & SaveAll)");
            Console.WriteLine(" 5.  04-Update.cs           (Update, UpdateOnly, Expression Updates)");
            Console.WriteLine(" 6.  05-Select.cs           (Queries, Lambda Filters, SqlExpression)");
            Console.WriteLine(" 7.  06-Delete.cs           (DeleteById, Conditional & Batch Deletes)");
            Console.WriteLine(" 8.  07-Aggregate.cs        (Count, Sum, Avg, Min, Max)");
            Console.WriteLine(" 9.  08-Join.cs             (Inner/Left Joins & [Reference] Loading)");
            Console.WriteLine(" 10. 09-GroupBy-Having.cs   (Grouping, Having & DTO Projections)");
            Console.WriteLine(" 11. 10-Raw-Sql-CRUD.cs     (Parameterized SqlList & ExecuteSql)");
            Console.WriteLine(" 12. 11-TableSchemaApi.cs   (CreateTable, DropTable & Inspection)");
            Console.WriteLine(" 13. RUN ALL DEMOS IN SEQUENCE");
            Console.WriteLine(" 0.  Return to Main Menu");
            Console.WriteLine("=================================================");
            Console.Write("Select an ORMLite Topic [0-13]: ");

            string? choice = Console.ReadLine();

            if (choice == "0")
            {
                return;
            }

            try
            {
                switch (choice)
                {
                    case "1":
                        PocoDemo.Run();
                        break;
                    case "2":
                        ConnectionDemo.Run();
                        break;
                    case "3":
                        InsertDemo.Run();
                        break;
                    case "4":
                        SaveDemo.Run();
                        break;
                    case "5":
                        UpdateDemo.Run();
                        break;
                    case "6":
                        SelectDemo.Run();
                        break;
                    case "7":
                        DeleteDemo.Run();
                        break;
                    case "8":
                        AggregateDemo.Run();
                        break;
                    case "9":
                        JoinDemo.Run();
                        break;
                    case "10":
                        GroupByHavingDemo.Run();
                        break;
                    case "11":
                        RawSqlCrudDemo.Run();
                        break;
                    case "12":
                        TableSchemaApiDemo.Run();
                        break;
                    case "13":
                        RunAll();
                        break;
                    default:
                        Console.WriteLine("Invalid selection. Press any key to try again.");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[ERROR OCCURRED]: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"[INNER DETAILS] : {ex.InnerException.Message}");
                }
            }

            Console.WriteLine("\nPress any key to continue...");
            Console.ReadKey(true);
        }
    }

    /// <summary>
    /// Executes all 12 ORMLite demonstration modules sequentially in logical order.
    /// </summary>
    /// <remarks>
    /// Called from: OrmDemo.Run() when option 13 is selected.
    /// </remarks>
    private static void RunAll()
    {
        Console.WriteLine("\n>>> RUNNING ALL 12 ORMLITE TOPICS IN SEQUENCE <<<\n");
        PocoDemo.Run();
        ConnectionDemo.Run();
        InsertDemo.Run();
        SaveDemo.Run();
        UpdateDemo.Run();
        SelectDemo.Run();
        DeleteDemo.Run();
        AggregateDemo.Run();
        JoinDemo.Run();
        GroupByHavingDemo.Run();
        RawSqlCrudDemo.Run();
        TableSchemaApiDemo.Run();
        Console.WriteLine("\n>>> ALL 12 ORMLITE TOPICS COMPLETED SUCCESSFULLY! <<<");
    }
}
