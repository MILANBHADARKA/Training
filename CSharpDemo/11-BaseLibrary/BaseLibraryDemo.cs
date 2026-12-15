// Module Name: BaseLibraryDemo
// Purpose: Demonstrates essential utility classes from the .NET Base Class Library (BCL).
// Description: Illustrates input pattern validation via System.Text.RegularExpressions.Regex, high-precision performance benchmarking via System.Diagnostics.Stopwatch, and asynchronous web requests via System.Net.Http.HttpClient.
// Author: Milan Bhadarka

using System;
using System.Diagnostics;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CSharpDemo.BaseLibrary;

/// <summary>
/// Provides demonstrations of regular expression validation, execution profiling, and HTTP networking in .NET.
/// </summary>
public class BaseLibraryDemo
{
    /// <summary>
    /// Executes sequential demonstrations for Regex pattern matching, Stopwatch profiling, and HttpClient HTTP requests.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method13()
    /// Process Logic:
    /// 1. Validate sample email addresses using regular expression pattern.
    /// 2. Profile a 10-million iteration mathematical loop using Stopwatch to benchmark CPU time.
    /// 3. Execute an asynchronous GET request to a public REST endpoint using HttpClient.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine(" .NET BASE CLASS LIBRARY DEMO ");

        // 1. Regular Expression (Regex) Validation
        Console.WriteLine("\n 1. Regex (Validating Inputs) ");
        string[] emailsToTest = { "milan.bhadarka@company.com", "invalid-email-at-domain.com", "admin@system.org" };
        string emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

        foreach (string email in emailsToTest)
        {
            bool isValid = Regex.IsMatch(email, emailPattern);
            Console.WriteLine($"Is '{email}' valid? : {isValid}");
        }

        // 2. High-precision benchmarking using Stopwatch
        Console.WriteLine("\n 2. Stopwatch (Benchmarking Performance) ");
        Stopwatch timer = new Stopwatch();

        Console.WriteLine("Starting a heavy loop...");
        timer.Start();

        // Perform calculation to simulate compute-bound workload
        double result = 0;
        for (int i = 0; i < 10000000; i++)
        {
            result += Math.Sqrt(i);
        }

        timer.Stop();
        Console.WriteLine($"Finished! That heavy loop took exactly {timer.ElapsedMilliseconds} ms.");

        // 3. Remote network request using HttpClient
        Console.WriteLine("\n 3. HttpClient (Making an API Call) ");
        RunHttpDemoAsync().GetAwaiter().GetResult();

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }

    /// <summary>
    /// Performs an asynchronous HTTP GET request to retrieve a JSON payload from an external REST service.
    /// </summary>
    /// <remarks>
    /// Called from: BaseLibraryDemo.Run()
    /// Best Practice: In production microservices, inject HttpClient via IHttpClientFactory to prevent socket exhaustion.
    /// </remarks>
    /// <returns>A task representing the asynchronous network operation.</returns>
    private async Task RunHttpDemoAsync()
    {
        Console.WriteLine("Fetching a random joke from the internet...");

        using (HttpClient client = new HttpClient())
        {
            try
            {
                string responseData = await client.GetStringAsync("https://official-joke-api.appspot.com/random_joke");
                Console.WriteLine("Response received!");
                Console.WriteLine(responseData);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"API Call Failed: {ex.Message}");
            }
        }
    }
}
