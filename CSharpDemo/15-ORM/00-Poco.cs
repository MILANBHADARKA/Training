// Module Name: PocoDemo
// Purpose: Demonstrates Plain Old CLR Objects (POCOs) and Data Annotations in ServiceStack.OrmLite.
// Description: Illustrates mapping C# classes to relational tables via [Alias], [PrimaryKey], [AutoIncrement], [Required], [StringLength], [Index], [Default], [References], [Reference], and [Ignore].
// Author: Milan Bhadarka

using System;
using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;

namespace CSharpDemo.ORM;

/// <summary>
/// Represents the organizational department entity in MySQL.
/// Demonstrates [Alias], [AutoIncrement], [PrimaryKey], and [Required].
/// </summary>
[Alias("orm_departments")]
public class OrmDepartment
{
    /// <summary>
    /// Unique auto-incrementing primary key identifier.
    /// <para>For Example: 1</para>
    /// </summary>
    [AutoIncrement]
    [PrimaryKey]
    public int Id { get; set; }

    /// <summary>
    /// Department functional title.
    /// <para>For Example: "Information Technology"</para>
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Unique organizational code identifier.
    /// <para>For Example: "IT" or "HR"</para>
    /// </summary>
    [StringLength(20)]
    [Index(Unique = true)]
    public string Code { get; set; } = string.Empty;
}

/// <summary>
/// Represents the employee record in MySQL.
/// Demonstrates [References], [Default], [Ignore], and [Reference].
/// </summary>
[Alias("orm_employees")]
public class OrmEmployee
{
    /// <summary>
    /// Unique auto-incrementing primary key identifier.
    /// <para>For Example: 101</para>
    /// </summary>
    [AutoIncrement]
    [PrimaryKey]
    public int Id { get; set; }

    /// <summary>
    /// Full legal name of the employee.
    /// <para>For Example: "Milan Bhadarka"</para>
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Unique enterprise email address.
    /// <para>For Example: "milan@example.com"</para>
    /// </summary>
    [Required]
    [StringLength(150)]
    [Index(Unique = true)]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Foreign Key mapping back to OrmDepartment.Id.
    /// <para>For Example: 1</para>
    /// </summary>
    [References(typeof(OrmDepartment))]
    public int DepartmentId { get; set; }

    /// <summary>
    /// Evaluation performance score.
    /// <para>For Example: 95</para>
    /// </summary>
    [Default(0)]
    public int Score { get; set; }

    /// <summary>
    /// Annual compensation figure.
    /// <para>For Example: 60000.00</para>
    /// </summary>
    [Default(30000.0)]
    public decimal Salary { get; set; }

    /// <summary>
    /// Status indicating whether the employee is currently active.
    /// <para>For Example: true</para>
    /// </summary>
    [Default(1)]
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Timestamp recording entity creation.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// Ephemeral session token ignored during table creation and query mapping.
    /// </summary>
    [Ignore]
    public string SessionToken { get; set; } = string.Empty;

    /// <summary>
    /// Navigational reference to the parent department populated via OrmLite reference loader.
    /// </summary>
    [Reference]
    public OrmDepartment? Department { get; set; }
}

/// <summary>
/// Demonstrates inspection and reflection of POCO metadata in ServiceStack.OrmLite.
/// </summary>
public class PocoDemo
{
    /// <summary>
    /// Executes sequential demonstration inspecting POCO mapping definitions and attributes.
    /// </summary>
    /// <remarks>
    /// Called from: OrmDemo.Run()
    /// Process Logic:
    /// 1. Explain OrmLite data annotations.
    /// 2. Inspect ModelDefinition for OrmEmployee using OrmLite internal reflection.
    /// 3. Output mapped table name, primary key column, and field column metadata.
    /// </remarks>
    public static void Run()
    {
        Console.WriteLine("\n 00 - POCO (PLAIN OLD CLR OBJECTS) DEMO ");

        Console.WriteLine("In ORMLite, tables are defined as simple, standard C# classes (POCOs).");
        Console.WriteLine("Data annotations customize how ORMLite generates SQL and maps data:\n");

        Console.WriteLine("1. [Alias(\"orm_employees\")]     -> Customizes the MySQL table or column name.");
        Console.WriteLine("2. [AutoIncrement] & [PrimaryKey]-> Defines the primary key column.");
        Console.WriteLine("3. [Required] & [StringLength(n)]-> Generates NOT NULL and VARCHAR(n) columns.");
        Console.WriteLine("4. [Index(Unique = true)]        -> Generates UNIQUE KEY indexes in MySQL.");
        Console.WriteLine("5. [Default(val)]                -> Generates MySQL DEFAULT column values.");
        Console.WriteLine("6. [References(typeof(Parent))]  -> Foreign Key definition linking tables.");
        Console.WriteLine("7. [Ignore]                      -> Ignores the property completely from DB schema.");
        Console.WriteLine("8. [Reference]                   -> Automates 1-to-1 or 1-to-many relationship loading.\n");

        Console.WriteLine("Inspecting ModelDefinition for OrmEmployee via OrmLite reflection:");
        var modelDef = ModelDefinition<OrmEmployee>.Definition;
        Console.WriteLine($" -> Table Name in MySQL : {modelDef.ModelName}");
        Console.WriteLine($" -> Primary Key Column  : {modelDef.PrimaryKey?.FieldName}");
        Console.WriteLine($" -> Total Mapped Columns: {modelDef.FieldDefinitions.Count}");

        Console.WriteLine("\nPOCO definition inspected successfully!");
    }
}
