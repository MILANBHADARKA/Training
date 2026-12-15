// Module Name: ConnectionDemo
// Purpose: Demonstrates connection lifecycle and factory patterns in ServiceStack.OrmLite.
// Description: Illustrates thread-safe OrmLiteConnectionFactory initialization, IDbConnection opening, server metadata querying (VERSION, NOW), and proper disposal via 'using'.
// Author: Milan Bhadarka

using System;
using System.Data;
using ServiceStack.OrmLite;

namespace CSharpDemo.ORM;

/// <summary>
/// Provides demonstrations of connection establishment and server probing via ORMLite.
/// </summary>
public class ConnectionDemo
{

    public static void Run()
    {
        Console.WriteLine("\n 01 - CONNECTION SETUP & LIFECYCLE DEMO ");

        Console.WriteLine("In ServiceStack.OrmLite, connection management follows best practices:");
        Console.WriteLine("1. `OrmLiteConnectionFactory` is a thread-safe singleton (create once per app).");
        Console.WriteLine("2. `factory.Open()` returns a standard ADO.NET `IDbConnection`.");
        Console.WriteLine("3. Always wrap the connection in a `using` block to return it to the pool.\n");

        Console.WriteLine($"Using connection string: {OrmConfig.DbConnString}");

        try
        {
            using (IDbConnection db = OrmConfig.OpenDb())
            {
                Console.WriteLine($" -> Connection State  : {db.State}");
                Console.WriteLine($" -> Database Name     : {db.Database}");

                // Query live MySQL server version string
                var mysqlVersion = db.Scalar<string>("SELECT VERSION();");
                Console.WriteLine($" -> MySQL Server Ver  : {mysqlVersion}");

                // Query live MySQL server current timestamp
                var now = db.Scalar<DateTime>("SELECT NOW();");
                Console.WriteLine($" -> Server Timestamp  : {now:yyyy-MM-dd HH:mm:ss}");

                Console.WriteLine("\n[SUCCESS] Successfully opened, tested, and will dispose MySQL connection!");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[ERROR] Connection failed: {ex.Message}");
            Console.WriteLine("Verify your local MySQL server is running on port 3306 with root:root credentials.");
        }
    }
}
