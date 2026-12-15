// Module Name: LinqDemo
// Purpose: Demonstrates Language Integrated Query (LINQ) operations on in-memory collections and DataTables.
// Description: Covers projection (Select), filtering (Where), ordering (OrderBy, OrderByDescending), element lookup (FirstOrDefault), quantifiers (Any), and querying ADO.NET DataTables via AsEnumerable().
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace CSharpDemo.LINQ;

/// <summary>
/// Represents a team member model used for LINQ query testing.
/// </summary>
public class Member
{
    /// <summary>
    /// Unique identifier for the team member.
    /// <para>For Example: 1</para>
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Full name of the team member.
    /// <para>For Example: "Milan Bhadarka"</para>
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// System operational role assigned.
    /// <para>For Example: "Admin" or "Trainee"</para>
    /// </summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// Academic evaluation score secured.
    /// <para>For Example: 95</para>
    /// </summary>
    public int Score { get; set; }

    /// <summary>
    /// Formats the member details into a readable string.
    /// </summary>
    /// <returns>A formatted summary string.</returns>
    public override string ToString()
    {
        return $"[{Id}] {Name} - {Role} (Score: {Score})";
    }
}

/// <summary>
/// Demonstrates declarative querying of collections and ADO.NET DataTables using LINQ method syntax.
/// </summary>
public class LinqDemo
{
    /// <summary>
    /// Executes sequential demonstrations of LINQ filtering, projection, element lookup, and DataTable querying.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method16()
    /// Process Logic:
    /// 1. Initialize in-memory List&lt;Member&gt; collection.
    /// 2. Apply Where and OrderByDescending operators to extract high-scoring trainees.
    /// 3. Apply Select operator to project uppercase administrator names.
    /// 4. Demonstrate safe single element lookup using FirstOrDefault and existence check with Any.
    /// 5. Query untyped ADO.NET DataTable via AsEnumerable() and typed Field&lt;T&gt; accessors.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine(" LINQ (LANGUAGE INTEGRATED QUERY) DEMO ");

        // Initialize test dataset
        List<Member> team = new List<Member>
        {
            new Member { Id = 1, Name = "Milan", Role = "Admin", Score = 95 },
            new Member { Id = 2, Name = "Raj", Role = "Trainee", Score = 82 },
            new Member { Id = 3, Name = "Simran", Role = "Trainee", Score = 88 },
            new Member { Id = 4, Name = "Amit", Role = "Trainee", Score = 75 },
            new Member { Id = 5, Name = "Neha", Role = "Admin", Score = 90 }
        };

        // 1. LINQ Filtering and Sorting on Generic List
        Console.WriteLine("\n 1. LINQ: Filtering (.Where) and Sorting (.OrderBy) ");
        var topTrainees = team
            .Where(m => m.Role == "Trainee" && m.Score > 80)
            .OrderByDescending(m => m.Score)
            .ToList();

        foreach (var t in topTrainees)
        {
            Console.WriteLine(t.ToString());
        }

        // 2. LINQ Projection
        Console.WriteLine("\n 2. LINQ: Selecting specific data (.Select) ");
        List<string> adminNames = team
            .Where(m => m.Role == "Admin")
            .Select(m => m.Name.ToUpper())
            .ToList();

        Console.WriteLine("Admins: " + string.Join(", ", adminNames));

        // 3. Single item lookup and boolean quantifier
        Console.WriteLine("\n 3. LINQ: Single Items (.FirstOrDefault) & Booleans (.Any) ");
        Member? milan = team.FirstOrDefault(m => m.Id == 1);
        Console.WriteLine($"Found User by ID 1: {milan?.Name}");

        bool needsHelp = team.Any(m => m.Score < 80);
        Console.WriteLine($"Are there any trainees struggling (Score < 80)? : {needsHelp}");

        // 4. LINQ with ADO.NET DataTable
        Console.WriteLine("\n 4. LINQ with DataTable ");
        DataTable dtTopics = new DataTable("Topics");
        dtTopics.Columns.Add("TopicId", typeof(int));
        dtTopics.Columns.Add("TopicName", typeof(string));
        dtTopics.Columns.Add("IsActive", typeof(bool));

        dtTopics.Rows.Add(1, "SQL Basics", false);
        dtTopics.Rows.Add(2, "C# Fundamentals", true);
        dtTopics.Rows.Add(3, "LINQ Queries", true);

        // Convert DataTable to IEnumerable<DataRow> to enable LINQ methods
        var activeTopicNames = dtTopics.AsEnumerable()
            .Where(row => row.Field<bool>("IsActive"))
            .Select(row => new
            {
                TopicName = row.Field<string>("TopicName"),
                TopicId = row.Field<int>("TopicId")
            })
            .ToList();

        Console.WriteLine("Active Topics from DB:");
        foreach (var topic in activeTopicNames)
        {
            Console.WriteLine($" - {topic.TopicName} (ID: {topic.TopicId})");
        }

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }
}
