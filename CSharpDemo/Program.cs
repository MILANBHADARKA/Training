// Module Name: Program
// Purpose: Main entry point and interactive console navigation menu for the C# training demo project.
// Description: Renders the primary console menu allowing interactive dispatch into all individual topic demonstration classes.
// Author: Milan Bhadarka

using System;
using CSharpDemo.BaseLibrary;
using CSharpDemo.DatabaseCRUD;
using CSharpDemo.DataTableDemo;
using CSharpDemo.DateMathString;
using CSharpDemo.DynamicType;
using CSharpDemo.Enums;
using CSharpDemo.ExtensionMethods;
using CSharpDemo.FileDirectory;
using CSharpDemo.FileSystemInDepth;
using CSharpDemo.Generics;
using CSharpDemo.LambdaExpressions;
using CSharpDemo.LINQ;
using CSharpDemo.NamespaceAndLibraries;
using CSharpDemo.ORM;
using CSharpDemo.ScopeAndAccessibility;
using CSharpDemo.Serialization;
using CSharpDemo.Types;

/// <summary>
/// Application bootstrapper and console dispatch coordinator.
/// </summary>
public class Program
{
    /// <summary>
    /// Application main entry point executing the menu display loop.
    /// </summary>
    /// <remarks>
    /// Called from: CLR Runtime Host on application startup.
    /// Process Logic:
    /// 1. Display list of numbered curriculum modules.
    /// 2. Read user choice from console input.
    /// 3. Dispatch execution to matching method via switch statement.
    /// 4. Repeat until option 0 (Exit) is selected.
    /// </remarks>
    public static void Main()
    {
        while (true)
        {
            Console.WriteLine("1 Scope And Accessibility");
            Console.WriteLine("2 Namespace And Libraries");
            Console.WriteLine("3 Enumerations");
            Console.WriteLine("4 DataTable");
            Console.WriteLine("5 Date");
            Console.WriteLine("6 Math");
            Console.WriteLine("7 String");
            Console.WriteLine("8 File Operations");
            Console.WriteLine("9 Types and Interfaces");
            Console.WriteLine("10 Generics");
            Console.WriteLine("11 File System (In Depth)");
            Console.WriteLine("12 Serialization (JSON/XML)");
            Console.WriteLine("13 Base Library (.NET Core)");
            Console.WriteLine("14 Lambda Expressions");
            Console.WriteLine("15 Extension Methods");
            Console.WriteLine("16 LINQ Queries");
            Console.WriteLine("17 ORM Tools (ORMLite)");
            Console.WriteLine("18 Dynamic Type");
            Console.WriteLine("19 Database with C# (CRUD)");
            Console.WriteLine("0 Exit");

            Console.Write("Select Module: ");
            string? choice = Console.ReadLine();

            switch (choice)
            {
                case "1":
                    Method1();
                    break;
                case "2":
                    Method2();
                    break;
                case "3":
                    Method3();
                    break;
                case "4":
                    Method4();
                    break;
                case "5":
                    Method5();
                    break;
                case "6":
                    Method6();
                    break;
                case "7":
                    Method7();
                    break;
                case "8":
                    Method8();
                    break;
                case "9":
                    Method9();
                    break;
                case "10":
                    Method10();
                    break;
                case "11":
                    Method11();
                    break;
                case "12":
                    Method12();
                    break;
                case "13":
                    Method13();
                    break;
                case "14":
                    Method14();
                    break;
                case "15":
                    Method15();
                    break;
                case "16":
                    Method16();
                    break;
                case "17":
                    Method17();
                    break;
                case "18":
                    Method18();
                    break;
                case "19":
                    Method19();
                    break;
                case "0":
                    return;
                default:
                    Console.WriteLine("Invalid choice.");
                    Console.WriteLine("Press any key to continue...");
                    Console.ReadKey(true);
                    break;
            }
        }
    }

    /// <summary>
    /// Executes the Scope and Accessibility demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method1()
    {
        AccessSpecifiersDemo demo = new AccessSpecifiersDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the Namespaces and Libraries demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method2()
    {
        NamespaceAndLibraryDemo demo = new NamespaceAndLibraryDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the Enumerations demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method3()
    {
        EnumsDemo demo = new EnumsDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the ADO.NET DataTable demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method4()
    {
        DataTableDemo demo = new DataTableDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the Date and Time demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method5()
    {
        DateTimeDemo demo = new DateTimeDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the System.Math demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method6()
    {
        MathDemo demo = new MathDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the String and StringBuilder demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method7()
    {
        StringDemo demo = new StringDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the File and Directory operations demonstrations.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method8()
    {
        FileDemo demo = new FileDemo();
        demo.Run();
        DirectoryDemo demo1 = new DirectoryDemo();
        demo1.Run();
    }

    /// <summary>
    /// Executes the Types, Interfaces, Abstract, and Sealed classes demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method9()
    {
        TypesDemo demo = new TypesDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the Generics classes, methods, and collections demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method10()
    {
        GenericsDemo demo = new GenericsDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the File System In Depth (StreamWriter, StreamReader, FileInfo) demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method11()
    {
        FileSystemInDepthDemo demo = new FileSystemInDepthDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the JSON and XML Serialization demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method12()
    {
        SerializationDemo demo = new SerializationDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the .NET Base Class Library (Regex, Stopwatch, HttpClient) demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method13()
    {
        BaseLibraryDemo demo = new BaseLibraryDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the Lambda Expressions and Action/Func delegates demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method14()
    {
        LambdaDemo demo = new LambdaDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the Extension Methods demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method15()
    {
        ExtensionDemo demo = new ExtensionDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the LINQ Queries on List and DataTable demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method16()
    {
        LinqDemo demo = new LinqDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the ServiceStack.OrmLite workshop demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method17()
    {
        OrmDemo demo = new OrmDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the Dynamic Type demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method18()
    {
        DynamicDemo demo = new DynamicDemo();
        demo.Run();
    }

    /// <summary>
    /// Executes the Native ADO.NET MySQL CRUD demonstration.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main()
    /// </remarks>
    public static void Method19()
    {
        CrudDemo demo = new CrudDemo();
        demo.Run();
    }
}
