using Dapper;
using Microsoft.Data.Sqlite;

public class DbContext
{
    private readonly string _connStr;

    public DbContext(string connStr) => _connStr = connStr;

    private async Task<SqliteConnection> OpenAsync()
    {
        var conn = new SqliteConnection(_connStr);
        await conn.OpenAsync();
        await conn.ExecuteAsync("PRAGMA foreign_keys = ON;");
        return conn;
    }

    public async Task InitAsync()
    {
        using var conn = await OpenAsync();
        var schemaSql = """
            CREATE TABLE IF NOT EXISTS categories (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL UNIQUE
            );

            CREATE TABLE IF NOT EXISTS order_statuses (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL UNIQUE
            );

            CREATE TABLE IF NOT EXISTS customers (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                full_name TEXT NOT NULL,
                email TEXT NOT NULL UNIQUE
            );

            CREATE TABLE IF NOT EXISTS products (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                sku TEXT NOT NULL UNIQUE,
                price REAL NOT NULL CHECK (price > 0),
                stock_qty INTEGER NOT NULL DEFAULT 0 CHECK (stock_qty >= 0),
                category_id INTEGER NOT NULL,
                FOREIGN KEY (category_id) REFERENCES categories(id)
            );

            CREATE TABLE IF NOT EXISTS orders (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                customer_id INTEGER NOT NULL,
                status_id INTEGER NOT NULL DEFAULT 1,
                created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                FOREIGN KEY (customer_id) REFERENCES customers(id),
                FOREIGN KEY (status_id) REFERENCES order_statuses(id)
            );

            CREATE TABLE IF NOT EXISTS order_items (
                order_id INTEGER NOT NULL,
                product_id INTEGER NOT NULL,
                quantity INTEGER NOT NULL CHECK (quantity > 0),
                unit_price REAL NOT NULL CHECK (unit_price > 0),
                PRIMARY KEY (order_id, product_id),
                FOREIGN KEY (order_id) REFERENCES orders(id) ON DELETE CASCADE,
                FOREIGN KEY (product_id) REFERENCES products(id)
            );

            CREATE INDEX IF NOT EXISTS idx_products_name ON products(name);
            CREATE INDEX IF NOT EXISTS idx_products_price ON products(price);
            """;

        await File.WriteAllTextAsync("schema.sql", schemaSql);
        await conn.ExecuteAsync(schemaSql);

        if (await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM products") == 0)
        {
            await conn.ExecuteAsync("""
                INSERT INTO categories (id, name) VALUES (1, 'Смартфоны'), (2, 'Ноутбуки'), (3, 'Аудио'), (4, 'Аксессуары');
                INSERT INTO order_statuses (id, name) VALUES (1, 'Новый'), (2, 'Оплачен'), (3, 'Доставлен');
                INSERT INTO customers (id, full_name, email) VALUES
                (1, 'Иванов Алексей', 'ivanov@mail.ru'), (2, 'Смирнова Елена', 'smirnova@yandex.ru'),
                (3, 'Кузнецов Дмитрий', 'kuznetsov@gmail.com'), (4, 'Попова Анна', 'popova@mail.ru'), (5, 'Соколов Максим', 'sokolov@bk.ru');

                INSERT INTO products (name, sku, price, stock_qty, category_id) VALUES
                ('iPhone 16 Pro', 'APL-16P', 119990, 10, 1),
                ('Samsung Galaxy S24', 'SAM-S24', 89990, 8, 1),
                ('Xiaomi 14T', 'XIA-14T', 54990, 15, 1),
                ('MacBook Air M3', 'APL-MBA3', 129990, 5, 2),
                ('ASUS ROG G14', 'ASU-G14', 149990, 4, 2),
                ('Lenovo ThinkPad X1', 'LEN-X1', 139990, 6, 2),
                ('Sony WH-1000XM5', 'SNY-XM5', 32990, 20, 3),
                ('AirPods Pro 2', 'APL-APP2', 24990, 25, 3),
                ('JBL Charge 5', 'JBL-CHG5', 14990, 18, 3),
                ('Зарядка Anker 65W', 'ANK-65W', 4590, 30, 4);

                INSERT INTO orders (id, customer_id, status_id) VALUES (1, 1, 2), (2, 2, 3), (3, 3, 1);
                INSERT INTO order_items (order_id, product_id, quantity, unit_price) VALUES
                (1, 1, 1, 119990), (1, 8, 1, 24990), (2, 4, 1, 129990), (3, 7, 2, 32990);
                """);
        }
    }

    public async Task<List<Product>> GetAllProductsAsync()
    {
        using var conn = await OpenAsync();
        return (await conn.QueryAsync<Product>("""
            SELECT p.*, c.name AS category_name
            FROM products p JOIN categories c ON p.category_id = c.id
            """)).ToList();
    }

    public async Task AddProductAsync(Product p)
    {
        using var conn = await OpenAsync();
        await conn.ExecuteAsync(
            "INSERT INTO products (name, sku, price, stock_qty, category_id) VALUES (@Name, @Sku, @Price, @StockQty, @CategoryId)",
            p);
    }

    public async Task<List<Product>> FindByNameAsync(string name)
    {
        using var conn = await OpenAsync();
        return (await conn.QueryAsync<Product>("""
            SELECT p.*, c.name AS category_name
            FROM products p JOIN categories c ON p.category_id = c.id
            WHERE p.name LIKE @Pattern
            """, new { Pattern = $"%{name}%" })).ToList();
    }

    public async Task<List<Product>> FindByPriceRangeAsync(decimal min, decimal max)
    {
        using var conn = await OpenAsync();
        return (await conn.QueryAsync<Product>("""
            SELECT p.*, c.name AS category_name
            FROM products p JOIN categories c ON p.category_id = c.id
            WHERE p.price BETWEEN @Min AND @Max
            ORDER BY p.price
            """, new { Min = min, Max = max })).ToList();
    }

    public async Task<List<Product>> FindByCategoryAsync(int categoryId)
    {
        using var conn = await OpenAsync();
        return (await conn.QueryAsync<Product>("""
            SELECT p.*, c.name AS category_name
            FROM products p JOIN categories c ON p.category_id = c.id
            WHERE p.category_id = @CategoryId
            """, new { CategoryId = categoryId })).ToList();
    }

    public async Task<List<OrderLineDto>> GetOrderDetailsAsync(int orderId)
    {
        using var conn = await OpenAsync();
        return (await conn.QueryAsync<OrderLineDto>("""
            SELECT o.id AS order_id, c.full_name AS customer_name, p.name AS product_name,
                   oi.quantity, (oi.quantity * oi.unit_price) AS total
            FROM orders o
            JOIN customers c ON o.customer_id = c.id
            JOIN order_items oi ON o.id = oi.order_id
            JOIN products p ON oi.product_id = p.id
            WHERE o.id = @OrderId
            """, new { OrderId = orderId })).ToList();
    }

    public async Task CreateOrderAsync(int customerId, int productId, int qty)
    {
        using var conn = await OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();
        var price = await conn.ExecuteScalarAsync<decimal>("SELECT price FROM products WHERE id = @Id", new { Id = productId }, tx);
        var orderId = await conn.ExecuteScalarAsync<int>("INSERT INTO orders (customer_id) VALUES (@CustomerId) RETURNING id", new { CustomerId = customerId }, tx);
        await conn.ExecuteAsync("INSERT INTO order_items (order_id, product_id, quantity, unit_price) VALUES (@OrderId, @ProductId, @Qty, @Price)",
            new { OrderId = orderId, ProductId = productId, Qty = qty, Price = price }, tx);
        await tx.CommitAsync();
    }

    public async Task<List<TopProductDto>> GetTopProductsAsync()
    {
        using var conn = await OpenAsync();
        return (await conn.QueryAsync<TopProductDto>("""
            SELECT p.name, SUM(oi.quantity) AS sold_qty, SUM(oi.quantity * oi.unit_price) AS revenue
            FROM order_items oi JOIN products p ON oi.product_id = p.id
            GROUP BY p.id, p.name ORDER BY sold_qty DESC LIMIT 5
            """)).ToList();
    }
}