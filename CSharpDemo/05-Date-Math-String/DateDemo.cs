// Module Name: DateDemo
// Purpose: Demonstrates System.DateTime, TimeSpan, and DateTimeOffset operations.
// Description: Illustrates date component extraction, date arithmetic (AddDays, AddMonths), interval calculation via TimeSpan, and UTC timezone handling with DateTimeOffset.
// Author: Milan Bhadarka

using System;

namespace CSharpDemo.DateMathString;

/// <summary>
/// Provides demonstrations of date, time, duration arithmetic, and timezone timestamps in .NET.
/// </summary>
public class DateTimeDemo
{
    /// <summary>
    /// Executes date inspection, date arithmetic, span calculations, and UTC timestamp operations.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method5()
    /// Process Logic:
    /// 1. Extract and display current date, day, month, year, and day of week.
    /// 2. Perform forward and backward date arithmetic using AddDays and AddMonths.
    /// 3. Compute interval difference between two timestamps via TimeSpan.
    /// 4. Capture current UTC timestamp using DateTimeOffset.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine("DATE AND TIME DEMO");

        DateTime publishedAt = DateTime.Now;

        Console.WriteLine($"Published: {publishedAt}");
        Console.WriteLine($"Date: {publishedAt.Date}");
        Console.WriteLine($"Year: {publishedAt.Year}");
        Console.WriteLine($"Month: {publishedAt.Month}");
        Console.WriteLine($"Day: {publishedAt.Day}");
        Console.WriteLine($"Day of Week: {publishedAt.DayOfWeek}");

        // Date arithmetic operations
        Console.WriteLine($"\nAfter 7 days: {publishedAt.AddDays(7)}");
        Console.WriteLine($"After 1 month: {publishedAt.AddMonths(1)}");
        Console.WriteLine($"Before 2 days: {publishedAt.AddDays(-2)}");

        // Duration calculation using TimeSpan
        DateTime reviewDate = publishedAt.AddDays(7);
        TimeSpan difference = reviewDate - publishedAt;

        Console.WriteLine($"\nReview Date: {reviewDate}");
        Console.WriteLine($"Days until review: {difference.Days}");

        // Universal Time Coordinate (UTC) offset
        DateTimeOffset utcNow = DateTimeOffset.UtcNow;
        Console.WriteLine($"UTC: {utcNow}");

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }
}
