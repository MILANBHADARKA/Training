// Module Name: SelectDemo
// Purpose: Demonstrates querying and SqlExpression builders in ServiceStack.OrmLite.
// Description: Illustrates db.Select, lambda filtering, Single vs SingleById, fluent SqlExpression builders (Where, And, OrderBy), and inspecting generated SQL strings via ToSelectStatement.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using ServiceStack.OrmLite;

namespace CSharpDemo.ORM;

/// <summary>
/// Provides demonstrations of querying, filtering, ordering, pagination, and expression building in ServiceStack.OrmLite.
/// </summary>
public class SelectDemo
{
    /// <summary>
    /// Executes sequential demonstrations showing full queries, lambda filters, primary key lookups, and fluent SqlExpression pagination.
    /// </summary>
    /// <remarks>
    /// Called from: OrmDemo.Run()
    /// </remarks>
    public static void Run()
    {
        Console.WriteLine("\n 05 - SELECT QUERIES & SQL EXPRESSIONS ");

        using IDbConnection db = OrmConfig.OpenDb();

        db.CreateTableIfNotExists<OrmDepartment>();
        db.CreateTableIfNotExists<OrmEmployee>();

        // 1. Select All Records
        Console.WriteLine("\n[1] Select All (db.Select<T>()):");
        List<OrmEmployee> allEmployees = db.Select<OrmEmployee>();
        Console.WriteLine($" -> Retrieved {allEmployees.Count} total employees.");

        // 2. Filter with Lambda Predicate
        Console.WriteLine("\n[2] Filter with Lambda Predicate (Score >= 85):");
        var highScorers = db.Select<OrmEmployee>(x => x.Score >= 85);
        foreach (var e in highScorers)
        {
            Console.WriteLine($"    * [{e.Id}] {e.Name} - Score: {e.Score}");
        }

        // 3. Single vs SingleById
        Console.WriteLine("\n[3] Single Record Retrieval (db.Single & db.SingleById):");
        var firstEmp = allEmployees.Count > 0 ? allEmployees[0] : null;
        if (firstEmp != null)
        {
            var byId = db.SingleById<OrmEmployee>(firstEmp.Id);
            Console.WriteLine($" -> SingleById({firstEmp.Id}): {byId.Name}");

            var byEmail = db.Single<OrmEmployee>(x => x.Email == firstEmp.Email);
            Console.WriteLine($" -> Single(x => x.Email == '{firstEmp.Email}'): Found '{byEmail?.Name}'");
        }

        // 4. SqlExpression Builder (Fluent SQL queries)
        Console.WriteLine("\n[4] Fluent SqlExpression with Ordering & Pagination (db.From<T>()):");
        var q = db.From<OrmEmployee>()
                  .Where(x => x.IsActive)
                  .And(x => x.Salary >= 40000)
                  .OrderByDescending(x => x.Salary)
                  .Limit(skip: 0, rows: 3);

        // Inspect the generated SQL statement string
        Console.WriteLine($"\n[GENERATED MYSQL STATEMENT]:\n{q.ToSelectStatement()}\n");

        var topPaidActive = db.Select(q);
        Console.WriteLine("Top 3 Paid Active Employees:");
        foreach (var e in topPaidActive)
        {
            Console.WriteLine($"    * {e.Name} - Salary: {e.Salary:C} (Score: {e.Score})");
        }

        // 5. Advanced SQL helpers: Sql.In and string search
        Console.WriteLine("\n[5] Advanced SQL Helpers (Sql.In and StartsWith):");
        var q2 = db.From<OrmEmployee>()
                   .Where(x => Sql.In(x.Score, 90, 95, 98, 100) || x.Name.StartsWith("M"));

        var matched = db.Select(q2);
        Console.WriteLine($" -> Found {matched.Count} employees matching criteria:");
        foreach (var m in matched)
        {
            Console.WriteLine($"    * {m.Name} (Score: {m.Score})");
        }
    }
}
