// Module Name: AccessSpecifiersDemo
// Purpose: Demonstrates C# access modifiers and member visibility scopes.
// Description: Illustrates accessibility levels (public, private, protected, internal, protected internal, private protected) across parent, derived, and unrelated classes within the same assembly.
// Author: Milan Bhadarka

using System;

namespace CSharpDemo.ScopeAndAccessibility;

/// <summary>
/// Demonstrates the definition and visibility of various C# access specifiers.
/// </summary>
public class AccessSpecifiersDemo
{
    /// <summary>
    /// Accessible anywhere from the same assembly or referencing assemblies.
    /// <para>For Example: "public"</para>
    /// </summary>
    public string PublicV = "public";

    /// <summary>
    /// Accessible strictly within this class only.
    /// </summary>
    private string PrivateV = "private";

    /// <summary>
    /// Accessible within this class and by derived types.
    /// </summary>
    protected string ProtectedV = "protected";

    /// <summary>
    /// Accessible anywhere within the current assembly, but not external assemblies.
    /// </summary>
    internal string InternalV = "internal";

    /// <summary>
    /// Accessible within the current assembly or by derived types in other assemblies.
    /// </summary>
    protected internal string ProtectedInternalV = "protected internal";

    /// <summary>
    /// Accessible by derived types strictly within the containing assembly.
    /// </summary>
    private protected string PrivateProtectedV = "private protected";

    /// <summary>
    /// Executes the demonstration of access levels inside the declaring class and triggers derived and external class tests.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method1()
    /// Process Logic:
    /// 1. Output all accessibility variables directly from the declaring class.
    /// 2. Instantiate and invoke DerivedClassDemo to verify inheritance visibility.
    /// 3. Instantiate and invoke OtherClassDemo to verify unrelated class visibility.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine("SCOPE AND ACCESSIBILITY DEMO");

        Console.WriteLine("\nInside the parent class:");
        Console.WriteLine(PublicV);
        Console.WriteLine(PrivateV);
        Console.WriteLine(ProtectedV);
        Console.WriteLine(InternalV);
        Console.WriteLine(ProtectedInternalV);
        Console.WriteLine(PrivateProtectedV);

        DerivedClassDemo derivedDemo = new DerivedClassDemo();
        derivedDemo.PrintAccessibleValues();

        OtherClassDemo otherDemo = new OtherClassDemo();
        otherDemo.PrintAccessibleValues();

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }
}

/// <summary>
/// Derived class demonstrating which parent members remain accessible via inheritance in the same assembly.
/// </summary>
public class DerivedClassDemo : AccessSpecifiersDemo
{
    /// <summary>
    /// Outputs member variables inherited from AccessSpecifiersDemo.
    /// </summary>
    /// <remarks>
    /// Called from: AccessSpecifiersDemo.Run()
    /// Process Logic:
    /// 1. Print PublicV, ProtectedV, InternalV, ProtectedInternalV, and PrivateProtectedV.
    /// 2. Exclude PrivateV because private members cannot be accessed in derived classes.
    /// </remarks>
    public void PrintAccessibleValues()
    {
        Console.WriteLine("\nInside a derived class in the same assembly:");
        Console.WriteLine(PublicV);
        // Note: PrivateV is not accessible in derived classes.
        Console.WriteLine(ProtectedV);
        Console.WriteLine(InternalV);
        Console.WriteLine(ProtectedInternalV);
        Console.WriteLine(PrivateProtectedV);
    }
}

/// <summary>
/// Unrelated class demonstrating member accessibility through an instance reference in the same assembly.
/// </summary>
public class OtherClassDemo
{
    /// <summary>
    /// Instantiates AccessSpecifiersDemo and outputs all externally accessible members.
    /// </summary>
    /// <remarks>
    /// Called from: AccessSpecifiersDemo.Run()
    /// Process Logic:
    /// 1. Create a new instance of AccessSpecifiersDemo.
    /// 2. Print PublicV, InternalV, and ProtectedInternalV.
    /// 3. Exclude PrivateV, ProtectedV, and PrivateProtectedV as they require direct derivation or declaration.
    /// </remarks>
    public void PrintAccessibleValues()
    {
        AccessSpecifiersDemo demo = new AccessSpecifiersDemo();

        Console.WriteLine("\nInside an unrelated class in the same assembly:");
        Console.WriteLine(demo.PublicV);
        // Note: PrivateV, ProtectedV, and PrivateProtectedV are inaccessible from unrelated classes.
        Console.WriteLine(demo.InternalV);
        Console.WriteLine(demo.ProtectedInternalV);
    }
}
