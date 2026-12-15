// Module Name: TypesDemo
// Purpose: Demonstrates C# Object-Oriented Programming (OOP) type abstractions and polymorphism.
// Description: Illustrates interface contracts, abstract base classes, virtual method overrides, sealed security classes, and runtime type-pattern matching using 'is'.
// Author: Milan Bhadarka

using System;

namespace CSharpDemo.Types;

/// <summary>
/// Defines a contract for auditing and logging system events.
/// </summary>
public interface ILoggable
{
    /// <summary>
    /// Records an action performed by a user in the audit stream.
    /// </summary>
    /// <param name="action">Description of the activity performed.</param>
    void LogAction(string action);
}

/// <summary>
/// Defines an authorization contract to determine elevated operational privileges.
/// </summary>
public interface IPermission
{
    /// <summary>
    /// Evaluates whether the user possesses authorization to approve curriculum milestones.
    /// </summary>
    /// <returns><c>true</c> if authorized to approve progress; otherwise, <c>false</c>.</returns>
    bool CanApproveProgress();
}

/// <summary>
/// Serves as the abstract base class for all system account holders.
/// </summary>
public abstract class BaseUser : ILoggable
{
    /// <summary>
    /// Unique system identifier for the account holder.
    /// <para>For Example: 101</para>
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Full legal name of the user.
    /// <para>For Example: "Milan Bhadarka"</para>
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Initializes base user identity properties.
    /// </summary>
    /// <param name="id">Unique numeric identifier.</param>
    /// <param name="name">Full user name.</param>
    public BaseUser(int id, string name)
    {
        UserId = id;
        Name = name;
    }

    /// <summary>
    /// Resolves the role-specific portal dashboard landing route.
    /// </summary>
    /// <returns>A formatted URL string path.</returns>
    public abstract string GetDashboardUrl();

    /// <summary>
    /// Renders standard user identity details to the console. Can be overridden in derived classes.
    /// </summary>
    /// <remarks>
    /// Called from: Derived classes or polymorphism consumers.
    /// </remarks>
    public virtual void DisplayUserInfo()
    {
        Console.WriteLine($"User [{UserId}] : {Name}");
    }

    /// <summary>
    /// Outputs the logged user activity to the standard output.
    /// </summary>
    /// <remarks>
    /// Implementation of <see cref="ILoggable.LogAction(string)"/>.
    /// </remarks>
    /// <param name="action">The action string description to record.</param>
    public void LogAction(string action)
    {
        Console.WriteLine($"[LOG] User {Name} performed: {action}");
    }
}

/// <summary>
/// Represents a student enrolled in a specific training batch.
/// </summary>
public class Trainee : BaseUser
{
    /// <summary>
    /// Identifier for the cohort batch assignment.
    /// <para>For Example: 1</para>
    /// </summary>
    public int BatchId { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="Trainee"/> class.
    /// </summary>
    /// <param name="id">User ID.</param>
    /// <param name="name">Full name.</param>
    /// <param name="batchId">Enrolled batch identifier.</param>
    public Trainee(int id, string name, int batchId) : base(id, name)
    {
        BatchId = batchId;
    }

    /// <summary>
    /// Returns the trainee cohort-specific dashboard route.
    /// </summary>
    /// <returns>A trainee dashboard URL path.</returns>
    public override string GetDashboardUrl()
    {
        return $"/trainee/dashboard/{BatchId}";
    }

    /// <summary>
    /// Extends the base user display to include batch cohort metadata.
    /// </summary>
    public override void DisplayUserInfo()
    {
        base.DisplayUserInfo();
        Console.WriteLine($"Role: Trainee | Batch: {BatchId}");
    }
}

/// <summary>
/// Represents a system administrator with elevated privileges. Marked as sealed to prevent inheritance.
/// </summary>
public sealed class Admin : BaseUser, IPermission
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Admin"/> class.
    /// </summary>
    /// <param name="id">User ID.</param>
    /// <param name="name">Administrator name.</param>
    public Admin(int id, string name) : base(id, name)
    {
    }

    /// <summary>
    /// Returns the centralized global administrator dashboard route.
    /// </summary>
    /// <returns>The global admin dashboard URL path.</returns>
    public override string GetDashboardUrl()
    {
        return "/admin/dashboard/global";
    }

    /// <summary>
    /// Displays administrator role status.
    /// </summary>
    public override void DisplayUserInfo()
    {
        base.DisplayUserInfo();
        Console.WriteLine("Role: Global Administrator");
    }

    /// <summary>
    /// Confirms that administrators always have progress milestone sign-off permission.
    /// </summary>
    /// <returns>Always returns <c>true</c>.</returns>
    public bool CanApproveProgress()
    {
        return true;
    }
}

/// <summary>
/// Demonstrates OOP polymorphism, interface contracts, and inheritance constraints.
/// </summary>
public class TypesDemo
{
    /// <summary>
    /// Executes sequential demonstrations of abstract classes, polymorphic calls, and interface type checks.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method9()
    /// Process Logic:
    /// 1. Explain abstract class instantiation restrictions.
    /// 2. Instantiate concrete Trainee and sealed Admin via BaseUser polymorphic references.
    /// 3. Invoke overridden methods (DisplayUserInfo, GetDashboardUrl).
    /// 4. Invoke interface methods via ILoggable implementation.
    /// 5. Demonstrate runtime type pattern matching using 'is IPermission'.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine(" TYPES & INTERFACES DEMO ");

        // 1. Abstract Class instantiation restriction
        Console.WriteLine("\n 1. Abstract Class Instantiation ");
        Console.WriteLine("Cannot instantiate 'BaseUser' directly because it is abstract.");

        // 2. Polymorphic invocation using base class references
        Console.WriteLine("\n 2. Using Concrete & Sealed Classes ");
        BaseUser trainee = new Trainee(101, "Milan Bhadarka", 1);
        BaseUser admin = new Admin(999, "System Admin");

        trainee.DisplayUserInfo();
        Console.WriteLine($"Dashboard URL: {trainee.GetDashboardUrl()}");

        Console.WriteLine("------------------");

        admin.DisplayUserInfo();
        Console.WriteLine($"Dashboard URL: {admin.GetDashboardUrl()}");

        // 3. Interface method invocation
        Console.WriteLine("\n 3. Using Interfaces ");
        trainee.LogAction("Logged in to the system");
        admin.LogAction("Created a new batch");

        // 4. Pattern matching on interfaces
        Console.WriteLine("\n 4. Interface Specifics (IPermission) ");
        if (admin is IPermission permissionAdmin)
        {
            Console.WriteLine($"Can Admin approve? {permissionAdmin.CanApproveProgress()}");
        }

        if (trainee is IPermission)
        {
            Console.WriteLine("Trainee has IPermission.");
        }
        else
        {
            Console.WriteLine("Trainee DOES NOT implement IPermission. They cannot approve.");
        }

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }
}
