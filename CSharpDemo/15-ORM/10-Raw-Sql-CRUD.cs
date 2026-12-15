// Module Name: RawSqlCrudDemo
// Purpose: Demonstrates parameterized raw SQL query execution and mapping in ServiceStack.OrmLite.
// Description: Illustrates db.SqlList<T> for mapping raw SELECT queries to POCO collections, db.SqlScalar<T> for single scalar values, db.ExecuteSql for parameterized DML updates, and fetching single-column string lists.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using ServiceStack.OrmLite;

namespace CSharpDemo.ORM;

/// <summary>
/// Provides demonstrations of parameterized raw SQL queries and automatic mapping in ServiceStack.OrmLite.
/// </summary>
public class RawSqlCrudDemo
{
    /// <summary>
    /// Executes sequential demonstrations showing raw SQL SELECT mapping, scalar calculations, non-entity string extraction, and raw UPDATE commands.
    /// </summary>
    /// <remarks>
    /// Called from: OrmDemo.Run()
    /// Process Logic:
    /// 1. Execute parameterized raw SELECT via db.SqlList&lt;OrmEmployee&gt; mapping rows directly to POCO instances.
    /// 2. Execute raw scalar aggregate calculation via db.SqlScalar&lt;long&gt;.
    /// 3. Extract single string column values via db.SqlList&lt;string&gt;.
    /// 4. Execute raw parameterized UPDATE command via db.ExecuteSql.
    /// </remarks>
    public static void Run()
    {
        Console.WriteLine("\n 10 - RAW SQL CRUD IN ORMLITE ");

        Console.WriteLine("While ORMLite generates queries automatically, you can also run");
        Console.WriteLine("custom raw SQL with automatic mapping and SQL injection protection!\n");

        using IDbConnection db = OrmConfig.OpenDb();

        db.CreateTableIfNotExists<OrmDepartment>();
        db.CreateTableIfNotExists<OrmEmployee>();

        // 1. Raw SELECT mapped to POCO List (db.SqlList<T>)
        Console.WriteLine("[1] Parameterized Raw Query mapped to POCO List (db.SqlList<T>):");
        string selectSql = @"SELECT * FROM orm_employees 
                             WHERE Score >= @minScore AND IsActive = @active 
                             ORDER BY Score DESC;";

        var highPerformers = db.SqlList<OrmEmployee>(selectSql, new { minScore = 80, active = 1 });
        Console.WriteLine($" -> Query returned {highPerformers.Count} employees:");
        foreach (var emp in highPerformers)
        {
            Console.WriteLine($"    * {emp.Name} - Score: {emp.Score} | Email: {emp.Email}");
        }

        // 2. Raw Scalar Query (db.SqlScalar<T>)
        Console.WriteLine("\n[2] Parameterized Raw Scalar Query (db.SqlScalar<T>):");
        string countSql = "SELECT COUNT(*) FROM orm_employees WHERE Salary >= @minSalary;";
        long wellPaidCount = db.SqlScalar<long>(countSql, new { minSalary = 45000.0m });
        Console.WriteLine($" -> Employees earning >= $45,000: {wellPaidCount}");

        // 3. Raw Non-Entity Scalar List (db.SqlList<string>)
        Console.WriteLine("\n[3] Fetch Single Column Strings (db.SqlList<string>):");
        string namesSql = "SELECT Name FROM orm_employees WHERE IsActive = 1 ORDER BY Name ASC;";
        List<string> names = db.SqlList<string>(namesSql);
        Console.WriteLine($" -> Active employee names: {string.Join(", ", names)}");

        // 4. Raw UPDATE / EXECUTE Query (db.ExecuteSql)
        Console.WriteLine("\n[4] Parameterized Raw ExecuteSql (UPDATE):");
        string updateSql = @"UPDATE orm_employees 
                             SET Score = LEAST(100, Score + @bonus) 
                             WHERE Score >= @threshold;";

        int affected = db.ExecuteSql(updateSql, new { bonus = 1, threshold = 70 });
        Console.WriteLine($" -> Awarded 1 bonus score point. Rows affected: {affected}");
    }
}

// sqllist
// sqlscalar
// sqlexecutesql