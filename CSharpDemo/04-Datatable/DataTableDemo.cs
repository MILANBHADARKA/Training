// Module Name: DataTableDemo
// Purpose: Demonstrates ADO.NET in-memory DataTable management and manipulation.
// Description: Covers schema definition, primary keys, record insertion, updating, filtering via DataRow selection, sorting, expression aggregation via Compute(), cloning, copying, and row imports.
// Author: Milan Bhadarka

using System;
using System.Data;

namespace CSharpDemo.DataTableDemo;

/// <summary>
/// Provides demonstrations of in-memory disconnected data manipulation using ADO.NET <see cref="DataTable"/>.
/// </summary>
public class DataTableDemo
{
    /// <summary>
    /// Executes sequential demonstrations of DataTable schema creation, CRUD operations, and analytical computations.
    /// </summary>
    /// <remarks>
    /// Called from: Program.Main() -> Method4()
    /// Process Logic:
    /// 1. Initialize schema and primary key definition.
    /// 2. Seed initial catalog items and render inventory list.
    /// 3. Demonstrate indexed row access and record modification.
    /// 4. Query records via primary key lookup, filter expressions, and sorting.
    /// 5. Compute aggregate inventory values using expression syntax.
    /// 6. Demonstrate row importation, deletion with transaction commit (AcceptChanges), cloning, and copying.
    /// </remarks>
    public void Run()
    {
        Console.WriteLine("DATATABLE - INVENTORY DEMO");

        // 1. Create DataTable schema
        DataTable products = CreateProductTable();

        // 2. Add inventory records
        AddProducts(products);
        DisplayProducts(products);

        // 3. Access a single row by index
        ShowSingleProduct(products);

        // 4. Update an existing record
        UpdateProduct(products);
        DisplayProducts(products);

        // 5. Find product by primary key
        FindProductById(products);

        // 6. Filter products using boolean criteria
        FindExpensiveProducts(products);

        // 7. Sort records using sort expression
        SortProducts(products);

        // 8. Compute total inventory asset valuation
        CalculateInventoryValue(products);

        // 9. Add product using NewRow() pattern
        AddProductUsingDataRow(products);
        DisplayProducts(products);

        // 10. Import row across cloned structures
        ImportProduct(products);
        DisplayProducts(products);

        // 11. Delete product and commit row changes
        DeleteProduct(products);
        DisplayProducts(products);

        // 12. Clone table structure (metadata only)
        CloneTable(products);

        // 13. Copy complete table (metadata + data)
        CopyTable(products);

        // 14. Display table metadata and column schema
        ShowTableInformation(products);

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey(true);
    }

    /// <summary>
    /// Constructs the schema definition for the Products table including column types and primary key constraints.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// </remarks>
    /// <returns>A configured <see cref="DataTable"/> instance with column definitions and primary key constraint.</returns>
    private DataTable CreateProductTable()
    {
        DataTable table = new DataTable("Products");

        DataColumn idColumn = table.Columns.Add("ProductId", typeof(int));
        table.Columns.Add("ProductName", typeof(string));
        table.Columns.Add("Category", typeof(string));
        table.Columns.Add("Price", typeof(decimal));
        table.Columns.Add("Stock", typeof(int));
        table.Columns.Add("IsAvailable", typeof(bool));

        // Enforce uniqueness and fast indexed lookup via primary key
        table.PrimaryKey = new[] { idColumn };

        Console.WriteLine("\nProduct DataTable created.");
        return table;
    }

    /// <summary>
    /// Populates the target product table with sample inventory records.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// </remarks>
    /// <param name="table">The target <see cref="DataTable"/> to populate.</param>
    private void AddProducts(DataTable table)
    {
        table.Rows.Add(1, "Laptop", "Electronics", 75000m, 10, true);
        table.Rows.Add(2, "Keyboard", "Electronics", 2500m, 25, true);
        table.Rows.Add(3, "Office Chair", "Furniture", 8500m, 5, true);
        table.Rows.Add(4, "Notebook", "Stationery", 120m, 100, true);
        table.Rows.Add(5, "Monitor", "Electronics", 18000m, 0, false);

        Console.WriteLine("Products added.");
    }

