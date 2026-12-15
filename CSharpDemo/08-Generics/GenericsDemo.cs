// Module Name: GenericsDemo
// Purpose: Demonstrates C# Generics for type-safe code reusability without runtime boxing overhead.
// Description: Covers generic classes (ApiResponse<T>), generic methods with ref parameters (Swap<T>), and generic collection structures (List<T>, Dictionary<TKey, TValue>).
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;

namespace CSharpDemo.Generics;

/// <summary>
/// Generic API response wrapper capable of encapsulating arbitrary response payload models.
/// </summary>
/// <typeparam name="T">The data type of the payload carried in the response.</typeparam>
public class ApiResponse<T>
{
    /// <summary>
    /// Indicates whether the API operation succeeded.
    /// <para>For Example: true</para>
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Descriptive operation message returned by the server.
    /// <para>For Example: "Total users fetched successfully."</para>
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// The strongly-typed data payload of type <typeparamref name="T"/>.
    /// </summary>
    public T? Data { get; set; }

    /// <summary>
    /// Formats and renders the status flag, message, and underlying data payload to the console.
    /// </summary>
    /// <remarks>
    /// Called from: GenericsDemo.Run()
    /// </remarks>
    public void DisplayResponse()
    {
        Console.WriteLine($"[API] Success: {Success} | Message: {Message}");
        if (Data != null)
        {
            Console.WriteLine($"[API] Data Payload: {Data}");
        }
    }
}

/// <summary>
/// Represents student progress statistics for generic API payload testing.
/// </summary>
public class TraineeProfile
{
    /// <summary>
    /// Full name of the trainee.
    /// <para>For Example: "Milan Bhadarka"</para>
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Number of training syllabus topics completed.
    /// <para>For Example: 12</para>
    /// </summary>
    public int CompletedTopics { get; set; }

    /// <summary>
    /// Returns a formatted string representation of the trainee profile.
    /// </summary>
    /// <returns>A summary string containing name and topic count.</returns>
    public override string ToString()
    {
        return $"{Name} (Completed {CompletedTopics} topics)";
    }
}

/// <summary>
/// Provides reusable generic utility helper methods.
/// </summary>
public class UtilityHelper
{
    /// <summary>
    /// Swaps the values of two variables of any identical type in-place using reference passing.
    /// </summary>
    /// <remarks>
    /// Called from: GenericsDemo.Run()
    /// Process Logic:
    /// 1. Cache variable a in temporary holder.
    /// 2. Assign variable b to variable a.
    /// 3. Assign cached temporary to variable b.
    /// </remarks>
    /// <typeparam name="T">The type of the items being swapped.</typeparam>
    /// <param name="a">Reference to the first variable.</param>
    /// <param name="b">Reference to the second variable.</param>
    public void Swap<T>(ref T a, ref T b)
    {
        T temp = a;
        a = b;
        b = temp;
        Console.WriteLine($"Swapped! Now A is {a} and B is {b}");
    }
}

/// <summary>
/// Demonstrates generic collections, generic classes, and generic methods.
/// </summary>
public class GenericsDemo
{
    /// <summary>
    /// Executes sequential demonstrations of generic collections, generic class wrappers, and generic methods.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method10()
    /// Process Logic:
    /// 1. Demonstrate type-safe collections: List&lt;string&gt; and Dictionary&lt;int, string&gt;.
    /// 2. Instantiate generic ApiResponse&lt;int&gt; and ApiResponse&lt;TraineeProfile&gt;.
    /// 3. Invoke generic Swap&lt;T&gt; method with integers and strings.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine(" GENERICS DEMO ");

        // 1. Generic Collections
        Console.WriteLine("\n 1. Generic Collections (List & Dictionary) ");

        // List<T> guarantees type-safety at compile-time
        List<string> activeModules = new List<string> { "MySQL", "C# Basics", "DevExtreme" };
        activeModules.Add("ASP.NET Core");

        Console.WriteLine("Active Training Modules:");
        foreach (var module in activeModules)
        {
            Console.WriteLine($" - {module}");
        }

        // Dictionary<TKey, TValue> for O(1) keyed lookups
        Dictionary<int, string> batchNames = new Dictionary<int, string>();
        batchNames.Add(101, "Backend Batch A");
        batchNames.Add(102, "Frontend Batch B");

        Console.WriteLine("\nBatches Dictionary Lookup:");
        Console.WriteLine($"Batch 101 is called: {batchNames[101]}");

        // 2. Generic Classes (ApiResponse<T>)
        Console.WriteLine("\n 2. Generic Classes (ApiResponse<T>) ");

        // Wrapping primitive scalar integer
        var countResponse = new ApiResponse<int>
        {
            Success = true,
            Message = "Total users fetched successfully.",
            Data = 45
        };
        countResponse.DisplayResponse();

        Console.WriteLine("------------------");

        // Wrapping complex reference entity
        var profileResponse = new ApiResponse<TraineeProfile>
        {
            Success = true,
            Message = "Profile fetched.",
            Data = new TraineeProfile { Name = "Milan", CompletedTopics = 12 }
        };
        profileResponse.DisplayResponse();

        // 3. Generic Methods
        Console.WriteLine("\n 3. Generic Methods ");
        UtilityHelper utils = new UtilityHelper();

        // Swapping integer values
        int num1 = 10, num2 = 99;
        Console.WriteLine($"Before Swap (Ints): num1={num1}, num2={num2}");
        utils.Swap<int>(ref num1, ref num2);

        // Swapping string values with compiler type inference
        string str1 = "Apple", str2 = "Banana";
        Console.WriteLine($"\nBefore Swap (Strings): str1={str1}, str2={str2}");
        utils.Swap(ref str1, ref str2);

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }
}
