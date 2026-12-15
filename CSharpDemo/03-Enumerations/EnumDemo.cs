// Module Name: EnumDemo
// Purpose: Demonstrates C# strongly-typed Enumerations (enums).
// Description: Covers enum declarations, member XML documentation, integer-enum casting, validation via Enum.IsDefined, string parsing with Enum.TryParse, and iteration.
// Author: Milan Bhadarka

using System;

namespace CSharpDemo.Enums;

/// <summary>
/// Defines the fulfillment lifecycle stages of a customer order.
/// </summary>
public enum OrderStatus
{
    /// <summary>
    /// Default uninitialized state. Value: 0.
    /// </summary>
    None = 0,

    /// <summary>
    /// Order submitted by user, awaiting merchant confirmation. Value: 1.
    /// </summary>
    Pending = 1,

    /// <summary>
    /// Order verified and approved for processing. Value: 2.
    /// </summary>
    Confirmed = 2,

    /// <summary>
    /// Order dispatched with logistics carrier. Value: 3.
    /// </summary>
    Shipped = 3,

    /// <summary>
    /// Order delivered to destination address. Value: 4.
    /// </summary>
    Delivered = 4,

    /// <summary>
    /// Order voided or returned by user/merchant. Value: 5.
    /// </summary>
    Cancelled = 5
}

/// <summary>
/// Specifies the payment channel selected for order transaction.
/// </summary>
public enum PaymentMethod
{
    /// <summary>
    /// No payment method specified. Value: 0.
    /// </summary>
    None = 0,

    /// <summary>
    /// Cash on Delivery transaction. Value: 1.
    /// </summary>
    Cash = 1,

    /// <summary>
    /// Payment made via Credit Card gateway. Value: 2.
    /// </summary>
    CreditCard = 2,

    /// <summary>
    /// Payment made via Debit Card gateway. Value: 3.
    /// </summary>
    DebitCard = 3,

    /// <summary>
    /// Unified Payments Interface transaction. Value: 4.
    /// </summary>
    UPI = 4,

    /// <summary>
    /// Direct internet banking portal transfer. Value: 5.
    /// </summary>
    NetBanking = 5
}

/// <summary>
/// Represents fulfillment urgency for warehouse dispatch.
/// </summary>
public enum OrderPriority
{
    /// <summary>
    /// Standard shipping queue. Value: 0.
    /// </summary>
    Low = 0,

    /// <summary>
    /// Normal processing queue. Value: 1.
    /// </summary>
    Medium = 1,

    /// <summary>
    /// Expedited handling queue. Value: 2.
    /// </summary>
    High = 2,

    /// <summary>
    /// Immediate dispatch requirement. Value: 3.
    /// </summary>
    Urgent = 3
}

/// <summary>
/// Represents an e-commerce order record demonstrating enum composition.
/// </summary>
public class Order
{
    /// <summary>
    /// Unique identifier for the order record.
    /// <para>For Example: 101</para>
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Full name of the customer placing the order.
    /// <para>For Example: "Milan Bhadarka"</para>
    /// </summary>
    public string CustomerName { get; set; }

    /// <summary>
    /// Current fulfillment state of the order.
    /// </summary>
    public OrderStatus Status { get; set; }

    /// <summary>
    /// Method utilized for settlement.
    /// </summary>
    public PaymentMethod Payment { get; set; }

    /// <summary>
    /// Urgency level assigned for delivery.
    /// </summary>
    public OrderPriority Priority { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="Order"/> class.
    /// </summary>
    /// <param name="id">Unique numeric identifier.</param>
    /// <param name="customerName">Customer legal name.</param>
    /// <param name="status">Initial order status.</param>
    /// <param name="payment">Payment channel used.</param>
    /// <param name="priority">Order fulfillment priority.</param>
    public Order(
        int id,
        string customerName,
        OrderStatus status,
        PaymentMethod payment,
        OrderPriority priority)
    {
        Id = id;
        CustomerName = customerName;
        Status = status;
        Payment = payment;
        Priority = priority;
    }

    /// <summary>
    /// Writes order properties and active enum values to the console.
    /// </summary>
    /// <remarks>
    /// Called from: EnumsDemo.Run()
    /// </remarks>
    public void Display()
    {
        Console.WriteLine($"Order ID       : {Id}");
        Console.WriteLine($"Customer       : {CustomerName}");
        Console.WriteLine($"Status         : {Status}");
        Console.WriteLine($"Payment Method : {Payment}");
        Console.WriteLine($"Priority       : {Priority}");
    }
}

/// <summary>
/// Demonstrates C# enum operations, type conversions, parsing, and reflection helpers.
/// </summary>
public class EnumsDemo
{
    /// <summary>
    /// Executes sequential demonstrations for enum features.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method3()
    /// Process Logic:
    /// 1. Demonstrate assignment, equality checks, and value mutation.
    /// 2. Evaluate status with switch expression.
    /// 3. Demonstrate explicit integer casting (both directions).
    /// 4. Validate boundary checks with Enum.IsDefined.
    /// 5. Demonstrate string parsing (case-sensitive and insensitive) with Enum.TryParse.
    /// 6. Iterate names and values using Enum.GetValues and Enum.GetNames.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine("ENUMERATIONS DEMO");

        // 1. Basic enum usage and assignment
        Console.WriteLine("\n 1. Basic Enum Usage ");
        OrderStatus status = OrderStatus.Pending;
        Console.WriteLine($"Current status: {status}");

