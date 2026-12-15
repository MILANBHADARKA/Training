// Module Name: MathDemo
// Purpose: Demonstrates mathematical calculations and rounding operations using System.Math.
// Description: Illustrates rounding to specific decimal precision, ceiling, floor, absolute values, boundary clamps (min/max), exponents (power), and square roots.
// Author: Milan Bhadarka

using System;

namespace CSharpDemo.DateMathString;

/// <summary>
/// Demonstrates common numeric calculation functions provided by the <see cref="System.Math"/> class.
/// </summary>
public class MathDemo
{
    /// <summary>
    /// Executes sequential demonstrations of math rounding, precision, power, and roots.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method6()
    /// Process Logic:
    /// 1. Evaluate rounding methods: Round(rating, 2), Ceiling, Floor, and Abs.
    /// 2. Evaluate comparative boundary functions: Max and Min.
    /// 3. Evaluate algebraic functions: Pow and Sqrt.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine(" MATH AND NUMBERS DEMO ");

        double rating = 4.736;

        Console.WriteLine($"Rating: {rating}");
        Console.WriteLine($"Round: {Math.Round(rating, 2)}");
        Console.WriteLine($"Ceiling: {Math.Ceiling(rating)}");
        Console.WriteLine($"Floor: {Math.Floor(rating)}");
        Console.WriteLine($"Absolute: {Math.Abs(-rating)}");

        Console.WriteLine($"\nMaximum: {Math.Max(10, 25)}");
        Console.WriteLine($"Minimum: {Math.Min(10, 25)}");
        Console.WriteLine($"Power: {Math.Pow(2, 3)}");
        Console.WriteLine($"Square Root: {Math.Sqrt(25)}");

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }
}
