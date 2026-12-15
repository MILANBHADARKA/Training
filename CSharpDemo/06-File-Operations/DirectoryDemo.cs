// Module Name: DirectoryDemo
// Purpose: Demonstrates filesystem folder management using System.IO.Directory and DirectoryInfo.
// Description: Illustrates directory creation, verification, inspection, subdirectory listing, renaming, moving, and recursive deletion.
// Author: Milan Bhadarka

using System;
using System.IO;

namespace CSharpDemo.FileDirectory;

/// <summary>
/// Provides demonstrations of directory manipulation, navigation, and inspection in .NET.
/// </summary>
public class DirectoryDemo
{
    /// <summary>
    /// Executes sequential demonstrations of directory lifecycle operations.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method8()
    /// Process Logic:
    /// 1. Clean up residual demonstration folders from previous executions.
    /// 2. Create primary directory and verify existence.
    /// 3. Inspect directory metadata using DirectoryInfo.
    /// 4. Create secondary directory and enumerate subdirectories.
    /// 5. Demonstrate directory renaming and directory relocation via Directory.Move.
    /// 6. Clean up demo directories via Directory.Delete.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine("DIRECTORY OPERATIONS DEMO");

        string basePath = "FileDemo";
        string articlesPath = Path.Combine(basePath, "Articles");
        string archivePath = Path.Combine(basePath, "Archive");

        // Ensure clean execution environment
        CleanupDemoDirectories(basePath);

        // 1. Create directory
        Directory.CreateDirectory(articlesPath);
        Console.WriteLine("\n1. Directory created:");
        Console.WriteLine(articlesPath);

        // 2. Check existence
        bool exists = Directory.Exists(articlesPath);
        Console.WriteLine("\n2. Directory exists:");
        Console.WriteLine(exists);

        // 3. Inspect directory metadata
        Console.WriteLine("\n3. Directory information:");
        DirectoryInfo directoryInfo = new DirectoryInfo(articlesPath);
        Console.WriteLine($"Name : {directoryInfo.Name}");
        Console.WriteLine($"Path : {directoryInfo.FullName}");

        // 4. Create target archive folder
        Directory.CreateDirectory(archivePath);
        Console.WriteLine("\n4. Archive directory created.");

        // 5. Enumerate subdirectories
        string[] directories = Directory.GetDirectories(basePath);
        Console.WriteLine("\n5. Directories inside FileDemo:");
        foreach (string directory in directories)
        {
            Console.WriteLine(directory);
        }

        // 6. Rename directory
        string renamedPath = Path.Combine(basePath, "KnowledgeBase");
        Directory.Move(articlesPath, renamedPath);
        Console.WriteLine("\n6. Directory renamed:");
        Console.WriteLine(renamedPath);

        // 7. Move directory into subfolder
        string finalPath = Path.Combine(archivePath, "KnowledgeBase");
        Directory.Move(renamedPath, finalPath);
        Console.WriteLine("\n7. Directory moved:");
        Console.WriteLine(finalPath);
        Console.WriteLine($"Exists: {Directory.Exists(finalPath)}");

        // 8. Delete directory
        Directory.Delete(finalPath);
        Console.WriteLine("\n8. Directory deleted.");
        Console.WriteLine($"Exists: {Directory.Exists(finalPath)}");

        // 9. Remove parent demo directories
        Directory.Delete(archivePath);
        Directory.Delete(basePath);
        Console.WriteLine("\n9. Demo directories cleaned up.");

        Console.WriteLine("Directory methods covered:");
        Console.WriteLine("Directory.CreateDirectory()");
        Console.WriteLine("Directory.Exists()");
        Console.WriteLine("Directory.GetDirectories()");
        Console.WriteLine("Directory.Move()");
        Console.WriteLine("Directory.Delete()");
        Console.WriteLine("DirectoryInfo");

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }

    /// <summary>
    /// Removes directories created by previous executions to prevent path collision errors.
    /// </summary>
    /// <remarks>
    /// Called from: DirectoryDemo.Run()
    /// </remarks>
    /// <param name="path">Base path to evaluate and recursively delete if present.</param>
    private void CleanupDemoDirectories(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
