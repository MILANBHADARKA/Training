// Module Name: PathDemo
// Purpose: Demonstrates cross-platform file and directory path manipulations using System.IO.Path.
// Description: Illustrates Path.Combine, extracting file names, directory names, extensions, swapping extensions, resolving full absolute paths, and operating with system temporary directories.
// Author: Milan Bhadarka

using System;
using System.IO;

namespace CSharpDemo.FileDirectory;

/// <summary>
/// Provides demonstrations of static path string parsing and resolution using <see cref="System.IO.Path"/>.
/// </summary>
public class PathDemo
{
    /// <summary>
    /// Executes sequential demonstrations of path concatenation, extension alteration, and filesystem resolution.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// Process Logic:
    /// 1. Combine directory and file components using Path.Combine.
    /// 2. Extract constituent segments: file name, directory name, extension, and base name.
    /// 3. Change file extension to .json.
    /// 4. Resolve absolute machine path via Path.GetFullPath.
    /// 5. Query OS temporary folder and create/delete a temporary file.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine("PATH DEMO");

        string directory = "Data";
        string fileName = "article.txt";

        // 1. Cross-platform path combination
        string combinedPath = Path.Combine(directory, fileName);
        Console.WriteLine("\n1. Path.Combine():");
        Console.WriteLine(combinedPath);

        // 2. Extract file name and extension
        Console.WriteLine("\n2. GetFileName():");
        Console.WriteLine(Path.GetFileName(combinedPath));

        // 3. Extract parent directory path
        Console.WriteLine("\n3. GetDirectoryName():");
        Console.WriteLine(Path.GetDirectoryName(combinedPath));

        // 4. Extract file extension
        Console.WriteLine("\n4. GetExtension():");
        Console.WriteLine(Path.GetExtension(combinedPath));

        // 5. Extract file name without extension
        Console.WriteLine("\n5. GetFileNameWithoutExtension():");
        Console.WriteLine(Path.GetFileNameWithoutExtension(combinedPath));

        // 6. Change extension dynamically
        string changedExtension = Path.ChangeExtension(combinedPath, ".json");
        Console.WriteLine("\n6. ChangeExtension():");
        Console.WriteLine(changedExtension);

        // 7. Resolve full absolute filesystem path
        Console.WriteLine("\n7. GetFullPath():");
        Console.WriteLine(Path.GetFullPath(combinedPath));

        // 8. Query operating system temporary directory
        Console.WriteLine("\n8. GetTempPath():");
        Console.WriteLine(Path.GetTempPath());

        // 9. Generate and safely remove unique temporary file
        Console.WriteLine("\n9. GetTempFileName():");
        string tempFile = Path.GetTempFileName();
        Console.WriteLine(tempFile);

        // Clean up temporary file created by the OS API
        File.Delete(tempFile);

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }
}
