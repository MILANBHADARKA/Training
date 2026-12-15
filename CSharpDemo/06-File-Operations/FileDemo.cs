// Module Name: FileDemo
// Purpose: Demonstrates filesystem file operations using System.IO.File and FileInfo.
// Description: Illustrates file creation, reading text, appending content, existence checks, metadata extraction via FileInfo, copying, moving, and deletion.
// Author: Milan Bhadarka

using System;
using System.IO;

namespace CSharpDemo.FileDirectory;

/// <summary>
/// Provides demonstrations of static and instance file operations in .NET.
/// </summary>
public class FileDemo
{
    /// <summary>
    /// Executes sequential demonstrations of file reading, writing, moving, copying, and metadata retrieval.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method8()
    /// Process Logic:
    /// 1. Initialize clean working directory.
    /// 2. Write initial text payload and read it back via File.ReadAllText.
    /// 3. Append text content to existing file.
    /// 4. Inspect file metadata (name, full path, extension, length) with FileInfo.
    /// 5. Demonstrate file copying, renaming, relocating to subdirectories, and final deletion.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine("FILE OPERATIONS DEMO");

        string directoryPath = "FileDemo";
        string filePath = Path.Combine(directoryPath, "article.txt");
        string renamedPath = Path.Combine(directoryPath, "article-renamed.txt");
        string copiedPath = Path.Combine(directoryPath, "article-copy.txt");
        string movedDirectory = Path.Combine(directoryPath, "MovedFiles");
        string movedPath = Path.Combine(movedDirectory, "article-renamed.txt");

        // Ensure clean initial state
        CleanupDemoDirectory(directoryPath);
        Directory.CreateDirectory(directoryPath);

        // 1. Write file
        File.WriteAllText(filePath, "Introduction to C#");
        Console.WriteLine("\n1. File created and written.");

        // 2. Read file
        string content = File.ReadAllText(filePath);
        Console.WriteLine("\n2. File content:");
        Console.WriteLine(content);

        // 3. Append content
        File.AppendAllText(filePath, "\nLearning .NET");
        Console.WriteLine("\n3. Content appended:");
        Console.WriteLine(File.ReadAllText(filePath));

        // 4. Check existence
        Console.WriteLine("\n4. File exists:");
        Console.WriteLine(File.Exists(filePath));

        // 5. Inspect file metadata
        FileInfo fileInfo = new FileInfo(filePath);
        Console.WriteLine("\n5. File information:");
        Console.WriteLine($"Name      : {fileInfo.Name}");
        Console.WriteLine($"Full Path : {fileInfo.FullName}");
        Console.WriteLine($"Extension : {fileInfo.Extension}");
        Console.WriteLine($"Size      : {fileInfo.Length} bytes");

        // 6. Copy file
        File.Copy(filePath, copiedPath);
        Console.WriteLine("\n6. File copied.");
        Console.WriteLine($"Copy exists: {File.Exists(copiedPath)}");

        // 7. Rename file
        File.Move(filePath, renamedPath);
        Console.WriteLine("\n7. File renamed.");
        Console.WriteLine($"Renamed file exists: {File.Exists(renamedPath)}");

        // 8. Relocate file to another directory
        Directory.CreateDirectory(movedDirectory);
        File.Move(renamedPath, movedPath);
        Console.WriteLine("\n8. File moved.");
        Console.WriteLine($"Moved file exists: {File.Exists(movedPath)}");

        // 9. Read moved file
        Console.WriteLine("\n9. Reading moved file:");
        Console.WriteLine(File.ReadAllText(movedPath));

        // 10. Delete copied file
        File.Delete(copiedPath);
        Console.WriteLine("\n10. Copy deleted.");
        Console.WriteLine($"Copy exists: {File.Exists(copiedPath)}");

        // 11. Delete moved file
        File.Delete(movedPath);
        Console.WriteLine("\n11. Moved file deleted.");
        Console.WriteLine($"File exists: {File.Exists(movedPath)}");

        // 12. Cleanup demo directory
        Directory.Delete(directoryPath, recursive: true);
        Console.WriteLine("\n12. Demo directory cleaned up.");

        Console.WriteLine("File methods covered:");
        Console.WriteLine("File.WriteAllText()");
        Console.WriteLine("File.ReadAllText()");
        Console.WriteLine("File.AppendAllText()");
        Console.WriteLine("File.Exists()");
        Console.WriteLine("File.Copy()");
        Console.WriteLine("File.Move()");
        Console.WriteLine("File.Delete()");
        Console.WriteLine("FileInfo");

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }

    /// <summary>
    /// Removes the demo directory if it already exists to guarantee reproducible test runs.
    /// </summary>
    /// <remarks>
    /// Called from: FileDemo.Run()
    /// </remarks>
    /// <param name="path">Target directory to recursively remove if present.</param>
    private void CleanupDemoDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
