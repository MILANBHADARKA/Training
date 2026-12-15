// Module Name: FileSystemInDepthDemo
// Purpose: Demonstrates high-performance streamed file I/O operations using StreamWriter, StreamReader, and FileInfo.
// Description: Illustrates buffered sequential disk writes, low-memory line-by-line reading for large datasets, file metadata inspection via FileInfo, and disk cleanup.
// Author: Milan Bhadarka

using System;
using System.IO;

namespace CSharpDemo.FileSystemInDepth;

/// <summary>
/// Provides demonstrations of stream-based file input/output and filesystem metadata examination.
/// </summary>
public class FileSystemInDepthDemo
{
    /// <summary>
    /// Executes sequential demonstrations of stream writing, buffered reading, and file property inspection.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method11()
    /// Process Logic:
    /// 1. Initialize temporary directory structure.
    /// 2. Stream 100 log entries directly to disk via StreamWriter without buffering entire file in memory.
    /// 3. Read top 5 lines sequentially using StreamReader.ReadLine() to demonstrate memory-efficient consumption.
    /// 4. Inspect file metadata (size, creation timestamp, directory path) via FileInfo.
    /// 5. Prompt for interactive cleanup of temporary files.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine(" FILE SYSTEM (IN DEPTH) DEMO ");

        string directoryPath = Path.Combine(Environment.CurrentDirectory, "TempFiles");
        string filePath = Path.Combine(directoryPath, "SystemLogs.txt");

        // Ensure target directory exists before writing
        if (!Directory.Exists(directoryPath))
        {
            Directory.CreateDirectory(directoryPath);
        }

        // 1. StreamWriter for efficient sequential writing
        Console.WriteLine("\n 1. StreamWriter (Writing large data efficiently) ");
        using (StreamWriter writer = new StreamWriter(filePath, append: false))
        {
            Console.WriteLine("Generating 100 log entries...");
            for (int i = 1; i <= 100; i++)
            {
                writer.WriteLine($"[LOG {DateTime.Now:HH:mm:ss}] - Process {i} completed successfully.");
            }
        }
        Console.WriteLine($"Logs written to: {filePath}");

        // 2. StreamReader for buffered line-by-line reading
        Console.WriteLine("\n 2. StreamReader (Reading large files safely) ");
        Console.WriteLine("Reading the first 5 lines of the file...");
        using (StreamReader reader = new StreamReader(filePath))
        {
            string? line;
            int lineCount = 0;

            // ReadLine reads one row at a time, preventing memory spikes on large files
            while ((line = reader.ReadLine()) != null && lineCount < 5)
            {
                Console.WriteLine(line);
                lineCount++;
            }
        }

        // 3. FileInfo for metadata inspection
        Console.WriteLine("\n 3. FileInfo (Getting file metadata) ");
        FileInfo fInfo = new FileInfo(filePath);

        if (fInfo.Exists)
        {
            Console.WriteLine($"File Name  : {fInfo.Name}");
            Console.WriteLine($"Extension  : {fInfo.Extension}");
            Console.WriteLine($"Size       : {fInfo.Length} bytes");
            Console.WriteLine($"Created On : {fInfo.CreationTime}");
            Console.WriteLine($"Directory  : {fInfo.DirectoryName}");
        }

        // 4. Temporary workspace cleanup
        Console.WriteLine("\n 4. Clean Up ");
        Console.Write("Do you want to delete the temp folder and file? (y/n): ");
        string? choice = Console.ReadLine();
        if (choice?.ToLower() == "y")
        {
            Directory.Delete(directoryPath, recursive: true);
            Console.WriteLine("Temp files deleted!");
        }

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }
}
