// Module Name: NamespaceAndLibraryDemo
// Purpose: Demonstrates C# namespaces, internal sub-namespaces, and external base class libraries.
// Description: Shows how to organize code using custom namespaces, access utility classes, and consume .NET BCL libraries (System.Math, System.DateTime).
// Author: Milan Bhadarka

using System;
using CSharpDemo.NamespaceAndLibraries.Models;
using CSharpDemo.NamespaceAndLibraries.Utilities;

namespace CSharpDemo.NamespaceAndLibraries;

/// <summary>
/// Demonstrates organization and consumption of types across multiple namespaces and standard libraries.
/// </summary>
public class NamespaceAndLibraryDemo
{
    /// <summary>
    /// Executes demonstrations for custom models, utility classes, and standard .NET libraries.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method2()
    /// Process Logic:
    /// 1. Create and display a Student instance from Models namespace.
    /// 2. Use StudentHelper from Utilities namespace to evaluate grades.
    /// 3. Demonstrate common methods in System.Math (Round, Ceiling, Floor, Pow).
    /// 4. Demonstrate date formatting in System.DateTime.
    /// 5. Demonstrate fully qualified type names without using directives.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine("NAMESPACE AND LIBRARY DEMO");

        // 1. Class from custom Models namespace
        Student student = new Student(
            "Milan",
            21,
            "Information Technology"
        );

        Console.WriteLine("\n Student Information");
        student.DisplayInfo();

        // 2. Class from custom Utilities namespace
        StudentHelper helper = new StudentHelper();
        int marks = 85;
        string grade = helper.GetGrade(marks);

        Console.WriteLine($"\nMarks : {marks}");
        Console.WriteLine($"Grade : {grade}");
        Console.WriteLine($"Passed: {helper.IsPassed(marks)}");

        // 3. .NET Base Class Library - Math
        double number = 25.7;

        Console.WriteLine("\n Math Library");
        Console.WriteLine($"Original : {number}");
        Console.WriteLine($"Round    : {Math.Round(number)}");
        Console.WriteLine($"Ceiling  : {Math.Ceiling(number)}");
        Console.WriteLine($"Floor    : {Math.Floor(number)}");
        Console.WriteLine($"Square   : {Math.Pow(number, 2)}");

        // 4. .NET Base Class Library - DateTime
        DateTime now = DateTime.Now;

        Console.WriteLine("\n DateTime Library");
        Console.WriteLine($"Current Date : {now:dd-MM-yyyy}");
        Console.WriteLine($"Current Time : {now:HH:mm:ss}");

        // 5. Fully qualified class reference (without import directive)
        System.DateTime tomorrow = System.DateTime.Now.AddDays(1);

        Console.WriteLine("\n Fully Qualified Name ");
        Console.WriteLine($"Tomorrow : {tomorrow:dd-MM-yyyy}");

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }
}
