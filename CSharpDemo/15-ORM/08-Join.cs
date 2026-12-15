// Module Name: JoinDemo
// Purpose: Demonstrates relational joins and automated reference loading in ServiceStack.OrmLite.
// Description: Illustrates fluent Inner Joins with custom DTO projection, Left Outer Joins, and automated relationship loading via [Reference] and db.LoadSelect<T>.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using ServiceStack.OrmLite;

namespace CSharpDemo.ORM;

/// <summary>
/// Data Transfer Object (DTO) for projecting joined employee and department records.
/// </summary>
public class EmployeeDepartmentDto
{
    /// <summary>
    /// Full name of the employee.
    /// <para>For Example: "Milan Bhadarka"</para>
    /// </summary>
    public string EmployeeName { get; set; } = string.Empty;

    /// <summary>
    /// Employee corporate email.
    /// <para>For Example: "milan@example.com"</para>
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Name of the assigned department.
    /// <para>For Example: "Information Technology"</para>
    /// </summary>
    public string DepartmentName { get; set; } = string.Empty;

    /// <summary>
    /// Short code representing the department.
    /// <para>For Example: "IT"</para>
    /// </summary>
    public string DepartmentCode { get; set; } = string.Empty;

    /// <summary>
    /// Current salary amount.
    /// <para>For Example: 60000.00</para>
    /// </summary>
    public decimal Salary { get; set; }
}

/// <summary>
/// Provides demonstrations of multi-table joins and reference loading in ServiceStack.OrmLite.
/// </summary>
public class JoinDemo
{
    /// <summary>
    /// Executes sequential demonstrations showing fluent Inner Joins with DTO projection, Left Joins, and automated LoadSelect reference loading.
    /// </summary>
    /// <remarks>
    /// Called from: OrmDemo.Run()
    /// Process Logic:
    /// 1. Execute fluent Inner Join linking OrmEmployee and OrmDepartment on DepartmentId == Id.
    /// 2. Project joined tabular columns into strongly-typed EmployeeDepartmentDto records.
    /// 3. Demonstrate Left Outer Join syntax via LeftJoin&lt;OrmDepartment&gt;.
    /// 4. Demonstrate automated child/parent object population via db.LoadSelect&lt;OrmEmployee&gt;.
    /// </remarks>
    public static void Run()
    {
        Console.WriteLine("\n 08 - JOIN QUERIES & REFERENCE LOADING ");

        using IDbConnection db = OrmConfig.OpenDb();

        db.CreateTableIfNotExists<OrmDepartment>();
        db.CreateTableIfNotExists<OrmEmployee>();

        // 1. Fluent Inner Join with DTO Projection
        Console.WriteLine("\n[1] Inner Join (OrmEmployee JOIN OrmDepartment into DTO):");
        var joinQuery = db.From<OrmEmployee>()
                          .Join<OrmDepartment>((e, d) => e.DepartmentId == d.Id)
                          .Where(e => e.IsActive)
                          .Select<OrmEmployee, OrmDepartment>((e, d) => new
                          {
                              EmployeeName = e.Name,
                              Email = e.Email,
                              DepartmentName = d.Name,
                              DepartmentCode = d.Code,
                              Salary = e.Salary
                          });

        Console.WriteLine($"\n[GENERATED SQL INNER JOIN]:\n{joinQuery.ToSelectStatement()}\n");

        List<EmployeeDepartmentDto> results = db.Select<EmployeeDepartmentDto>(joinQuery);
        Console.WriteLine($"Found {results.Count} active employees with their departments:");
        foreach (var item in results)
        {
            Console.WriteLine($" -> {item.EmployeeName} ({item.Email}) | Dept: {item.DepartmentName} [{item.DepartmentCode}] | Salary: {item.Salary:C}");
        }

        // 2. Left Outer Join
        Console.WriteLine("\n[2] Left Outer Join (LeftJoin<OrmDepartment>):");
        var leftJoinQuery = db.From<OrmEmployee>()
                              .LeftJoin<OrmDepartment>((e, d) => e.DepartmentId == d.Id)
                              .Select<OrmEmployee, OrmDepartment>((e, d) => new
                              {
                                  EmployeeName = e.Name,
                                  DepartmentName = d.Name
                              });

        Console.WriteLine($"\n[GENERATED SQL LEFT JOIN]:\n{leftJoinQuery.ToSelectStatement()}\n");

        // 3. Automated Reference Loading via [Reference] Attribute
        Console.WriteLine("\n[3] Automated Reference Loading (db.LoadSelect<OrmEmployee>()):");
        Console.WriteLine("Using the [Reference] attribute on OrmEmployee.Department:");

        List<OrmEmployee> loadedEmployees = db.LoadSelect<OrmEmployee>(x => x.IsActive);
        foreach (var emp in loadedEmployees)
        {
            string deptName = emp.Department != null ? emp.Department.Name : "No Dept Assigned";
            Console.WriteLine($" -> {emp.Name} -> emp.Department.Name: '{deptName}'");
        }
    }
}
