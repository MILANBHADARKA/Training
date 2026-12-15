// Module Name: CrudDemo
// Purpose: Demonstrates native ADO.NET CRUD database operations with MySQL.
// Description: Illustrates MySqlConnection connection management, parameterized MySqlCommand to prevent SQL injection, and MySqlDataReader row iteration.
// Author: Milan Bhadarka

using System;
using MySql.Data.MySqlClient;

namespace CSharpDemo.DatabaseCRUD;

/// <summary>
/// Provides demonstrations of direct ADO.NET database operations (Create, Read, Update, Delete) against MySQL.
/// </summary>
public class CrudDemo
{
    /// <summary>
    /// Connection string targeting the local MySQL instance and dedicated demo database.
    /// </summary>
    private readonly string _dbConnString = "Server=localhost;Database=temp_db;Uid=root;Pwd=root;";

    /// <summary>
    /// Executes sequential demonstrations of table initialization, parameterized insertion, data reader iteration, record updating, and deletion.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method19()
    /// Process Logic:
    /// 1. Open persistent MySqlConnection.
    /// 2. Ensure target table schema exists.
    /// 3. Execute INSERT commands using parameterized inputs.
    /// 4. Execute SELECT query and stream results via MySqlDataReader.
    /// 5. Execute UPDATE command to modify existing row values.
    /// 6. Execute DELETE command by primary key and verify table contents.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine(" DATABASE CRUD (MYSQL) DEMO ");

        try
        {
            using (var connection = new MySqlConnection(_dbConnString))
            {
                connection.Open();
                Console.WriteLine("MySQL Database Connection Opened!");

                // Ensure target table exists
                SetupDatabase(connection);

                // C - CREATE
                Console.WriteLine("\n[C] CREATE: Inserting records...");
                InsertRecord(connection, "Milan", "Backend Dev");
                InsertRecord(connection, "Raj", "Frontend Dev");

                // R - READ
                Console.WriteLine("\n[R] READ: Fetching all records...");
                ReadRecords(connection);

                // U - UPDATE
                Console.WriteLine("\n[U] UPDATE: Changing Raj's role to Fullstack...");
                UpdateRecord(connection, 2, "Fullstack Dev");

                Console.WriteLine("Reading records after update:");
                ReadRecords(connection);

                // D - DELETE
                Console.WriteLine("\n[D] DELETE: Removing Milan (ID 1) from the database...");
                DeleteRecord(connection, 1);

                Console.WriteLine("Reading records after delete:");
                ReadRecords(connection);
            }
        }
        catch (MySqlException ex)
        {
            Console.WriteLine("\n[ERROR] MySQL Exception Caught!");
            Console.WriteLine($"Error Details: {ex.Message}");
        }

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }

    /// <summary>
    /// Creates the demonstration Employees table in the active MySQL database if not already present.
    /// </summary>
    /// <remarks>
    /// Called from: CrudDemo.Run()
    /// </remarks>
    /// <param name="conn">Active MySQL database connection.</param>
    private void SetupDatabase(MySqlConnection conn)
    {
        string createTableQuery = @"CREATE TABLE IF NOT EXISTS Employees (
                                        Id INT AUTO_INCREMENT PRIMARY KEY,
                                        Name VARCHAR(100) NOT NULL,
                                        Role VARCHAR(100) NOT NULL
                                    );";
        using (var cmd = new MySqlCommand(createTableQuery, conn))
        {
            cmd.ExecuteNonQuery();
        }
    }

    /// <summary>
    /// Inserts a new employee record using parameterized SQL to prevent SQL injection vulnerabilities.
    /// </summary>
    /// <remarks>
    /// Called from: CrudDemo.Run()
    /// Security Insight: User-supplied parameters are mapped to @n and @r rather than string concatenated.
    /// </remarks>
    /// <param name="conn">Active MySQL database connection.</param>
    /// <param name="name">Employee full name.</param>
    /// <param name="role">Designation or job title.</param>
    private void InsertRecord(MySqlConnection conn, string name, string role)
    {
        string query = "INSERT INTO Employees (Name, Role) VALUES (@n, @r)";

        using (var cmd = new MySqlCommand(query, conn))
        {
            cmd.Parameters.AddWithValue("@n", name);
            cmd.Parameters.AddWithValue("@r", role);

            cmd.ExecuteNonQuery();
            Console.WriteLine($" -> Inserted: {name}");
        }
    }

    /// <summary>
    /// Streams all rows from the Employees table using a forward-only, read-only data reader.
    /// </summary>
    /// <remarks>
    /// Called from: CrudDemo.Run()
    /// Process Logic:
    /// 1. Execute query via ExecuteReader().
    /// 2. Iterate row by row via reader.Read() without loading entire table into memory.
    /// </remarks>
    /// <param name="conn">Active MySQL database connection.</param>
    private void ReadRecords(MySqlConnection conn)
    {
        string query = "SELECT Id, Name, Role FROM Employees";

        using (var cmd = new MySqlCommand(query, conn))
        using (var reader = cmd.ExecuteReader())
        {
            while (reader.Read())
            {
                int id = Convert.ToInt32(reader["Id"]);
                string name = reader["Name"]?.ToString() ?? string.Empty;
                string role = reader["Role"]?.ToString() ?? string.Empty;

                Console.WriteLine($" -> [{id}] {name} - {role}");
            }
        }
    }

    /// <summary>
    /// Updates the job role for an employee identified by primary key ID.
    /// </summary>
    /// <remarks>
    /// Called from: CrudDemo.Run()
    /// </remarks>
    /// <param name="conn">Active MySQL database connection.</param>
    /// <param name="id">Primary key identifier of the employee.</param>
    /// <param name="newRole">Updated job title.</param>
    private void UpdateRecord(MySqlConnection conn, int id, string newRole)
    {
        string query = "UPDATE Employees SET Role = @r WHERE Id = @id";

        using (var cmd = new MySqlCommand(query, conn))
        {
            cmd.Parameters.AddWithValue("@r", newRole);
            cmd.Parameters.AddWithValue("@id", id);

            int rowsAffected = cmd.ExecuteNonQuery();
            Console.WriteLine($" -> Rows updated: {rowsAffected}");
        }
    }

    /// <summary>
    /// Deletes an employee record matching the specified primary key ID.
    /// </summary>
    /// <remarks>
    /// Called from: CrudDemo.Run()
    /// </remarks>
    /// <param name="conn">Active MySQL database connection.</param>
    /// <param name="id">Primary key identifier of the employee to remove.</param>
    private void DeleteRecord(MySqlConnection conn, int id)
    {
        string query = "DELETE FROM Employees WHERE Id = @id";

        using (var cmd = new MySqlCommand(query, conn))
        {
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }
    }
}
