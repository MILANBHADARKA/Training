// Module Name: DeleteDemo
// Purpose: Demonstrates entity, conditional, and expression deletion in ServiceStack.OrmLite.
// Description: Illustrates db.DeleteById by primary key, lambda-based conditional deletion with db.Delete(predicate), and SqlExpression criteria batch deletions.
// Author: Milan Bhadarka

using System;
using System.Data;
using ServiceStack.OrmLite;

namespace CSharpDemo.ORM;

/// <summary>
/// Provides demonstrations of primary key, conditional, and expression-based deletion operations in ServiceStack.OrmLite.
/// </summary>
public class DeleteDemo
{
    /// <summary>
    /// Executes sequential demonstrations showing deletion by ID, deletion by conditional lambda, and deletion via SqlExpression.
    /// </summary>
    /// <remarks>
    /// Called from: OrmDemo.Run()
    /// Process Logic:
    /// 1. Seed 3 temporary records to isolate deletion testing.
    /// 2. Delete single record by primary key via db.DeleteById&lt;T&gt;.
    /// 3. Delete record using lambda expression matching email.
    /// 4. Delete multiple records matching a compound SqlExpression criteria.
    /// 5. Verify residual row count in MySQL.
    /// </remarks>
    public static void Run()
    {
        Console.WriteLine("\n 06 - DELETE OPERATIONS IN ORMLITE ");

        using IDbConnection db = OrmConfig.OpenDb();

        db.CreateTableIfNotExists<OrmDepartment>();
        db.CreateTableIfNotExists<OrmEmployee>();

        var dept = db.Single<OrmDepartment>(x => x.Code == "QA") ?? new OrmDepartment { Name = "QA", Code = "QA" };
        int dId = dept.Id != 0 ? dept.Id : (int)db.Insert(dept, selectIdentity: true);

        // Seed temporary test records to delete
        var tempEmp1 = new OrmEmployee { Name = "Delete Me 1", Email = "del1@test.com", DepartmentId = dId, Score = 40, IsActive = false };
        var tempEmp2 = new OrmEmployee { Name = "Delete Me 2", Email = "del2@test.com", DepartmentId = dId, Score = 30, IsActive = false };
        var tempEmp3 = new OrmEmployee { Name = "Delete Me 3", Email = "del3@test.com", DepartmentId = dId, Score = 20, IsActive = false };

        long id1 = db.Insert(tempEmp1, selectIdentity: true);
        long id2 = db.Insert(tempEmp2, selectIdentity: true);
        long id3 = db.Insert(tempEmp3, selectIdentity: true);
        Console.WriteLine($"Seeded 3 test records with IDs: {id1}, {id2}, {id3}");

        // 1. Delete by Primary Key (DeleteById)
        Console.WriteLine("\n[1] Delete by Primary Key (db.DeleteById<T>):");
        int rows1 = db.DeleteById<OrmEmployee>(id1);
        Console.WriteLine($" -> Deleted Employee ID {id1}. Rows affected: {rows1}");

        // 2. Conditional Delete with Lambda Predicate
        Console.WriteLine("\n[2] Conditional Delete (db.Delete<T>(x => condition)):");
        int rows2 = db.Delete<OrmEmployee>(x => x.Email == "del2@test.com");
        Console.WriteLine($" -> Deleted where Email = 'del2@test.com'. Rows affected: {rows2}");

        // 3. Delete using SqlExpression Builder
        Console.WriteLine("\n[3] Delete with SqlExpression (db.From<T>().Where(...)):");
        var deleteExp = db.From<OrmEmployee>()
                          .Where(x => x.Name.StartsWith("Delete Me") && x.Score < 50);

        int rows3 = db.Delete<OrmEmployee>(deleteExp);
        Console.WriteLine($" -> Deleted using expression. Rows affected: {rows3}");

        // Verify remaining count
        long remaining = db.Count<OrmEmployee>(x => x.Name.StartsWith("Delete Me"));
        Console.WriteLine($"\nRemaining temporary test records in DB: {remaining}");
    }
}
