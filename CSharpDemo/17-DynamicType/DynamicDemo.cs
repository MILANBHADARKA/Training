// Module Name: DynamicDemo
// Purpose: Demonstrates the dynamic type keyword, the Dynamic Language Runtime (DLR), and compares var, object, and dynamic.
// Description: Illustrates compile-time vs runtime type resolution, runtime type mutation, absence of compiler type-checking, and handling runtime binding exceptions (RuntimeBinderException).
// Author: Milan Bhadarka

using System;
using Microsoft.CSharp.RuntimeBinder;

namespace CSharpDemo.DynamicType;

/// <summary>
/// Provides demonstrations of runtime late-bound typing in C# using the dynamic keyword.
/// </summary>
public class DynamicDemo
{
    /// <summary>
    /// Executes sequential demonstrations contrasting var, object, and dynamic, and showing runtime binder errors.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method18()
    /// Process Logic:
    /// 1. Compare compile-time static inference (var) vs root reference casting (object) vs late-bound (dynamic).
    /// 2. Change the underlying type assigned to a dynamic variable from string to int, then to boolean.
    /// 3. Invoke a non-existent method on dynamic instance to demonstrate RuntimeBinderException handling.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine(" DYNAMIC TYPE DEMO ");

        // 1. Comparison: var vs object vs dynamic
        Console.WriteLine("\n 1. Var vs Object vs Dynamic ");

        // 'var' is statically typed at compile-time by the compiler
        var myVar = "Hello";
        Console.WriteLine($"VAR    : {myVar.ToUpper()}");

        // 'object' requires explicit casting before accessing member methods
        object myObj = "Hello";
        Console.WriteLine($"OBJECT : {((string)myObj).ToUpper()}");

        // 'dynamic' bypasses compile-time checks and evaluates members via DLR at runtime
        dynamic myDyn = "Hello";
        Console.WriteLine($"DYNAMIC: {myDyn.ToUpper()}");

        // 2. Type mutation during runtime execution
        Console.WriteLine("\n 2. Changing Types at Runtime ");
        dynamic flexVariable = "I am a string!";
        Console.WriteLine($"Value: {flexVariable} | Type: {flexVariable.GetType()}");

        // Reassign to integer
        flexVariable = 404;
        Console.WriteLine($"Value: {flexVariable} | Type: {flexVariable.GetType()}");

        // Reassign to boolean
        flexVariable = true;
        Console.WriteLine($"Value: {flexVariable} | Type: {flexVariable.GetType()}");

        // 3. RuntimeBinderException illustration
        Console.WriteLine("\n 3. The Danger (Runtime Crashes!) ");
        dynamic dangerousVariable = "Programming is fun";

        try
        {
            // Typo compiles without error because the compiler disables static type checking
            Console.WriteLine("Attempting to call a non-existent method...");
            dangerousVariable.ToUpppR();
        }
        catch (RuntimeBinderException ex)
        {
            // Exception is only thrown at runtime when the DLR fails to locate the member
            Console.WriteLine($"[CRASH CAUGHT!] -> {ex.Message}");
        }

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }
}
