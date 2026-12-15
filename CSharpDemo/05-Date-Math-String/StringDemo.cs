// Module Name: StringDemo
// Purpose: Demonstrates C# string operations, immutability, formatting, and high-performance StringBuilder manipulation.
// Description: Illustrates verbatim and raw multiline strings, string indexing/slicing, trimming, casing, searching, ordinal comparison, replacement, splitting, joining, null-validation, interpolation, and mutable StringBuilder operations.
// Author: Milan Bhadarka

using System;
using System.Text;

namespace CSharpDemo.DateMathString;

/// <summary>
/// Provides comprehensive demonstrations of immutable string manipulations and high-performance StringBuilder patterns.
/// </summary>
public class StringDemo
{
    /// <summary>
    /// Executes sequential demonstrations covering string initialization, manipulation, comparison, and dynamic construction.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method7()
    /// Process Logic:
    /// 1. Demonstrate string literals, escape sequences, verbatim paths, and raw multiline strings.
    /// 2. Show immutability behavior and memory allocation impact.
    /// 3. Demonstrate search, slicing, ordinal comparisons, and regex-free text replacement.
    /// 4. Demonstrate array splitting, delimited joining, and null/whitespace verification.
    /// 5. Demonstrate efficient mutable string construction using StringBuilder.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine("STRING DEMO");

        BasicStrings();
        StringProperties();
        StringImmutability();
        TrimAndWhitespace();
        ChangingCase();
        SearchingStrings();
        ComparingStrings();
        ExtractingStrings();
        ReplacingStrings();
        SplittingStrings();
        JoiningStrings();
        CheckingNullAndEmpty();
        StringInterpolation();
        StringBuilderDemo();

