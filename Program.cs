using Dapper;

DefaultTypeMap.MatchNamesWithUnderscores = true;
var db = new DbContext("Data Source=store.db");
await db.InitAsync();

while (true)
{
    Console.WriteLine("\n                   <<<<<ИНТЕРНЕТ-МАГАЗИН>>>>>");
    Console.WriteLine("1. Все товары | 2. Добавить товар | 3. Поиск по названию | 4. Поиск по цене");
    Console.WriteLine("5. Товары по категории | 6. Детали заказа | 7. Оформить заказ | 8. Топ продаж | 0. Выход");
    Console.Write("Выбор: ");

    try
    {
        switch (Console.ReadLine())
        {
            case "1":
                foreach (var p in await db.GetAllProductsAsync())
                    Console.WriteLine($"{p.Id}. {p.Name} [{p.CategoryName}] — {p.Price} руб. (ост: {p.StockQty})");
                break;

            case "2":
                Console.Write("Название: ");
                var name = Console.ReadLine()!;
                Console.Write("Артикул (SKU): ");
                var sku = Console.ReadLine()!;
                Console.Write("Цена: ");
                decimal.TryParse(Console.ReadLine(), out var price);
                Console.Write("Остаток: ");
                int.TryParse(Console.ReadLine(), out var qty);
                Console.Write("ID категории (1-Смартфоны, 2-Ноутбуки, 3-Аудио, 4-Аксессуары): ");
                int.TryParse(Console.ReadLine(), out var catId);

                await db.AddProductAsync(new Product
                {
                    Name = name,
                    Sku = sku,
                    Price = price,
                    StockQty = qty,
                    CategoryId = catId
                });
                Console.WriteLine("Товар добавлен!");
                break;

            case "3":
                Console.Write("Название товара: ");
                var search = Console.ReadLine() ?? "";
                foreach (var p in await db.FindByNameAsync(search))
                    Console.WriteLine($"{p.Id}. {p.Name} [{p.CategoryName}] — {p.Price} руб.");
                break;

            case "4":
                Console.Write("Цена ОТ: ");
                decimal.TryParse(Console.ReadLine(), out var min);
                Console.Write("Цена ДО: ");
                decimal.TryParse(Console.ReadLine(), out var max);
                foreach (var p in await db.FindByPriceRangeAsync(min, max))
                    Console.WriteLine($"{p.Id}. {p.Name} [{p.CategoryName}] — {p.Price} руб.");
                break;

            case "5":
                Console.Write("ID категории (1-Смартфоны, 2-Ноутбуки, 3-Аудио, 4-Аксессуары): ");
                int.TryParse(Console.ReadLine(), out var cId);
                foreach (var p in await db.FindByCategoryAsync(cId))
                    Console.WriteLine($"{p.Id}. {p.Name} — {p.Price} руб. (ост: {p.StockQty})");
                break;

            case "6":
                Console.Write("ID заказа: ");
                int.TryParse(Console.ReadLine(), out var orderId);
                var lines = await db.GetOrderDetailsAsync(orderId);
                foreach (var l in lines)
                    Console.WriteLine($"Заказ #{l.OrderId} | Клиент: {l.CustomerName} | Товар: {l.ProductName} x{l.Quantity} = {l.Total} руб.");
                break;

            case "7":
                Console.Write("ID клиента (1-5): ");
                int.TryParse(Console.ReadLine(), out var custId);
                Console.Write("ID товара: ");
                int.TryParse(Console.ReadLine(), out var prodId);
                Console.Write("Количество: ");
                int.TryParse(Console.ReadLine(), out var count);
                await db.CreateOrderAsync(custId, prodId, count);
                Console.WriteLine("Заказ оформлен!");
                break;

            case "8":
                foreach (var top in await db.GetTopProductsAsync())
                    Console.WriteLine($"{top.Name} — продано {top.SoldQty} шт. на сумму {top.Revenue} руб.");
                break;

            case "0":
                return;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Ошибка: {ex.Message}");
    }
}