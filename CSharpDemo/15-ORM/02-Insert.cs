// Module Name: InsertDemo
// Purpose: Demonstrates entity insertion patterns in ServiceStack.OrmLite.
// Description: Illustrates single entity inserts, capturing generated auto-increment primary keys via selectIdentity: true, batch insertion with InsertAll, and POCO default column population.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using ServiceStack.OrmLite;

namespace CSharpDemo.ORM;

/// <summary>
/// Provides demonstrations of single-row and bulk insertion operations in ServiceStack.OrmLite.
/// </summary>
public class InsertDemo
{
    /// <summary>
    /// Executes sequential demonstrations of table recreation, single inserts with identity return, bulk inserts, and default value applications.
    /// </summary>
    /// <remarks>
    /// Called from: OrmDemo.Run()
    /// </remarks>
    public static void Run()
    {
        Console.WriteLine("\n 02 - INSERT OPERATIONS IN ORMLITE ");

        using IDbConnection db = OrmConfig.OpenDb();

        // Ensure clean state before seeding
        db.DropAndCreateTable<OrmDepartment>();
        db.DropAndCreateTable<OrmEmployee>();

        // 1. Single Insert with selectIdentity: true
        Console.WriteLine("\n[1] Single Insert with Generated Auto-Increment ID:");
        var itDept = new OrmDepartment { Name = "Information Technology", Code = "IT" };
        long itDeptId = db.Insert(itDept, selectIdentity: true);
        Console.WriteLine($" -> Inserted Department '{itDept.Name}' with generated ID: {itDeptId}");

        var hrDept = new OrmDepartment { Name = "Human Resources", Code = "HR" };
        long hrDeptId = db.Insert(hrDept, selectIdentity: true);
        Console.WriteLine($" -> Inserted Department '{hrDept.Name}' with generated ID: {hrDeptId}");

        // 2. Single Entity Insert without selectIdentity
        Console.WriteLine("\n[2] Single Entity Insert:");
        var emp1 = new OrmEmployee
        {
            Name = "Milan Bhadarka",
            Email = "milan@example.com",
            DepartmentId = (int)itDeptId,
            Score = 95,
            Salary = 60000.0m,
            IsActive = true
        };
        db.Insert(emp1);
        Console.WriteLine($" -> Inserted Employee: {emp1.Name}");

        // 3. Bulk Insert (InsertAll)
        Console.WriteLine("\n[3] Bulk Insert with db.InsertAll():");
        var team = new List<OrmEmployee>
        {
            new() { Name = "abc", Email = "abc@example.com", DepartmentId = (int)itDeptId, Score = 82, Salary = 45000.0m, IsActive = true },
            new() { Name = "def", Email = "def@example.com", DepartmentId = (int)hrDeptId, Score = 89, Salary = 52000.0m, IsActive = true },
            new() { Name = "ghi", Email = "ghi@example.com", DepartmentId = (int)itDeptId, Score = 74, Salary = 40000.0m, IsActive = false }
        };

        db.InsertAll(team);
        Console.WriteLine($" -> Successfully inserted {team.Count} employees in bulk!");

        // 4. Targeted Insert with Defaults Applied
        Console.WriteLine("\n[4] Targeted Insert with POCO Defaults:");
        var partialEmp = new OrmEmployee
        {
            Name = "Sharma",
            Email = "sharma@example.com",
            DepartmentId = (int)hrDeptId,
            Score = 91
        };
        db.Insert(partialEmp);
        Console.WriteLine(" -> Inserted 'Sharma' (default salary & active status applied).");

        long totalEmployees = db.Count<OrmEmployee>();
        Console.WriteLine($"\nTotal Employees in DB now: {totalEmployees}");
    }
}