    /// <summary>
    /// Iterates through table rows and formats each record for console display.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// </remarks>
    /// <param name="table">The table whose records will be displayed.</param>
    private void DisplayProducts(DataTable table)
    {
        Console.WriteLine("\n Product List");

        foreach (DataRow row in table.Rows)
        {
            Console.WriteLine(
                $"ID: {row["ProductId"]} | " +
                $"Name: {row["ProductName"]} | " +
                $"Category: {row["Category"]} | " +
                $"Price: ₹{row["Price"]} | " +
                $"Stock: {row["Stock"]} | " +
                $"Available: {row["IsAvailable"]}"
            );
        }
    }

    /// <summary>
    /// Demonstrates zero-based index access to retrieve a single row.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// </remarks>
    /// <param name="table">The source product table.</param>
    private void ShowSingleProduct(DataTable table)
    {
        Console.WriteLine("\n Single Product");

        // Access the first record using zero-based index
        DataRow row = table.Rows[0];

        Console.WriteLine($"Product ID: {row["ProductId"]}");
        Console.WriteLine($"Product Name: {row["ProductName"]}");
        Console.WriteLine($"Price: ₹{row["Price"]}");
    }

    /// <summary>
    /// Finds a product by its primary key value and updates price and stock quantities.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// Process Logic:
    /// 1. Locate row with ProductId = 2 using DataRowCollection.Find().
    /// 2. If present, assign updated values to "Price" and "Stock" columns.
    /// </remarks>
    /// <param name="table">The product table containing the target record.</param>
    private void UpdateProduct(DataTable table)
    {
        Console.WriteLine("\n Updating Product");

        DataRow? row = table.Rows.Find(2);

        if (row is not null)
        {
            row["Price"] = 3000m;
            row["Stock"] = 40;

            Console.WriteLine("Keyboard updated successfully.");
        }
    }

    /// <summary>
    /// Performs an indexed search by primary key using the Find method.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// </remarks>
    /// <param name="table">The product table to search.</param>
    private void FindProductById(DataTable table)
    {
        Console.WriteLine("\n Find Product By ID");

        DataRow? row = table.Rows.Find(3);

        if (row is not null)
        {
            Console.WriteLine($"Found: {row["ProductName"]}");
            Console.WriteLine($"Price: ₹{row["Price"]}");
        }
        else
        {
            Console.WriteLine("Product not found.");
        }
    }

    /// <summary>
    /// Filters product rows based on an expression predicate.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// Filter Condition: Price > 10000
    /// </remarks>
    /// <param name="table">The product table to filter.</param>
    private void FindExpensiveProducts(DataTable table)
    {
        Console.WriteLine("\n Products Above ₹10,000 ");

        DataRow[] rows = table.Select("Price > 10000");

        foreach (DataRow row in rows)
        {
            Console.WriteLine($"{row["ProductName"]} - ₹{row["Price"]}");
        }
    }

    /// <summary>
    /// Sorts product records in descending order of price using Select expression overload.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// </remarks>
    /// <param name="table">The product table to sort.</param>
    private void SortProducts(DataTable table)
    {
        Console.WriteLine("\n Products Sorted By Price ");

        // table.Select(filterExpression, sortExpression)
        DataRow[] rows = table.Select("", "Price DESC");

        foreach (DataRow row in rows)
        {
            Console.WriteLine($"{row["ProductName"]} - ₹{row["Price"]}");
        }
    }

    /// <summary>
    /// Computes the gross inventory valuation using column multiplication aggregate expression.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// Formula: SUM(Price * Stock) across all rows.
    /// </remarks>
    /// <param name="table">The product table whose values will be aggregated.</param>
    private void CalculateInventoryValue(DataTable table)
    {
        Console.WriteLine("\n Inventory Value");

        // Evaluates aggregate expression over all rows without filter
        object result = table.Compute("SUM(Price * Stock)", "");
        decimal total = Convert.ToDecimal(result);

        Console.WriteLine($"Total inventory value: ₹{total}");
    }

