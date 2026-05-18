using Npgsql;
using ToyStoreApp.Models;

namespace ToyStoreApp.Services;

public enum ProductSortMode
{
    StockAscending,
    StockDescending,
    PriceAscending,
    PriceDescending
}

/// <summary>
/// Доступ к PostgreSQL. Имена таблиц и столбцов в кавычках — как в примере скрипта в «БД_скрипт_и_инструкция.txt».
/// </summary>
public sealed class DatabaseService
{
    private readonly string _connectionString;

    public DatabaseService(string connectionString)
    {
        _connectionString = connectionString;
    }

    public void VerifyConnectionOrThrow()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1;";
        _ = command.ExecuteScalar();
    }

    public UserAccount? TryLogin(string login, string password)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT u."UserId", u."Login", u."LastName", u."FirstName", u."MiddleName", u."RoleId"
            FROM "Users" u
            WHERE u."Login" = @login AND u."Password" = @password
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("login", login);
        command.Parameters.AddWithValue("password", password);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        var roleId = reader.GetInt32(5);
        var role = roleId switch
        {
            3 => UserRole.Administrator,
            2 => UserRole.Manager,
            _ => UserRole.Client
        };

        return new UserAccount
        {
            UserId = reader.GetInt32(0),
            Login = reader.GetString(1),
            LastName = reader.GetString(2),
            FirstName = reader.GetString(3),
            MiddleName = reader.IsDBNull(4) ? null : reader.GetString(4),
            Role = role
        };
    }

    public IReadOnlyList<LookupItem> GetCategories()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """SELECT "CategoryId", "Name" FROM "Categories" ORDER BY "Name";""";
        return ReadLookupList(command);
    }

    public IReadOnlyList<LookupItem> GetSuppliers()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """SELECT "SupplierId", "Name" FROM "Suppliers" ORDER BY "Name";""";
        return ReadLookupList(command);
    }

    public IReadOnlyList<LookupItem> GetManufacturers()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """SELECT "ManufacturerId", "Name" FROM "Manufacturers" ORDER BY "Name";""";
        return ReadLookupList(command);
    }

    public IReadOnlyList<LookupItem> GetUnits()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """SELECT "UnitId", "ShortName" FROM "Units" ORDER BY "ShortName";""";
        return ReadLookupList(command);
    }

    public IReadOnlyList<LookupItem> GetOrderStatuses()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """SELECT "StatusId", "Name" FROM "OrderStatuses" ORDER BY "StatusId";""";
        return ReadLookupList(command);
    }

    public IReadOnlyList<LookupItem> GetProductsForOrderForm()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT "ProductId", "Article" || ' — ' || "Name"
            FROM "Products"
            ORDER BY "Article";
            """;
        return ReadLookupList(command);
    }

    public IReadOnlyList<ProductListItem> LoadProductsSimple()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = BuildProductQuery("TRUE", "p.\"ProductId\"");
        return ReadProductList(command);
    }

    public IReadOnlyList<ProductListItem> LoadProductsAdvanced(
        string searchText,
        int? supplierId,
        ProductSortMode sortMode)
    {
        var orderClause = sortMode switch
        {
            ProductSortMode.StockAscending => "p.\"StockQuantity\" ASC, p.\"ProductId\"",
            ProductSortMode.StockDescending => "p.\"StockQuantity\" DESC, p.\"ProductId\"",
            ProductSortMode.PriceAscending => "p.\"Price\" ASC, p.\"ProductId\"",
            ProductSortMode.PriceDescending => "p.\"Price\" DESC, p.\"ProductId\"",
            _ => "p.\"ProductId\""
        };

        var clauses = new List<string> { "TRUE" };

        if (supplierId.HasValue)
        {
            clauses.Add("p.\"SupplierId\" = @supplierId");
        }

        var trimmedSearch = searchText.Trim();
        if (trimmedSearch.Length > 0)
        {
            clauses.Add("""
                (
                    LOWER(p."Name") LIKE @q ESCAPE '\' OR LOWER(COALESCE(p."Description",'')) LIKE @q ESCAPE '\'
                    OR LOWER(p."Article") LIKE @q ESCAPE '\' OR LOWER(c."Name") LIKE @q ESCAPE '\'
                    OR LOWER(m."Name") LIKE @q ESCAPE '\' OR LOWER(s."Name") LIKE @q ESCAPE '\'
                    OR LOWER(u."ShortName") LIKE @q ESCAPE '\'
                )
                """);
        }

        var whereClause = string.Join(" AND ", clauses);

        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = BuildProductQuery(whereClause, orderClause);

        if (supplierId.HasValue)
        {
            command.Parameters.AddWithValue("supplierId", supplierId.Value);
        }

        if (trimmedSearch.Length > 0)
        {
            var token = "%" + EscapeLike(trimmedSearch).ToLowerInvariant() + "%";
            command.Parameters.AddWithValue("q", token);
        }

        return ReadProductList(command);
    }

    public int GetNextProductId()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """SELECT COALESCE(MAX("ProductId"), 0) + 1 FROM "Products";""";
        var scalar = command.ExecuteScalar();
        return Convert.ToInt32(scalar);
    }

    public ProductEditDto? GetProductForEdit(int productId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT p."ProductId", p."Article", p."Name", p."CategoryId", p."Description", p."ManufacturerId",
                   p."SupplierId", p."Price", p."UnitId", p."StockQuantity", p."DiscountPercent", p."PhotoPath"
            FROM "Products" p
            WHERE p."ProductId" = @id
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("id", productId);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new ProductEditDto
        {
            ProductId = reader.GetInt32(0),
            Article = reader.GetString(1),
            Name = reader.GetString(2),
            CategoryId = reader.GetInt32(3),
            Description = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
            ManufacturerId = reader.GetInt32(5),
            SupplierId = reader.GetInt32(6),
            Price = reader.GetDecimal(7),
            UnitId = reader.GetInt32(8),
            StockQuantity = reader.GetInt32(9),
            DiscountPercent = reader.GetDecimal(10),
            PhotoPath = reader.IsDBNull(11) ? null : reader.GetString(11)
        };
    }

    public int InsertProduct(ProductEditDto dto)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO "Products" ("Article", "Name", "CategoryId", "Description", "ManufacturerId", "SupplierId",
                                    "Price", "UnitId", "StockQuantity", "DiscountPercent", "PhotoPath")
            VALUES (@article, @name, @categoryId, @description, @manufacturerId, @supplierId,
                    @price, @unitId, @stock, @discount, @photo)
            RETURNING "ProductId";
            """;
        AddProductParameters(command, dto);
        var scalar = command.ExecuteScalar();
        return Convert.ToInt32(scalar);
    }

    public void UpdateProduct(ProductEditDto dto)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE "Products" SET
                "Article" = @article,
                "Name" = @name,
                "CategoryId" = @categoryId,
                "Description" = @description,
                "ManufacturerId" = @manufacturerId,
                "SupplierId" = @supplierId,
                "Price" = @price,
                "UnitId" = @unitId,
                "StockQuantity" = @stock,
                "DiscountPercent" = @discount,
                "PhotoPath" = @photo
            WHERE "ProductId" = @id;
            """;
        command.Parameters.AddWithValue("id", dto.ProductId);
        AddProductParameters(command, dto);
        command.ExecuteNonQuery();
    }

    public bool IsProductReferencedInOrders(int productId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """SELECT COUNT(*)::INT FROM "Orders" WHERE "ProductId" = @id;""";
        command.Parameters.AddWithValue("id", productId);
        var count = Convert.ToInt32(command.ExecuteScalar());
        return count > 0;
    }

    public void DeleteProduct(int productId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """DELETE FROM "Products" WHERE "ProductId" = @id;""";
        command.Parameters.AddWithValue("id", productId);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<OrderListItem> LoadOrders()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT o."OrderId", p."Article", p."Name", st."Name", o."PickupAddress", o."OrderDate", o."IssueDate"
            FROM "Orders" o
            JOIN "Products" p ON p."ProductId" = o."ProductId"
            JOIN "OrderStatuses" st ON st."StatusId" = o."StatusId"
            ORDER BY o."OrderDate" DESC, o."OrderId" DESC;
            """;
        using var reader = command.ExecuteReader();
        var list = new List<OrderListItem>();
        while (reader.Read())
        {
            list.Add(new OrderListItem
            {
                OrderId = reader.GetInt32(0),
                Article = reader.GetString(1),
                ProductName = reader.GetString(2),
                StatusName = reader.GetString(3),
                PickupAddress = reader.GetString(4),
                OrderDate = reader.GetDateTime(5),
                IssueDate = reader.IsDBNull(6) ? null : reader.GetDateTime(6)
            });
        }

        return list;
    }

    public OrderEditDto? GetOrderForEdit(int orderId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT "OrderId", "ProductId", "StatusId", "PickupAddress", "OrderDate", "IssueDate"
            FROM "Orders"
            WHERE "OrderId" = @id
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("id", orderId);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new OrderEditDto
        {
            OrderId = reader.GetInt32(0),
            ProductId = reader.GetInt32(1),
            StatusId = reader.GetInt32(2),
            PickupAddress = reader.GetString(3),
            OrderDate = reader.GetDateTime(4),
            IssueDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5)
        };
    }

    public void InsertOrder(OrderEditDto dto)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO "Orders" ("ProductId", "StatusId", "PickupAddress", "OrderDate", "IssueDate")
            VALUES (@productId, @statusId, @address, @orderDate, @issueDate);
            """;
        AddOrderParameters(command, dto);
        command.ExecuteNonQuery();
    }

    public void UpdateOrder(OrderEditDto dto)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE "Orders" SET
                "ProductId" = @productId,
                "StatusId" = @statusId,
                "PickupAddress" = @address,
                "OrderDate" = @orderDate,
                "IssueDate" = @issueDate
            WHERE "OrderId" = @id;
            """;
        command.Parameters.AddWithValue("id", dto.OrderId);
        AddOrderParameters(command, dto);
        command.ExecuteNonQuery();
    }

    public void DeleteOrder(int orderId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """DELETE FROM "Orders" WHERE "OrderId" = @id;""";
        command.Parameters.AddWithValue("id", orderId);
        command.ExecuteNonQuery();
    }

    private NpgsqlConnection Open()
    {
        var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private static string BuildProductQuery(string whereClause, string orderClause) => $"""
        SELECT
            p."ProductId",
            p."Article",
            p."Name",
            c."Name",
            COALESCE(p."Description", ''),
            m."Name",
            s."Name",
            p."Price",
            u."ShortName",
            p."StockQuantity",
            p."DiscountPercent",
            p."PhotoPath"
        FROM "Products" p
        JOIN "Categories" c ON c."CategoryId" = p."CategoryId"
        JOIN "Manufacturers" m ON m."ManufacturerId" = p."ManufacturerId"
        JOIN "Suppliers" s ON s."SupplierId" = p."SupplierId"
        JOIN "Units" u ON u."UnitId" = p."UnitId"
        WHERE {whereClause}
        ORDER BY {orderClause};
        """;

    private static IReadOnlyList<ProductListItem> ReadProductList(NpgsqlCommand command)
    {
        using var reader = command.ExecuteReader();
        var list = new List<ProductListItem>();
        while (reader.Read())
        {
            var item = new ProductListItem
            {
                ProductId = reader.GetInt32(0),
                Article = reader.GetString(1),
                Name = reader.GetString(2),
                CategoryName = reader.GetString(3),
                Description = reader.GetString(4),
                ManufacturerName = reader.GetString(5),
                SupplierName = reader.GetString(6),
                Price = reader.GetDecimal(7),
                UnitShortName = reader.GetString(8),
                StockQuantity = reader.GetInt32(9),
                DiscountPercent = reader.GetDecimal(10),
                PhotoPath = reader.IsDBNull(11) ? null : reader.GetString(11)
            };
            item.ResolvedPhotoFullPath = ImageStorageService.ResolveToFullPath(item.PhotoPath);
            list.Add(item);
        }

        return list;
    }

    private static IReadOnlyList<LookupItem> ReadLookupList(NpgsqlCommand command)
    {
        using var reader = command.ExecuteReader();
        var list = new List<LookupItem>();
        while (reader.Read())
        {
            list.Add(new LookupItem
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1)
            });
        }

        return list;
    }

    private static string EscapeLike(string input) => input.Replace("%", "\\%").Replace("_", "\\_");

    private static void AddProductParameters(NpgsqlCommand command, ProductEditDto dto)
    {
        command.Parameters.AddWithValue("article", dto.Article);
        command.Parameters.AddWithValue("name", dto.Name);
        command.Parameters.AddWithValue("categoryId", dto.CategoryId);
        command.Parameters.AddWithValue("description", dto.Description);
        command.Parameters.AddWithValue("manufacturerId", dto.ManufacturerId);
        command.Parameters.AddWithValue("supplierId", dto.SupplierId);
        command.Parameters.AddWithValue("price", dto.Price);
        command.Parameters.AddWithValue("unitId", dto.UnitId);
        command.Parameters.AddWithValue("stock", dto.StockQuantity);
        command.Parameters.AddWithValue("discount", dto.DiscountPercent);
        command.Parameters.AddWithValue("photo", dto.PhotoPath is null ? DBNull.Value : dto.PhotoPath);
    }

    private static void AddOrderParameters(NpgsqlCommand command, OrderEditDto dto)
    {
        command.Parameters.AddWithValue("productId", dto.ProductId);
        command.Parameters.AddWithValue("statusId", dto.StatusId);
        command.Parameters.AddWithValue("address", dto.PickupAddress);
        command.Parameters.AddWithValue(
            "orderDate",
            DateTime.SpecifyKind(dto.OrderDate.Date, DateTimeKind.Unspecified));
        command.Parameters.AddWithValue(
            "issueDate",
            dto.IssueDate.HasValue
                ? DateTime.SpecifyKind(dto.IssueDate.Value.Date, DateTimeKind.Unspecified)
                : DBNull.Value);
    }
}

public sealed class ProductEditDto
{
    public int ProductId { get; init; }
    public string Article { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string Description { get; set; } = string.Empty;
    public int ManufacturerId { get; set; }
    public int SupplierId { get; set; }
    public decimal Price { get; set; }
    public int UnitId { get; set; }
    public int StockQuantity { get; set; }
    public decimal DiscountPercent { get; set; }
    public string? PhotoPath { get; set; }
}

public sealed class OrderEditDto
{
    public int OrderId { get; init; }
    public int ProductId { get; set; }
    public int StatusId { get; set; }
    public string PickupAddress { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public DateTime? IssueDate { get; set; }
}