        // 2. Direct equality comparison
        Console.WriteLine("\n 2. Enum Comparison ");
        if (status == OrderStatus.Pending)
        {
            Console.WriteLine("Order is waiting for confirmation.");
        }

        // 3. Mutating enum variable value
        Console.WriteLine("\n 3. Changing Enum Value ");
        status = OrderStatus.Confirmed;
        Console.WriteLine($"Updated status: {status}");

        // 4. Pattern matching with switch statements
        Console.WriteLine("\n 4. Switch With Enum ");
        status = OrderStatus.Shipped;

        switch (status)
        {
            case OrderStatus.Pending:
                Console.WriteLine("Order is pending.");
                break;
            case OrderStatus.Confirmed:
                Console.WriteLine("Order has been confirmed.");
                break;
            case OrderStatus.Shipped:
                Console.WriteLine("Order is on the way.");
                break;
            case OrderStatus.Delivered:
                Console.WriteLine("Order has been delivered.");
                break;
            case OrderStatus.Cancelled:
                Console.WriteLine("Order was cancelled.");
                break;
            default:
                Console.WriteLine("Unknown order status.");
                break;
        }

        // 5. Explicit cast from enum to underlying int
        Console.WriteLine("\n 5. Enum To Integer ");
        status = OrderStatus.Delivered;
        int statusNumber = (int)status;
        Console.WriteLine($"Enum value : {status}");
        Console.WriteLine($"Integer    : {statusNumber}");

        // 6. Explicit cast from int back to enum type
        Console.WriteLine("\n 6. Integer To Enum ");
        int databaseStatus = 3;
        OrderStatus convertedStatus = (OrderStatus)databaseStatus;
        Console.WriteLine($"Database value {databaseStatus} = {convertedStatus}");

        // 7. Verify whether integer value is valid within enum definition
        Console.WriteLine("\n 7. Validate Enum Value ");
        int externalValue = 10;
        bool isValid = Enum.IsDefined(typeof(OrderStatus), externalValue);
        Console.WriteLine($"Is {externalValue} a valid OrderStatus? {isValid}");

        // 8. Parse string to enum
        Console.WriteLine("\n 8. String To Enum ");
        string input = "Shipped";
        if (Enum.TryParse<OrderStatus>(input, out OrderStatus parsedStatus))
        {
            Console.WriteLine($"'{input}' converted to {parsedStatus}");
        }
        else
        {
            Console.WriteLine($"'{input}' is not a valid order status.");
        }

        // 9. Handle invalid string input safely
        Console.WriteLine("\n 9. Invalid String ");
        string invalidInput = "Processing";
        if (Enum.TryParse<OrderStatus>(invalidInput, out OrderStatus invalidStatus))
        {
            Console.WriteLine($"Converted to {invalidStatus}");
        }
        else
        {
            Console.WriteLine($"'{invalidInput}' is not a valid OrderStatus.");
        }

        // 10. Case-insensitive string parsing
        Console.WriteLine("\n 10. Case Insensitive Parsing ");
        string userInput = "delivered";
        if (Enum.TryParse<OrderStatus>(userInput, ignoreCase: true, out OrderStatus userStatus))
        {
            Console.WriteLine($"'{userInput}' converted to {userStatus}");
        }

        // 11. Working with multiple enum types simultaneously
        Console.WriteLine("\n 11. Multiple Enums ");
        PaymentMethod payment = PaymentMethod.UPI;
        OrderPriority priority = OrderPriority.High;
        Console.WriteLine($"Payment : {payment}");
        Console.WriteLine($"Priority: {priority}");

        // 12. Create instance referencing multiple enum properties
        Console.WriteLine("\n 12. Enum Inside Class ");
        Order order = new Order(
            101,
            "Milan",
            OrderStatus.Confirmed,
            PaymentMethod.UPI,
            OrderPriority.High
        );
        order.Display();

        // 13. Method utilizing enum parameter and switch expression
        Console.WriteLine("\n 13. Method With Enum ");
        string message = GetOrderMessage(OrderStatus.Shipped);
        Console.WriteLine(message);

        // 14. Enumerate all enum numeric and label values
        Console.WriteLine("\n 14. All Order Statuses ");
        foreach (OrderStatus item in Enum.GetValues<OrderStatus>())
        {
            Console.WriteLine($"{item} = {(int)item}");
        }

        // 15. Enumerate string names defined in enum
        Console.WriteLine("\n 15. All Payment Methods ");
        foreach (string name in Enum.GetNames<PaymentMethod>())
        {
            Console.WriteLine(name);
        }

        // 16. Checking urgency condition
        Console.WriteLine("\n 16. Enum Value Check ");
        OrderPriority orderPriority = OrderPriority.Urgent;
        if (orderPriority == OrderPriority.Urgent)
        {
            Console.WriteLine("This order requires immediate attention!");
        }

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }

    /// <summary>
    /// Translates an <see cref="OrderStatus"/> into a human-readable tracking status message.
    /// </summary>
    /// <remarks>
    /// Called from: EnumsDemo.Run()
    /// </remarks>
    /// <param name="status">The order status to evaluate.</param>
    /// <returns>A friendly descriptive text status string.</returns>
    private string GetOrderMessage(OrderStatus status)
    {
        return status switch
        {
            OrderStatus.Pending => "Order is waiting for confirmation.",
            OrderStatus.Confirmed => "Order has been confirmed.",
            OrderStatus.Shipped => "Order has been shipped.",
            OrderStatus.Delivered => "Order has been delivered successfully.",
            OrderStatus.Cancelled => "Order has been cancelled.",
            _ => "Unknown order status."
        };
    }
}
