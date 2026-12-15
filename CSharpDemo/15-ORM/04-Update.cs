// Module Name: UpdateDemo
// Purpose: Demonstrates entity and partial update strategies in ServiceStack.OrmLite.
// Description: Illustrates full entity updates with db.Update, targeted column updates with db.UpdateOnly, high-performance direct SQL updates without fetching records first, and anonymous updates with predicates.
// Author: Milan Bhadarka

using System;
using System.Data;
using ServiceStack.OrmLite;

namespace CSharpDemo.ORM;

/// <summary>
/// Provides demonstrations of full, selective, and expression-based update operations in ServiceStack.OrmLite.
/// </summary>
public class UpdateDemo
{
    /// <summary>
    /// Executes sequential demonstrations showing full entity updates, partial column updates, and direct SQL updates without loading entities.
    /// </summary>
    /// <remarks>
    /// Called from: OrmDemo.Run()  
    /// </remarks>
    public static void Run()
    {
        Console.WriteLine("\n 04 - UPDATE OPERATIONS IN ORMLITE ");

        using IDbConnection db = OrmConfig.OpenDb();

        db.CreateTableIfNotExists<OrmDepartment>();
        db.CreateTableIfNotExists<OrmEmployee>();

        // Ensure target record exists
        var emp = db.Single<OrmEmployee>(x => x.Email == "milan@example.com");
        if (emp == null)
        {
            var dept = db.Single<OrmDepartment>(x => x.Code == "IT") ?? new OrmDepartment { Name = "IT", Code = "IT" };
            int dId = dept.Id != 0 ? dept.Id : (int)db.Insert(dept, selectIdentity: true);
            emp = new OrmEmployee { Name = "Milan Bhadarka", Email = "milan@example.com", DepartmentId = dId, Score = 90, Salary = 55000 };
            db.Insert(emp);
        }

        // 1. Full Entity Update
        Console.WriteLine("\n[1] Full Entity Update with db.Update(entity):");
        emp.Salary = 65000.0m;
        emp.Score = 98;
        int rows1 = db.Update(emp);
        Console.WriteLine($" -> Updated all columns for {emp.Name}. Rows affected: {rows1}");

        // 2. UpdateOnly: Update targeted columns using expression
        Console.WriteLine("\n[2] UpdateOnly (Targeted fields using lambda expression):");
        emp.Score = 100;
        int rows2 = db.UpdateOnly(() => new OrmEmployee { Score = 100 }, where: x => x.Id == emp.Id);
        Console.WriteLine($" -> Sent ONLY Score column update to MySQL. Rows affected: {rows2}");

        // 3. Direct Update WITHOUT loading from DB first (High Performance)
        Console.WriteLine("\n[3] Direct Update without fetching first (db.UpdateOnly with expression):");
        int rows3 = db.UpdateOnly(() => new OrmEmployee { Salary = 72000.0m },
                                 where: x => x.Email == "milan@example.com");
        Console.WriteLine($" -> Direct salary increase applied in MySQL. Rows affected: {rows3}");

        // 4. Update with Anonymous Object & Predicate
        Console.WriteLine("\n[4] Update using Anonymous Type and Where Predicate:");
        int rows4 = db.Update<OrmEmployee>(new { IsActive = true },
                                           where: x => x.DepartmentId == emp.DepartmentId);
        Console.WriteLine($" -> Activated all employees in department {emp.DepartmentId}. Rows affected: {rows4}");

        // Verify the persisted state from MySQL
        var finalEmp = db.SingleById<OrmEmployee>(emp.Id);
        Console.WriteLine($"\n[VERIFICATION FROM MYSQL]:");
        Console.WriteLine($" -> Name    : {finalEmp.Name}");
        Console.WriteLine($" -> Score   : {finalEmp.Score}");
        Console.WriteLine($" -> Salary  : {finalEmp.Salary:C}");
        Console.WriteLine($" -> IsActive: {finalEmp.IsActive}");
    }
}
