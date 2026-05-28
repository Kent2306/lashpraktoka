using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShoeStoreApp;

public sealed class DataStore
{
    private readonly string _dataPath;
    private readonly string _importPath;
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public StoreData Data { get; private set; } = new();

    public DataStore()
    {
        var root = AppContext.BaseDirectory;
        _dataPath = Path.Combine(root, "Data", "store.json");
        _importPath = Path.Combine(root, "import");
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    // Ensure there are themed assets in the import folder (icon, logo, placeholder)
    private void EnsureThemedAssets()
    {
        try
        {
            Directory.CreateDirectory(_importPath);
            var png = ImportFile("Icon.png");
            var ico = ImportFile("Icon.ico");
            var logo = ImportFile("logo.png");
            var placeholder = ImportFile("placeholder.png");

            if (!File.Exists(png)) CreatePng(png, drawCircle: true, text: "");
            if (!File.Exists(logo)) CreatePng(logo, drawCircle: false, text: "МОб");
            if (!File.Exists(placeholder)) CreatePng(placeholder, drawCircle: false, text: "Фото");
            if (!File.Exists(ico)) CreateIco(ico);
        }
        catch
        {
            // best-effort, don't block loading on asset generation
        }
    }

    private void CreatePng(string path, bool drawCircle = true, string text = "")
    {
        using var bmp = new Bitmap(256, 256);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(247, 244, 250));

        var accent = Color.FromArgb(120, 72, 170);
        if (drawCircle)
        {
            using var brush = new SolidBrush(accent);
            g.FillEllipse(brush, 32, 32, 192, 192);
        }
        else
        {
            using var brush = new SolidBrush(accent);
            var rect = new Rectangle(24, 48, 208, 160);
            using var gpath = CreateRoundedRectanglePath(rect, 20);
            g.FillPath(brush, gpath);
        }

        if (!string.IsNullOrEmpty(text))
        {
            using var font = new Font("Segoe UI", 48F, FontStyle.Bold, GraphicsUnit.Pixel);
            using var brush = new SolidBrush(Color.White);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.DrawString(text, font, brush, new RectangleF(0, 0, 256, 256), sf);
        }
        bmp.Save(path, ImageFormat.Png);
    }

    private static GraphicsPath CreateRoundedRectanglePath(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2;
        var arc = new Rectangle(rect.Location, new Size(diameter, diameter));

        // top-left
        path.AddArc(arc, 180, 90);
        // top-right
        arc.X = rect.Right - diameter;
        path.AddArc(arc, 270, 90);
        // bottom-right
        arc.Y = rect.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        // bottom-left
        arc.X = rect.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    private void CreateIco(string path)
    {
        using var bmp = new Bitmap(64, 64);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(0, 0, 0, 0));
        using var brush = new SolidBrush(Color.FromArgb(120, 72, 170));
        g.FillEllipse(brush, 4, 4, 56, 56);

        var hIcon = bmp.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(hIcon);
            using var fs = File.Open(path, FileMode.Create);
            icon.Save(fs);
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    public void Load()
    {
        if (File.Exists(_dataPath))
        {
            var json = File.ReadAllText(_dataPath);
            Data = JsonSerializer.Deserialize<StoreData>(json) ?? new StoreData();
            // Remove other administrator accounts but keep non-admin users.
            Data.Users = Data.Users
                .Where(u => !((u.Role ?? string.Empty).Contains("Администратор", StringComparison.OrdinalIgnoreCase)))
                .ToList();
            // Ensure admin account exists with requested credentials
            if (!Data.Users.Any(u => string.Equals(u.Login, "admin", StringComparison.OrdinalIgnoreCase) && u.Password == "1234"))
            {
                Data.Users.Add(new AppUser { Role = "Администратор", FullName = "Администратор", Login = "admin", Password = "1234" });
            }
            // persist change
            // replace orders with four constructed orders
            ReplaceOrdersWithFour();
            Save();
            return;
        }

        // Ensure import folder and themed assets exist before importing initial data
        EnsureThemedAssets();

        Data = ImportInitialData();
        // Remove other administrator accounts but keep non-admin users from imported data
        Data.Users = Data.Users
            .Where(u => !((u.Role ?? string.Empty).Contains("Администратор", StringComparison.OrdinalIgnoreCase)))
            .ToList();
        if (!Data.Users.Any(u => string.Equals(u.Login, "admin", StringComparison.OrdinalIgnoreCase) && u.Password == "1234"))
        {
            Data.Users.Add(new AppUser { Role = "Администратор", FullName = "Администратор", Login = "admin", Password = "1234" });
        }
        // replace orders with four constructed orders
        ReplaceOrdersWithFour();
        Save();
    }

    // Build exactly 4 orders from available products/pickup points/users
    private void ReplaceOrdersWithFour()
    {
        try
        {
            var products = Data.Products ?? new List<Product>();
            var pickups = Data.PickupPoints ?? new List<PickupPoint>();
            var client = Data.Users.FirstOrDefault(u => !(u.Role ?? string.Empty).Contains("Администратор", StringComparison.OrdinalIgnoreCase))?.FullName ?? "Клиент";

            var newOrders = new List<Order>();
            // take up to 8 products and group into 4 orders (2 items each)
            var selected = products.Take(8).ToList();
            for (int i = 0; i < 4; i++)
            {
                var items = new List<OrderItem>();
                var p1 = selected.ElementAtOrDefault(i * 2);
                var p2 = selected.ElementAtOrDefault(i * 2 + 1);
                if (p1 is not null) items.Add(new OrderItem { ProductArticle = p1.Article, Quantity = 1 + i });
                if (p2 is not null) items.Add(new OrderItem { ProductArticle = p2.Article, Quantity = 1 + i });

                var orderDate = DateTime.Today.AddDays(-i * 3);
                var delivery = orderDate.AddDays(7 + i);
                var pickupId = pickups.FirstOrDefault()?.Id ?? 1;

                newOrders.Add(new Order
                {
                    Number = i + 1,
                    Items = items,
                    OrderDate = orderDate,
                    DeliveryDate = delivery,
                    PickupPointId = pickupId,
                    ClientName = client,
                    ReceiptCode = (900 + i).ToString(),
                    Status = i % 2 == 0 ? "Завершен" : "Новый"
                });
            }

            Data.Orders = newOrders;
        }
        catch
        {
            // ignore and keep existing orders on failure
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_dataPath)!);
        File.WriteAllText(_dataPath, JsonSerializer.Serialize(Data, _jsonOptions));
    }

