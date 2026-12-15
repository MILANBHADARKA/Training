// Module Name: TableSchemaApiDemo
// Purpose: Demonstrates programmatic schema management and inspection in ServiceStack.OrmLite.
// Description: Illustrates generating CREATE TABLE DDL statements, creating tables via CreateTableIfNotExists, inspecting table and column existence, inserting records into dynamically managed tables, and dropping tables via DropTable.
// Author: Milan Bhadarka

using System;
using System.Data;
using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;

namespace CSharpDemo.ORM;

/// <summary>
/// Temporary model used for testing programmatic table creation, inspection, and drop schema APIs.
/// </summary>
[Alias("orm_temp_audit_log")]
public class TempAuditLog
{
    /// <summary>
    /// Unique auto-increment primary key identifier.
    /// <para>For Example: 1</para>
    /// </summary>
    [AutoIncrement]
    [PrimaryKey]
    public int Id { get; set; }

    /// <summary>
    /// Description of the audited operation.
    /// <para>For Example: "User Logged In"</para>
    /// </summary>
    [Required]
    [StringLength(200)]
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// Timestamp recording when the action took place.
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.Now;

    /// <summary>
    /// Client IP address captured during audit logging.
    /// <para>For Example: "192.168.1.10"</para>
    /// </summary>
    [StringLength(50)]
    public string UserIp { get; set; } = "127.0.0.1";
}

/// <summary>
/// Provides demonstrations of DDL generation, table schema existence checks, and schema lifecycle operations in ServiceStack.OrmLite.
/// </summary>
public class TableSchemaApiDemo
{
    /// <summary>
    /// Executes sequential demonstrations showing DDL statement generation, table creation, column existence inspection, record insertion, and table dropping.
    /// </summary>
    /// <remarks>
    /// Called from: OrmDemo.Run()
    /// Process Logic:
    /// 1. Generate MySQL CREATE TABLE DDL string without executing it.
    /// 2. Create the table in MySQL using db.CreateTableIfNotExists&lt;TempAuditLog&gt;.
    /// 3. Verify table existence and column existence via schema inspection APIs.
    /// 4. Insert temporary record to verify active data operations.
    /// 5. Drop the table using db.DropTable&lt;TempAuditLog&gt; and verify deletion.
    /// </remarks>
    public static void Run()
    {
        Console.WriteLine("\n 11 - TABLE SCHEMA API & DDL IN ORMLITE ");

        using IDbConnection db = OrmConfig.OpenDb();

        // 1. Inspect Generated DDL without executing
        Console.WriteLine("[1] Inspect Generated CREATE TABLE DDL (MySqlDialect.Provider.ToCreateTableStatement):");
        string ddl = MySqlDialect.Provider.ToCreateTableStatement(typeof(TempAuditLog));
        Console.WriteLine($"\n--- Generated MySQL DDL ---\n{ddl}\n---------------------------");

        // 2. Create Table If Not Exists
        Console.WriteLine("\n[2] Create Table If Not Exists (db.CreateTableIfNotExists<T>):");
        bool created = db.CreateTableIfNotExists<TempAuditLog>();
        Console.WriteLine($" -> Table created or verified. Success: {created}");

        // 3. Verify Table and Column Existence
        Console.WriteLine("\n[3] Schema Verification APIs (db.TableExists & db.ColumnExists):");
        bool tableExists = db.TableExists<TempAuditLog>();
        bool colActionExists = db.ColumnExists<TempAuditLog>(x => x.Action);

        Console.WriteLine($" -> Table 'orm_temp_audit_log' Exists?   : {tableExists}");
        Console.WriteLine($" -> Column 'Action' Exists?              : {colActionExists}");

        // 4. Insert a test record
        db.Insert(new TempAuditLog { Action = "User Logged In", UserIp = "192.168.1.10" });
        Console.WriteLine($" -> Current row count: {db.Count<TempAuditLog>()}");

        // 5. Drop Table
        Console.WriteLine("\n[4] Drop Table (db.DropTable<T>):");
        db.DropTable<TempAuditLog>();
        bool existsAfterDrop = db.TableExists<TempAuditLog>();
        Console.WriteLine($" -> Dropped table. Table still exists in MySQL? : {existsAfterDrop}");
    }
}
