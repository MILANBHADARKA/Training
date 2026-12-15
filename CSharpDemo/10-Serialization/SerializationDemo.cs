// Module Name: SerializationDemo
// Purpose: Demonstrates JSON and XML object serialization and deserialization in .NET.
// Description: Covers System.Text.Json (indented formatting, type-safe deserialization) and System.Xml.Serialization (XmlSerializer with StringWriter/StringReader streams).
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Xml.Serialization;

namespace CSharpDemo.Serialization;

/// <summary>
/// Data contract model representing a curriculum module for serialization testing.
/// </summary>
public class ProjectModule
{
    /// <summary>
    /// Unique identifier for the training module.
    /// <para>For Example: 101</para>
    /// </summary>
    public int ModuleId { get; set; }

    /// <summary>
    /// Descriptive title of the module.
    /// <para>For Example: "C# Advanced"</para>
    /// </summary>
    public string ModuleName { get; set; } = string.Empty;

    /// <summary>
    /// Status indicating whether the module is actively offered.
    /// <para>For Example: true</para>
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Collection of topic names covered under this module.
    /// </summary>
    public List<string> Topics { get; set; } = new();
}

/// <summary>
/// Demonstrates bidirectional object-to-text transformation across JSON and XML formats.
/// </summary>
public class SerializationDemo
{
    /// <summary>
    /// Executes sequential demonstrations of JSON serialization/deserialization and XML serialization/deserialization.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method12()
    /// Process Logic:
    /// 1. Initialize sample ProjectModule instance.
    /// 2. Serialize object to formatted JSON using System.Text.Json.
    /// 3. Deserialize JSON string payload back into strongly-typed instance.
    /// 4. Serialize object to XML using XmlSerializer with StringWriter stream.
    /// 5. Deserialize XML text back into instance via StringReader.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine(" SERIALIZATION (JSON & XML) DEMO ");

        ProjectModule myModule = new ProjectModule
        {
            ModuleId = 101,
            ModuleName = "C# Advanced",
            IsActive = true,
            Topics = new List<string> { "Generics", "File System", "Serialization" }
        };

        // 1. JSON Serialization (Object -> JSON String)
        Console.WriteLine("\n 1. JSON Serialization (Object -> JSON String) ");
        JsonSerializerOptions options = new JsonSerializerOptions { WriteIndented = true };
        string jsonResult = JsonSerializer.Serialize(myModule, options);

        Console.WriteLine(" Generated JSON");
        Console.WriteLine(jsonResult);

        // 2. JSON Deserialization (JSON String -> Object)
        Console.WriteLine("\n 2. JSON Deserialization (JSON String -> Object) ");
        string incomingJson = @"{ ""ModuleId"": 202, ""ModuleName"": ""SQL Basics"", ""IsActive"": false, ""Topics"": [""DDL""] }";
        ProjectModule? restoredFromJson = JsonSerializer.Deserialize<ProjectModule>(incomingJson);

        if (restoredFromJson != null)
        {
            Console.WriteLine($"Restored Object: ID={restoredFromJson.ModuleId}, Name={restoredFromJson.ModuleName}");
        }

        // 3. XML Serialization (Object -> XML String)
        Console.WriteLine("\n 3. XML Serialization (Object -> XML String) ");
        XmlSerializer xmlSerializer = new XmlSerializer(typeof(ProjectModule));
        string xmlResult;

        using (StringWriter stringWriter = new StringWriter())
        {
            xmlSerializer.Serialize(stringWriter, myModule);
            xmlResult = stringWriter.ToString();
        }

        Console.WriteLine(" Generated XML ");
        Console.WriteLine(xmlResult);

        // 4. XML Deserialization (XML String -> Object)
        Console.WriteLine("\n 4. XML Deserialization (XML String -> Object) ");
        ProjectModule? restoredFromXml;

        using (StringReader stringReader = new StringReader(xmlResult))
        {
            restoredFromXml = xmlSerializer.Deserialize(stringReader) as ProjectModule;
        }

        if (restoredFromXml != null)
        {
            Console.WriteLine($"Restored XML Object: ID={restoredFromXml.ModuleId}, Name={restoredFromXml.ModuleName}");
        }

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }
}
