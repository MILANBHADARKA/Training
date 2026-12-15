// Module Name: AggregateDemo
// Purpose: Demonstrates database aggregate calculations and scalar expressions in ServiceStack.OrmLite.
// Description: Illustrates row counting (db.Count), maximum (Sql.Max), minimum (Sql.Min), average (Sql.Avg), and summation (Sql.Sum) using db.Scalar.
// Author: Milan Bhadarka

using System;
using System.Data;
using ServiceStack.OrmLite;

namespace CSharpDemo.ORM;

/// <summary>
/// Provides demonstrations of SQL aggregate computations and scalar evaluations in ServiceStack.OrmLite.
/// </summary>
public class AggregateDemo
{
    /// <summary>
    /// Executes sequential demonstrations showing Count, Max, Min, Avg, and Sum calculations against the live database.
    /// </summary>
    /// <remarks>
    /// Called from: OrmDemo.Run()
    /// Process Logic:
    /// 1. Count total employees and active employees using db.Count.
    /// 2. Compute maximum score via Sql.Max and db.Scalar&lt;int&gt;.
    /// 3. Compute minimum score via Sql.Min and db.Scalar&lt;int&gt;.
    /// 4. Compute average score across the company via Sql.Avg and db.Scalar&lt;double&gt;.
    /// 5. Compute total active salary payroll via Sql.Sum and db.Scalar&lt;decimal&gt;.
    /// </remarks>
    public static void Run()
    {
        Console.WriteLine("\n 07 - AGGREGATE FUNCTIONS IN ORMLITE ");

        using IDbConnection db = OrmConfig.OpenDb();

        db.CreateTableIfNotExists<OrmDepartment>();
        db.CreateTableIfNotExists<OrmEmployee>();

        // 1. Row Count
        Console.WriteLine("\n[1] Count Records (db.Count):");
        long totalCount = db.Count<OrmEmployee>();
        long activeCount = db.Count<OrmEmployee>(x => x.IsActive);
        Console.WriteLine($" -> Total Employees : {totalCount}");
        Console.WriteLine($" -> Active Employees: {activeCount}");

        if (totalCount == 0)
        {
            Console.WriteLine("No employees found. Run 02-Insert first to populate data.");
            return;
        }

        // 2. Maximum Value (Sql.Max)
        Console.WriteLine("\n[2] Maximum Value (Sql.Max):");
        var maxScoreQuery = db.From<OrmEmployee>().Select(x => Sql.Max(x.Score));
        int maxScore = db.Scalar<int>(maxScoreQuery);
        Console.WriteLine($" -> Highest Score in Company: {maxScore}");

        // 3. Minimum Value (Sql.Min)
        Console.WriteLine("\n[3] Minimum Value (Sql.Min):");
        var minScoreQuery = db.From<OrmEmployee>().Select(x => Sql.Min(x.Score));
        int minScore = db.Scalar<int>(minScoreQuery);
        Console.WriteLine($" -> Lowest Score in Company : {minScore}");

        // 4. Average Value (Sql.Avg)
        Console.WriteLine("\n[4] Average Value (Sql.Avg):");
        var avgScoreQuery = db.From<OrmEmployee>().Select(x => Sql.Avg(x.Score));
        double avgScore = db.Scalar<double>(avgScoreQuery);
        Console.WriteLine($" -> Average Employee Score  : {avgScore:F2}");

        // 5. Sum Calculation (Sql.Sum)
        Console.WriteLine("\n[5] Sum Calculation (Sql.Sum):");
        var sumSalaryQuery = db.From<OrmEmployee>()
                               .Where(x => x.IsActive)
                               .Select(x => Sql.Sum(x.Salary));
        decimal totalActivePayroll = db.Scalar<decimal>(sumSalaryQuery);
        Console.WriteLine($" -> Total Active Monthly Payroll: {totalActivePayroll:C}");

        Console.WriteLine($"\nGenerated Aggregate SQL Statement:\n{sumSalaryQuery.ToSelectStatement()}");
    }
}