    /// <summary>
    /// Instantiates a detached DataRow matching table schema, sets fields, and appends it to Rows collection.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// </remarks>
    /// <param name="table">The destination table.</param>
    private void AddProductUsingDataRow(DataTable table)
    {
        Console.WriteLine("\n Add Product Using DataRow ");

        DataRow row = table.NewRow();
        row["ProductId"] = 6;
        row["ProductName"] = "Mouse";
        row["Category"] = "Electronics";
        row["Price"] = 1500m;
        row["Stock"] = 30;
        row["IsAvailable"] = true;

        table.Rows.Add(row);
        Console.WriteLine("Mouse added successfully.");
    }

    /// <summary>
    /// Demonstrates copying a DataRow across disconnected tables via ImportRow.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// Process Logic:
    /// 1. Clone schema to temporary table.
    /// 2. Construct temporary row.
    /// 3. Import row directly into destination table preserving state.
    /// </remarks>
    /// <param name="table">The destination product table.</param>
    private void ImportProduct(DataTable table)
    {
        Console.WriteLine("\n Import Row ");

        DataTable temporaryTable = table.Clone();
        DataRow row = temporaryTable.NewRow();
        row["ProductId"] = 7;
        row["ProductName"] = "USB Cable";
        row["Category"] = "Electronics";
        row["Price"] = 500m;
        row["Stock"] = 50;
        row["IsAvailable"] = true;

        temporaryTable.Rows.Add(row);

        // ImportRow appends row preserving its underlying values and states
        table.ImportRow(temporaryTable.Rows[0]);
        Console.WriteLine("USB Cable imported.");
    }

    /// <summary>
    /// Deletes a row by primary key and commits the change via AcceptChanges().
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// </remarks>
    /// <param name="table">The product table containing target record.</param>
    private void DeleteProduct(DataTable table)
    {
        Console.WriteLine("\n Delete Product ");

        DataRow? row = table.Rows.Find(7);

        if (row is not null)
        {
            // Marks row state as Deleted
            row.Delete();
            Console.WriteLine("USB Cable marked for deletion.");

            // Commits pending modifications and removes deleted rows permanently
            table.AcceptChanges();
            Console.WriteLine("Deletion accepted.");
        }
    }

    /// <summary>
    /// Creates a schema-only clone of the table without copying data rows.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// </remarks>
    /// <param name="table">The source table to clone.</param>
    private void CloneTable(DataTable table)
    {
        Console.WriteLine("\n Clone Table");

        DataTable clonedTable = table.Clone();

        Console.WriteLine($"Original rows: {table.Rows.Count}");
        Console.WriteLine($"Cloned rows: {clonedTable.Rows.Count}");
        Console.WriteLine("Clone contains the structure only.");
    }

    /// <summary>
    /// Creates a complete duplicate of the table copying both schema structure and row data.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// </remarks>
    /// <param name="table">The source table to copy.</param>
    private void CopyTable(DataTable table)
    {
        Console.WriteLine("\n Copy Table ");

        DataTable copiedTable = table.Copy();

        Console.WriteLine($"Original rows: {table.Rows.Count}");
        Console.WriteLine($"Copied rows: {copiedTable.Rows.Count}");
        Console.WriteLine("Copy contains structure + data.");
    }

    /// <summary>
    /// Inspects and writes metadata details such as table name, column count, row count, and primary key schema.
    /// </summary>
    /// <remarks>
    /// Called from: DataTableDemo.Run()
    /// </remarks>
    /// <param name="table">The table to inspect.</param>
    private void ShowTableInformation(DataTable table)
    {
        Console.WriteLine("\n Table Information ");
        Console.WriteLine($"Table Name : {table.TableName}");
        Console.WriteLine($"Columns    : {table.Columns.Count}");
        Console.WriteLine($"Rows       : {table.Rows.Count}");
        Console.WriteLine($"Primary Key: {table.PrimaryKey[0].ColumnName}");

        Console.WriteLine("\nColumns:");
        foreach (DataColumn column in table.Columns)
        {
            Console.WriteLine($"{column.ColumnName} - {column.DataType.Name}");
        }
    }
}
