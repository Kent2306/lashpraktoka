namespace ShoeStoreApp;

public sealed class Product
{
    public string Article { get; set; } = "";
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Price { get; set; }
    public string Supplier { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Discount { get; set; }
    public int Stock { get; set; }
    public string Description { get; set; } = "";
    public string Photo { get; set; } = "";
}

public sealed class AppUser
{
    public string Role { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Login { get; set; } = "";
    public string Password { get; set; } = "";
}

public sealed class OrderItem
{
    public string ProductArticle { get; set; } = "";
    public int Quantity { get; set; }
}

public sealed class Order
{
    public int Number { get; set; }
    public List<OrderItem> Items { get; set; } = [];
    public DateTime OrderDate { get; set; }
    public DateTime DeliveryDate { get; set; }
    public int PickupPointId { get; set; }
    public string ClientName { get; set; } = "";
    public string ReceiptCode { get; set; } = "";
    public string Status { get; set; } = "";
}

public sealed class PickupPoint
{
    public int Id { get; set; }
    public string Address { get; set; } = "";
}

public sealed class StoreData
{
    public List<Product> Products { get; set; } = [];
    public List<AppUser> Users { get; set; } = [];
    public List<Order> Orders { get; set; } = [];
    public List<PickupPoint> PickupPoints { get; set; } = [];
}
