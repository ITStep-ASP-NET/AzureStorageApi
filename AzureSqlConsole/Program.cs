using Microsoft.EntityFrameworkCore;

const string connectionString = "Server=my-sql-server-zloy1337.database.windows.net;Database=mydatabase;User Id=sqladmin;Password=YOUR_PASSWORD;Encrypt=True;TrustServerCertificate=False;";

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlServer(connectionString)
    .Options;

await using var db = new AppDbContext(options);
await db.Database.EnsureCreatedAsync();

if (!await db.Products.AnyAsync())
{
    var p1 = new Product { Name = "Laptop Dell", Price = 45000m, Stock = 5 };
    var p2 = new Product { Name = "Mouse", Price = 900m, Stock = 30 };
    var p3 = new Product { Name = "Monitor", Price = 12000m, Stock = 8 };

    db.Products.AddRange(p1, p2, p3);
    await db.SaveChangesAsync();

    db.Orders.AddRange(
        new Order { CustomerName = "ZIoy1337", ProductId = p1.Id, Quantity = 1 },
        new Order { CustomerName = "Alex", ProductId = p2.Id, Quantity = 2 },
        new Order { CustomerName = "ZIoy1337", ProductId = p3.Id, Quantity = 1 }
    );
    await db.SaveChangesAsync();
}

// 8. Фильтрация + сортировка
var expensiveProducts = await db.Products
    .Where(p => p.Price > 1000m)
    .OrderByDescending(p => p.Price)
    .ToListAsync();

Console.WriteLine("=== Products (Price > 1000, DESC) ===");
foreach (var p in expensiveProducts)
    Console.WriteLine($"{p.Id}: {p.Name} | {p.Price} | Stock: {p.Stock}");

// 9. Объединение двух таблиц (JOIN / Include)
var ordersWithProducts = await db.Orders
    .Include(o => o.Product)
    .OrderBy(o => o.Id)
    .ToListAsync();

Console.WriteLine("\n=== Orders + Products ===");
foreach (var o in ordersWithProducts)
    Console.WriteLine($"Order #{o.Id} | {o.CustomerName} | {o.Product.Name} | Qty: {o.Quantity} | Total: {o.Quantity * o.Product.Price}");

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public List<Order> Orders { get; set; } = [];
}

public class Order
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
}