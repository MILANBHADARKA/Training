// Module Name: GroupByHavingDemo
// Purpose: Demonstrates GROUP BY and HAVING query aggregation in ServiceStack.OrmLite.
// Description: Illustrates grouping records by column keys, computing group aggregations (count, average, sum), filtering groups via Having clauses, and projecting results into DTO view models.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using ServiceStack.OrmLite;

namespace CSharpDemo.ORM;

/// <summary>
/// Data Transfer Object representing aggregated department-level summary metrics.
/// </summary>
public class DepartmentSummaryDto
{
    /// <summary>
    /// Identifier for the grouped department.
    /// <para>For Example: 1</para>
    /// </summary>
    public int DepartmentId { get; set; }

    /// <summary>
    /// Name of the department.
    /// <para>For Example: "Information Technology"</para>
    /// </summary>
    public string DepartmentName { get; set; } = string.Empty;

    /// <summary>
    /// Total number of staff members assigned to the department.
    /// <para>For Example: 5</para>
    /// </summary>
    public long HeadCount { get; set; }

    /// <summary>
    /// Mean evaluation score across the department.
    /// <para>For Example: 85.5</para>
    /// </summary>
    public double AverageScore { get; set; }

    /// <summary>
    /// Total active payroll amount spent on the department.
    /// <para>For Example: 250000.00</para>
    /// </summary>
    public decimal TotalSalary { get; set; }
}

/// <summary>
/// Provides demonstrations of SQL GROUP BY, HAVING filters, and summary DTO mapping in ServiceStack.OrmLite.
/// </summary>
public class GroupByHavingDemo
{
    /// <summary>
    /// Executes sequential demonstration grouping employees by department and calculating statistical summaries.
    /// </summary>
    /// <remarks>
    /// Called from: OrmDemo.Run()
    /// Process Logic:
    /// 1. Join OrmEmployee and OrmDepartment.
    /// 2. Apply GroupBy on DepartmentId.
    /// 3. Filter groups using Having(x => Sql.Count(x.Id) > 0).
    /// 4. Project aggregated calculations (Count, Avg, Sum) into DepartmentSummaryDto instances.
    /// 5. Inspect generated SQL statement and display summary metrics.
    /// </remarks>
    public static void Run()
    {
        Console.WriteLine("\n 09 - GROUP BY & HAVING IN ORMLITE ");

        using IDbConnection db = OrmConfig.OpenDb();

        db.CreateTableIfNotExists<OrmDepartment>();
        db.CreateTableIfNotExists<OrmEmployee>();

        // 1. Group By with Aggregations and Having Filter
        Console.WriteLine("\n[1] Group Employees by Department with Average Score and Total Payroll:");

        var groupQuery = db.From<OrmEmployee>()
                           .Join<OrmDepartment>((e, d) => e.DepartmentId == d.Id)
                           .GroupBy(e => new { e.DepartmentId })
                           .Having(e => Sql.Count(e.Id) > 0)
                           .OrderByDescending(e => Sql.Avg(e.Score))
                           .Select<OrmEmployee, OrmDepartment>((e, d) => new
                           {
                               DepartmentId = e.DepartmentId,
                               DepartmentName = d.Name,
                               HeadCount = Sql.Count(e.Id),
                               AverageScore = Sql.Avg(e.Score),
                               TotalSalary = Sql.Sum(e.Salary)
                           });

        Console.WriteLine($"\n[GENERATED MYSQL GROUP BY / HAVING QUERY]:\n{groupQuery.ToSelectStatement()}\n");

        List<DepartmentSummaryDto> summaries = db.Select<DepartmentSummaryDto>(groupQuery);
        Console.WriteLine($"Found {summaries.Count} department summaries:");
        foreach (var s in summaries)
        {
            Console.WriteLine($" -> Dept #{s.DepartmentId} ({s.DepartmentName}):");
            Console.WriteLine($"    * Staff Count  : {s.HeadCount}");
            Console.WriteLine($"    * Avg Score    : {s.AverageScore:F1}/100");
            Console.WriteLine($"    * Total Salary : {s.TotalSalary:C}");
        }
    }
}
