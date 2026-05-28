namespace ShoeStoreApp;

public sealed class MerchandiseItem
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string Measure { get; set; } = "";
    public decimal Cost { get; set; }
    public string Vendor { get; set; } = "";
    public string Producer { get; set; } = "";
    public string Type { get; set; } = "";
    public decimal SalePercent { get; set; }
    public int QuantityOnHand { get; set; }
    public string Details { get; set; } = "";
    public string ImageFile { get; set; } = "";
}

public sealed class SystemAccount
{
    public string AccessLevel { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Username { get; set; } = "";
    public string Passcode { get; set; } = "";
}

public sealed class PurchaseItem
{
    public string ProductCode { get; set; } = "";
    public int Amount { get; set; }
}

public sealed class PurchaseOrder
{
    public int Id { get; set; }
    public List<PurchaseItem> LineItems { get; set; } = new List<PurchaseItem>();
    public DateTime DateCreated { get; set; }
    public DateTime DateDelivered { get; set; }
    public int PickupLocationId { get; set; }
    public string Customer { get; set; } = "";
    public string ConfirmationCode { get; set; } = "";
    public string State { get; set; } = "";
}

public sealed class DropOffLocation
{
    public int LocationId { get; set; }
    public string FullAddress { get; set; } = "";
}

public sealed class ApplicationDatabase
{
    public List<MerchandiseItem> Inventory { get; set; } = new List<MerchandiseItem>();
    public List<SystemAccount> Accounts { get; set; } = new List<SystemAccount>();
    public List<PurchaseOrder> Transactions { get; set; } = new List<PurchaseOrder>();
    public List<DropOffLocation> DropOffSpots { get; set; } = new List<DropOffLocation>();
}