        Console.WriteLine("STRING DEMO END");
        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }

    /// <summary>
    /// Demonstrates string literal formats including escaped strings, verbatim paths, and C# 11 raw string literals.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// </remarks>
    private void BasicStrings()
    {
        Console.WriteLine("\n 1. BASIC STRINGS ");

        string name = "Milan";
        string course = "Information Technology";

        Console.WriteLine($"Name   : {name}");
        Console.WriteLine($"Course : {course}");

        // Escaped quotation marks
        string message = "Hello \"Milan\"";
        Console.WriteLine($"Message: {message}");

        // Verbatim literal suppresses backslash escape processing
        string path = @"C:\Users\Milan\Documents";
        Console.WriteLine($"Path: {path}");

        // Raw multiline string literal
        string description = """
            This is a multiline string.
            It can contain multiple lines
            without using \n.
            """;
        Console.WriteLine(description);
    }

    /// <summary>
    /// Demonstrates inspecting string length and character indexer access.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// </remarks>
    private void StringProperties()
    {
        Console.WriteLine("\n 2. STRING PROPERTIES ");

        string text = "Hello World";

        Console.WriteLine($"Text   : {text}");
        Console.WriteLine($"Length : {text.Length}");
        Console.WriteLine($"First character : {text[0]}");
        Console.WriteLine($"Last character  : {text[text.Length - 1]}");
    }

    /// <summary>
    /// Demonstrates the immutability characteristic of System.String in .NET.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// Insight: Invoking methods like ToUpper() creates a brand new string instance in memory; the original is unaltered.
    /// </remarks>
    private void StringImmutability()
    {
        Console.WriteLine("\n 3. STRING IMMUTABILITY ");

        string original = "hello";
        string upper = original.ToUpper();

        Console.WriteLine($"Original : {original}");
        Console.WriteLine($"New      : {upper}");
        Console.WriteLine("The original string was not modified.");

        // Direct in-place mutation like original[0] = 'H' is prohibited by the C# compiler
        original = "Hello";
        Console.WriteLine($"After assignment: {original}");
    }

    /// <summary>
    /// Demonstrates stripping leading and trailing whitespace characters.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// </remarks>
    private void TrimAndWhitespace()
    {
        Console.WriteLine("\n 4. TRIM AND WHITESPACE ");

        string text = "   Hello World   ";

        Console.WriteLine($"Original    : '{text}'");
        Console.WriteLine($"Trim        : '{text.Trim()}'");
        Console.WriteLine($"TrimStart   : '{text.TrimStart()}'");
        Console.WriteLine($"TrimEnd     : '{text.TrimEnd()}'");
    }

    /// <summary>
    /// Demonstrates uppercase and lowercase conversion methods.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// </remarks>
    private void ChangingCase()
    {
        Console.WriteLine("\n 5. CHANGING CASE ");

        string text = "Getting Started With C#";

        Console.WriteLine($"Original  : {text}");
        Console.WriteLine($"Uppercase : {text.ToUpper()}");
        Console.WriteLine($"Lowercase : {text.ToLower()}");
        Console.WriteLine("Original remains unchanged because strings are immutable.");
    }

    /// <summary>
    /// Demonstrates string search operations: Contains, StartsWith, EndsWith, IndexOf, and LastIndexOf.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// </remarks>
    private void SearchingStrings()
    {
        Console.WriteLine("\n 6. SEARCHING STRINGS ");

        string text = "Getting Started with SQL and C#";

        Console.WriteLine($"Contains 'SQL': {text.Contains("SQL")}");
        Console.WriteLine($"Contains 'sql' ignoring case: {text.Contains("sql", StringComparison.OrdinalIgnoreCase)}");
        Console.WriteLine($"Starts with 'Getting': {text.StartsWith("Getting")}");
        Console.WriteLine($"Ends with 'C#': {text.EndsWith("C#")}");
        Console.WriteLine($"Index of 'SQL': {text.IndexOf("SQL")}");
        Console.WriteLine($"Last index of 't': {text.LastIndexOf('t')}");
    }

    /// <summary>
    /// Demonstrates value equality and case-insensitive string comparisons.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// Best Practice: Use StringComparison.OrdinalIgnoreCase for predictable culture-invariant matching.
    /// </remarks>
    private void ComparingStrings()
    {
        Console.WriteLine("\n 7. COMPARING STRINGS ");

        string first = "Milan";
        string second = "Milan";
        string third = "milan";

        Console.WriteLine($"first == second: {first == second}");
        Console.WriteLine($"first == third: {first == third}");
        Console.WriteLine($"Equals ignoring case: {string.Equals(first, third, StringComparison.OrdinalIgnoreCase)}");
    }

    /// <summary>
    /// Demonstrates substring extraction using traditional Substring and modern C# range indices.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// </remarks>
    private void ExtractingStrings()
    {
        Console.WriteLine("\n 8. EXTRACTING STRINGS ");

        string text = "Getting Started with C#";
        string firstWord = text.Substring(0, 7);

        Console.WriteLine($"Original   : {text}");
        Console.WriteLine($"First word : {firstWord}");

        // C# 8+ range slicing syntax
        Console.WriteLine($"First 7 characters: {text[..7]}");
        Console.WriteLine($"From index 8: {text[8..]}");
        Console.WriteLine($"Last 2 characters: {text[^2..]}");
        Console.WriteLine($"Character at index 0: {text[0]}");
        Console.WriteLine($"Last character: {text[^1]}");
    }

    /// <summary>
    /// Demonstrates exact and case-insensitive substring replacement.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// </remarks>
    private void ReplacingStrings()
    {
        Console.WriteLine("\n 9. REPLACING STRINGS ");

        string text = "I am learning Java.";
        string updated = text.Replace("Java", "C#");

        Console.WriteLine($"Original : {text}");
        Console.WriteLine($"Updated  : {updated}");

        string sentence = "hello HELLO Hello";
        string result = sentence.Replace("hello", "hi", StringComparison.OrdinalIgnoreCase);

        Console.WriteLine($"Case-insensitive replace: {result}");
    }

    /// <summary>
    /// Demonstrates splitting delimited strings into string arrays.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// </remarks>
    private void SplittingStrings()
    {
        Console.WriteLine("\n 10. SPLITTING STRINGS ");

        string tags = "C#, SQL, Docker, Git";
        string[] tagList = tags.Split(", ");

        Console.WriteLine("Tags:");
        foreach (string tag in tagList)
        {
            Console.WriteLine($"- {tag}");
        }

        // Split CSV record by comma separator
        string data = "Milan,21,India";
        string[] values = data.Split(',');

        Console.WriteLine("\nCSV-like data:");
        foreach (string value in values)
        {
            Console.WriteLine(value);
        }
    }

    /// <summary>
    /// Demonstrates assembling collections into concatenated delimited strings.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// </remarks>
    private void JoiningStrings()
    {
        Console.WriteLine("\n 11. JOINING STRINGS ");

        string[] skills = { "C#", "SQL", "Docker", "Git" };
        string result = string.Join(", ", skills);
        Console.WriteLine(result);

        string path = string.Join("/", "home", "milan", "projects", "csharp");
        Console.WriteLine($"Path: {path}");
    }

    /// <summary>
    /// Demonstrates validating null, empty, and whitespace-only string conditions.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// </remarks>
    private void CheckingNullAndEmpty()
    {
        Console.WriteLine("\n 12. NULL AND EMPTY STRINGS ");

        string? value1 = null;
        string value2 = "";
        string value3 = "   ";
        string value4 = "Hello";

        Console.WriteLine($"value1 IsNullOrEmpty: {string.IsNullOrEmpty(value1)}");
        Console.WriteLine($"value2 IsNullOrEmpty: {string.IsNullOrEmpty(value2)}");
        Console.WriteLine($"value3 IsNullOrWhiteSpace: {string.IsNullOrWhiteSpace(value3)}");
        Console.WriteLine($"value4 IsNullOrWhiteSpace: {string.IsNullOrWhiteSpace(value4)}");
    }

    /// <summary>
    /// Demonstrates string interpolation formatting and in-line expression evaluation.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// </remarks>
    private void StringInterpolation()
    {
        Console.WriteLine("\n 13. STRING INTERPOLATION ");

        string name = "Milan";
        int age = 21;
        string message = $"My name is {name} and I am {age} years old.";
        Console.WriteLine(message);

        int a = 10;
        int b = 20;
        Console.WriteLine($"Sum of {a} and {b} = {a + b}");
    }

    /// <summary>
    /// Demonstrates high-performance mutable string operations using <see cref="StringBuilder"/>.
    /// </summary>
    /// <remarks>
    /// Called from: StringDemo.Run()
    /// Performance Benefit: Avoids generating intermediate heap allocations during repeated concatenations.
    /// </remarks>
    private void StringBuilderDemo()
    {
        Console.WriteLine("\n 16. STRING BUILDER ");

        StringBuilder builder = new StringBuilder();

        builder.Append("Hello");
        builder.Append(" ");
        builder.Append("Milan");
        Console.WriteLine($"After Append: {builder}");

        builder.AppendLine();
        builder.AppendLine("Welcome to C#");
        Console.WriteLine($"After AppendLine:\n{builder}");

        builder.Insert(0, "Message: ");
        Console.WriteLine($"After Insert:\n{builder}");

        builder.Replace("C#", ".NET");
        Console.WriteLine($"After Replace:\n{builder}");

        builder.Remove(0, 9);
        Console.WriteLine($"After Remove:\n{builder}");

        string finalText = builder.ToString();
        Console.WriteLine($"Final string: {finalText}");
    }
}