    public string ImportFile(string fileName) => Path.Combine(_importPath, fileName);

    public AppUser? Authenticate(string login, string password)
    {
        return Data.Users.FirstOrDefault(u =>
            string.Equals(u.Login, login, StringComparison.OrdinalIgnoreCase) &&
            u.Password == password);
    }

    private StoreData ImportInitialData()
    {
        var data = new StoreData();

        foreach (var row in ReadSheet(ImportFile("Tovar.xlsx")).Skip(1))
        {
            if (row.Count < 11 || string.IsNullOrWhiteSpace(row[0])) continue;
            data.Products.Add(new Product
            {
                Article = row[0],
                Name = row[1],
                Unit = row[2],
                Price = ToDecimal(row[3]),
                Supplier = row[4],
                Manufacturer = row[5],
                Category = row[6],
                Discount = ToDecimal(row[7]),
                Stock = ToInt(row[8]),
                Description = row[9],
                Photo = row[10]
            });
        }

        foreach (var row in ReadSheet(ImportFile("user_import.xlsx")).Skip(1))
        {
            if (row.Count < 4 || string.IsNullOrWhiteSpace(row[2])) continue;
            data.Users.Add(new AppUser { Role = row[0], FullName = row[1], Login = row[2], Password = row[3] });
        }

        var pointId = 1;
        foreach (var row in ReadSheet(ImportFile("Пункты выдачи_import.xlsx")))
        {
            if (row.Count == 0 || string.IsNullOrWhiteSpace(row[0])) continue;
            data.PickupPoints.Add(new PickupPoint { Id = pointId++, Address = row[0] });
        }

        foreach (var row in ReadSheet(ImportFile("Заказ_import.xlsx")).Skip(1))
        {
            if (row.Count < 8 || !int.TryParse(row[0], out var number)) continue;
            data.Orders.Add(new Order
            {
                Number = number,
                Items = ParseItems(row[1]),
                OrderDate = ToDate(row[2]),
                DeliveryDate = ToDate(row[3]),
                PickupPointId = ToInt(row[4]),
                ClientName = row[5],
                ReceiptCode = row[6],
                Status = row[7]
            });
        }

        return data;
    }

    private static List<OrderItem> ParseItems(string source)
    {
        var parts = source.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var items = new List<OrderItem>();
        for (var i = 0; i + 1 < parts.Length; i += 2)
        {
            items.Add(new OrderItem { ProductArticle = parts[i], Quantity = ToInt(parts[i + 1]) });
        }

        return items;
    }

    private static List<List<string>> ReadSheet(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        var sharedStrings = ReadSharedStrings(archive);
        var sheetEntry = archive.GetEntry("xl/worksheets/sheet1.xml") ?? throw new FileNotFoundException("sheet1.xml", path);
        using var stream = sheetEntry.Open();
        var document = XDocument.Load(stream);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

        return document.Descendants(ns + "row")
            .Select(row =>
            {
                var values = new List<string>();
                foreach (var cell in row.Elements(ns + "c"))
                {
                    var refName = cell.Attribute("r")?.Value ?? "A";
                    var column = ColumnIndex(refName);
                    while (values.Count <= column) values.Add("");

                    var value = cell.Element(ns + "v")?.Value ?? "";
                    if (cell.Attribute("t")?.Value == "s" && int.TryParse(value, out var sharedIndex))
                    {
                        value = sharedIndex >= 0 && sharedIndex < sharedStrings.Count ? sharedStrings[sharedIndex] : "";
                    }

                    values[column] = value.Trim();
                }

                return values;
            })
            .ToList();
    }

    private static List<string> ReadSharedStrings(ZipArchive archive)
    {
        var entry = archive.GetEntry("xl/sharedStrings.xml");
        if (entry is null) return [];

        using var stream = entry.Open();
        var document = XDocument.Load(stream);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        return document.Descendants(ns + "si")
            .Select(si => string.Concat(si.Descendants(ns + "t").Select(t => t.Value)))
            .ToList();
    }

    private static int ColumnIndex(string reference)
    {
        var result = 0;
        foreach (var ch in reference.TakeWhile(char.IsLetter))
        {
            result = result * 26 + ch - 'A' + 1;
        }

        return Math.Max(0, result - 1);
    }

    private static decimal ToDecimal(string value)
    {
        return decimal.TryParse(value.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var result) ? result : 0M;
    }

    private static int ToInt(string value)
    {
        return int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var result) ? result : 0;
    }

    private static DateTime ToDate(string value)
    {
        if (double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var serial))
        {
            return DateTime.FromOADate(serial);
        }

        return DateTime.TryParse(value, CultureInfo.GetCultureInfo("ru-RU"), DateTimeStyles.None, out var date)
            ? date
            : DateTime.Today;
    }
}
