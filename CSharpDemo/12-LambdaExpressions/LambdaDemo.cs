// Module Name: LambdaDemo
// Purpose: Demonstrates C# Lambda expressions (=>), Action/Func delegates, and collection functional predicates.
// Description: Illustrates void delegates (Action<T>), value-returning delegates (Func<T, TResult>), list querying with predicate lambdas (FindAll), functional iteration (ForEach), and multiline statement lambdas.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;

namespace CSharpDemo.LambdaExpressions;

/// <summary>
/// Represents a task item for lambda filtering and mutation testing.
/// </summary>
public class DemoTask
{
    /// <summary>
    /// Unique identifier for the task.
    /// <para>For Example: 1</para>
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Title or description of the task.
    /// <para>For Example: "Database Design"</para>
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Indicates whether the task is finalized.
    /// <para>For Example: true</para>
    /// </summary>
    public bool IsCompleted { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="DemoTask"/> class.
    /// </summary>
    /// <param name="id">Task identifier.</param>
    /// <param name="name">Task title.</param>
    /// <param name="isCompleted">Completion status.</param>
    public DemoTask(int id, string name, bool isCompleted)
    {
        Id = id;
        Name = name;
        IsCompleted = isCompleted;
    }
}

/// <summary>
/// Demonstrates C# lambda expressions, Action/Func delegate variables, and collection predicates.
/// </summary>
public class LambdaDemo
{
    /// <summary>
    /// Executes sequential demonstrations of single-line and multiline lambdas, built-in delegates, and list processing.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method14()
    /// Process Logic:
    /// 1. Declare and invoke Action&lt;string&gt; void-returning lambda.
    /// 2. Declare and invoke Func&lt;int, int, int&gt; calculation lambda.
    /// 3. Filter collection using FindAll with boolean predicate lambda.
    /// 4. Iterate and print collection items using List.ForEach with consumer lambda.
    /// 5. Demonstrate statement block multiline lambda with side effects.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine(" LAMBDA EXPRESSIONS (=>) DEMO ");

        // 1. Action and Func delegates
        Console.WriteLine("\n 1. Storing Lambdas in Variables (Action & Func) ");

        // Action: takes input and returns void
        Action<string> printTitle = title => Console.WriteLine($" {title.ToUpper()}");
        printTitle("Task Report");

        // Func: takes inputs and returns computed result
        Func<int, int, int> calculateTotalHours = (hours, minutes) => hours + (minutes / 60);
        int total = calculateTotalHours(5, 120);
        Console.WriteLine($"Total hours calculated by lambda: {total}");

        // 2. Collection processing using lambdas
        Console.WriteLine("\n 2. Using Lambdas to Filter and Manipulate Lists ");
        List<DemoTask> tasks = new List<DemoTask>
        {
            new DemoTask(1, "Database Design", true),
            new DemoTask(2, "C# Fundamentals", true),
            new DemoTask(3, "Lambda Expressions", false),
            new DemoTask(4, "Entity Framework", false)
        };

        // Filter pending tasks using inline predicate
        List<DemoTask> pendingTasks = tasks.FindAll(t => !t.IsCompleted);

        Console.WriteLine("Pending Tasks:");
        pendingTasks.ForEach(t => Console.WriteLine($"- {t.Name}"));

        // 3. Multiline statement lambda with side-effects
        Console.WriteLine("\n 3. Multi-line Lambdas ");
        Action<DemoTask> processTask = task =>
        {
            Console.WriteLine($"Processing task: {task.Name}...");
            task.IsCompleted = true;
            Console.WriteLine("Done!");
        };

        if (pendingTasks.Count > 0)
        {
            processTask(pendingTasks[0]);
        }

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }
}
