// Module Name: SaveDemo
// Purpose: Demonstrates the Upsert pattern using ServiceStack.OrmLite's db.Save and db.SaveAll.
// Description: Illustrates how db.Save conditionally inserts if the primary key is 0/default and updates if the record exists, contrasting with db.Insert and db.Update.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using ServiceStack.OrmLite;

namespace CSharpDemo.ORM;

/// <summary>
/// Provides demonstrations of smart upsert (Insert-or-Update) operations in ServiceStack.OrmLite.
/// </summary>
public class SaveDemo
{
    /// <summary>
    /// Executes sequential demonstrations showing automatic insert on Id=0, automatic update on existing Id, and SaveAll batch upserts.
    /// </summary>
    /// <remarks>
    /// Called from: OrmDemo.Run()
    /// </remarks>
    public static void Run()
    {
        Console.WriteLine("\n 03 - SAVE (UPSERT) OPERATIONS IN ORMLITE ");

        using IDbConnection db = OrmConfig.OpenDb();

        db.CreateTableIfNotExists<OrmDepartment>();
        db.CreateTableIfNotExists<OrmEmployee>();

        var dept = db.Single<OrmDepartment>(x => x.Code == "IT");
        int deptId = dept?.Id ?? (int)db.Insert(new OrmDepartment { Name = "IT", Code = "IT" }, selectIdentity: true);

        // 1. db.Save with Id = 0 triggers an INSERT
        Console.WriteLine("\n[1] db.Save() on a new entity (Id = 0) -> Performs an INSERT:");
        var newEmp = new OrmEmployee
        {
            Id = 0,
            Name = "Vikas Rao",
            Email = "vikas@example.com",
            DepartmentId = deptId,
            Score = 78,
            Salary = 42000.0m
        };

        bool savedNew = db.Save(newEmp);
        Console.WriteLine($" -> db.Save(newEmp) result: {savedNew}. Generated ID: {newEmp.Id}");

        // 2. db.Save with populated Id triggers an UPDATE
        Console.WriteLine("\n[2] db.Save() on the SAME entity with an existing Id -> Performs an UPDATE:");
        newEmp.Score = 93;
        newEmp.Salary = 50000.0m;

        bool updatedExisting = db.Save(newEmp);
        Console.WriteLine($" -> db.Save(newEmp) result: {updatedExisting}. Updated Score: {newEmp.Score}");

        // Verify from database
        var reloaded = db.SingleById<OrmEmployee>(newEmp.Id);
        Console.WriteLine($" -> Verified from DB: Name='{reloaded.Name}', Score={reloaded.Score}, Salary={reloaded.Salary}");

        // 3. db.SaveAll() handles batch collections with mixed inserts and updates
        Console.WriteLine("\n[3] db.SaveAll() -> Upserts an entire list (mixed inserts and updates):");
        var listToSave = new List<OrmEmployee>
        {
            newEmp,
            new() { Name = "Mehta", Email = "mehta@example.com", DepartmentId = deptId, Score = 87, Salary = 48000 }
        };

        db.SaveAll(listToSave);
        Console.WriteLine(" -> db.SaveAll() completed successfully.");

        Console.WriteLine("\nSummary of Save vs Insert vs Update:");
        Console.WriteLine(" * db.Insert: Throws exception if primary key already exists.");
        Console.WriteLine(" * db.Update: Affects 0 rows if primary key record is not found in database.");
        Console.WriteLine(" * db.Save  : Smart Upsert. Checks Id; inserts if 0/missing, updates if present.");
    }
}
