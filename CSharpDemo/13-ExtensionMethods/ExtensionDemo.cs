// Module Name: ExtensionDemo
// Purpose: Demonstrates C# Extension Methods that augment existing types without source modification or inheritance.
// Description: Illustrates static extension class structure, the 'this' parameter modifier, string title casing, DateTime formatting for MySQL compatibility, and integer parity calculation.
// Author: Milan Bhadarka

using System;

namespace CSharpDemo.ExtensionMethods;

/// <summary>
/// Provides extension methods for standard .NET value and reference types.
/// </summary>
public static class CustomExtensions
{
    /// <summary>
    /// Converts the first character of the string to uppercase and remaining characters to lowercase.
    /// </summary>
    /// <remarks>
    /// Called from: ExtensionDemo.Run()
    /// </remarks>
    /// <param name="input">The string to format.</param>
    /// <returns>A title-cased copy of the input string, or original if null/whitespace.</returns>
    public static string ToTitleCase(this string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return input;
        }

        return char.ToUpper(input[0]) + input[1..].ToLower();
    }

    /// <summary>
    /// Formats a <see cref="DateTime"/> instance into a MySQL-compatible standard DATETIME string.
    /// </summary>
    /// <remarks>
    /// Called from: ExtensionDemo.Run()
    /// Format pattern: "yyyy-MM-dd HH:mm:ss"
    /// </remarks>
    /// <param name="date">The DateTime instance to format.</param>
    /// <returns>A string representation formatted for MySQL query parameters.</returns>
    public static string ToMySqlFormat(this DateTime date)
    {
        return date.ToString("yyyy-MM-dd HH:mm:ss");
    }

    /// <summary>
    /// Evaluates whether an integer value is evenly divisible by two.
    /// </summary>
    /// <remarks>
    /// Called from: ExtensionDemo.Run()
    /// </remarks>
    /// <param name="number">The integer number to test.</param>
    /// <returns><c>true</c> if the number is even; otherwise, <c>false</c>.</returns>
    public static bool IsEven(this int number)
    {
        return number % 2 == 0;
    }
}

/// <summary>
/// Demonstrates consuming custom extension methods seamlessly on standard C# types.
/// </summary>
public class ExtensionDemo
{
    /// <summary>
    /// Executes sequential demonstrations of string, DateTime, and integer extension methods.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method15()
    /// Process Logic:
    /// 1. Invoke ToTitleCase on unformatted string.
    /// 2. Invoke ToMySqlFormat on DateTime.Now.
    /// 3. Invoke IsEven on integer variable to evaluate parity condition.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine(" EXTENSION METHODS DEMO ");

        // 1. String Extension
        Console.WriteLine("\n 1. String Extension (.ToTitleCase()) ");
        string rawName = "mILaN";
        Console.WriteLine($"Raw Name: {rawName}");

        string cleanName = rawName.ToTitleCase();
        Console.WriteLine($"Clean Name: {cleanName}");

        // 2. DateTime Extension
        Console.WriteLine("\n 2. DateTime Extension (.ToMySqlFormat()) ");
        DateTime rightNow = DateTime.Now;
        Console.WriteLine($"Standard C# Date: {rightNow}");
        Console.WriteLine($"MySQL Ready Date: {rightNow.ToMySqlFormat()}");

        // 3. Integer Extension
        Console.WriteLine("\n 3. Integer Extension (.IsEven()) ");
        int batchCount = 42;

        if (batchCount.IsEven())
        {
            Console.WriteLine($"The number {batchCount} is an EVEN number.");
        }
        else
        {
            Console.WriteLine($"The number {batchCount} is an ODD number.");
        }

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }
}
