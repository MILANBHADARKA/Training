// Module Name: Student
// Purpose: Entity model representing a Student.
// Description: Stores core student details such as full name, age, and enrolled course.
// Author: Milan Bhadarka

using System;

namespace CSharpDemo.NamespaceAndLibraries.Models;

/// <summary>
/// Represents student academic profile information.
/// </summary>
public class Student
{
    /// <summary>
    /// Gets or sets the student's full name.
    /// <para>For Example: "Milan Bhadarka"</para>
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the student's age in years.
    /// <para>For Example: 21</para>
    /// </summary>
    public int Age { get; set; }

    /// <summary>
    /// Gets or sets the degree or program course name.
    /// <para>For Example: "Information Technology"</para>
    /// </summary>
    public string Course { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="Student"/> class.
    /// </summary>
    /// <param name="name">Full name of the student.</param>
    /// <param name="age">Current age of the student.</param>
    /// <param name="course">Course or branch title.</param>
    public Student(string name, int age, string course)
    {
        Name = name;
        Age = age;
        Course = course;
    }

    /// <summary>
    /// Displays formatted student profile details to the console.
    /// </summary>
    /// <remarks>
    /// Called from: NamespaceAndLibraryDemo.Run()
    /// </remarks>
    public void DisplayInfo()
    {
        Console.WriteLine($"Name   : {Name}");
        Console.WriteLine($"Age    : {Age}");
        Console.WriteLine($"Course : {Course}");
    }
}
