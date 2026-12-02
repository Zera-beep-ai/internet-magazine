public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Sku { get; set; } = "";
    public decimal Price { get; set; }
    public int StockQty { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
}

public class OrderLineDto
{
    public int OrderId { get; set; }
    public string CustomerName { get; set; } = "";
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Total { get; set; }
}

public class TopProductDto
{
    public string Name { get; set; } = "";
    public int SoldQty { get; set; }
    public decimal Revenue { get; set; }
}