using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Xml;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShoeStoreApp;

public sealed class ShopDataCore
{
    private readonly string _appDataDirectory;
    private readonly string _externalAssetsDirectory;
    private readonly JsonSerializerOptions _jsonSettings = new() { WriteIndented = true };

    public StoreData CurrentStore { get; private set; } = new();

    public ShopDataCore()
    {
        var baseDirectory = AppContext.BaseDirectory;
        _appDataDirectory = Path.Combine(baseDirectory, "Data");
        _externalAssetsDirectory = Path.Combine(baseDirectory, "import");
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

   

    public void Initialize()
    {
        string storeFilePath = Path.Combine(_appDataDirectory, "store.json");

        if (File.Exists(storeFilePath))
        {
            string existingJson = File.ReadAllText(storeFilePath);
            CurrentStore = JsonSerializer.Deserialize<StoreData>(existingJson) ?? new StoreData();
            RemoveAllAdminUsersExceptDefault();
            ComposeSampleOrders();
            Persist();
            return;
        }

        PrepareAssetFolder();
        CurrentStore = ExtractInitialDataFromExcels();
        RemoveAllAdminUsersExceptDefault();
        ComposeSampleOrders();
        Persist();
    }

    public void Persist()
    {
        Directory.CreateDirectory(_appDataDirectory);
        string json = JsonSerializer.Serialize(CurrentStore, _jsonSettings);
        File.WriteAllText(Path.Combine(_appDataDirectory, "store.json"), json);
    }

    public string GetImportPath(string fileName) => Path.Combine(_externalAssetsDirectory, fileName);

    public AppUser? ValidateUser(string login, string password)
    {
        return CurrentStore.Users.FirstOrDefault(user =>
            string.Equals(user.Login, login, StringComparison.OrdinalIgnoreCase) &&
            user.Password == password);
    }

   

    private void PrepareAssetFolder()
    {
        try
        {
            Directory.CreateDirectory(_externalAssetsDirectory);
            string iconPng = GetImportPath("Icon.png");
            string iconIco = GetImportPath("Icon.ico");
            string logoPng = GetImportPath("logo.png");
            string placeholderPng = GetImportPath("placeholder.png");

            if (!File.Exists(iconPng)) DrawPngImage(iconPng, useEllipse: true, label: "");
            if (!File.Exists(logoPng)) DrawPngImage(logoPng, useEllipse: false, label: "МОб");
            if (!File.Exists(placeholderPng)) DrawPngImage(placeholderPng, useEllipse: false, label: "Фото");
            if (!File.Exists(iconIco)) CreateIconFile(iconIco);
        }
        catch
        {
            // Не прерываем загрузку при ошибках генерации изображений
        }
    }

    private void DrawPngImage(string targetPath, bool useEllipse, string label)
    {
        using var bitmap = new Bitmap(256, 256);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.FromArgb(247, 244, 250));

        Color themeColor = Color.FromArgb(120, 72, 170);

        if (useEllipse)
        {
            using var solidBrush = new SolidBrush(themeColor);
            graphics.FillEllipse(solidBrush, 32, 32, 192, 192);
        }
        else
        {
            using var solidBrush = new SolidBrush(themeColor);
            var rectangle = new Rectangle(24, 48, 208, 160);
            using var roundedPath = BuildRoundedRectangle(rectangle, 20);
            graphics.FillPath(solidBrush, roundedPath);
        }

        if (!string.IsNullOrEmpty(label))
        {
            using var font = new Font("Segoe UI", 48F, FontStyle.Bold, GraphicsUnit.Pixel);
            using var brush = new SolidBrush(Color.White);
            var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            graphics.DrawString(label, font, brush, new RectangleF(0, 0, 256, 256), format);
        }

        bitmap.Save(targetPath, ImageFormat.Png);
    }

    private GraphicsPath BuildRoundedRectangle(Rectangle rect, int cornerRadius)
    {
        var path = new GraphicsPath();
        int diameter = cornerRadius * 2;
        var cornerRect = new Rectangle(rect.Location, new Size(diameter, diameter));

        path.AddArc(cornerRect, 180, 90);
        cornerRect.X = rect.Right - diameter;
        path.AddArc(cornerRect, 270, 90);
        cornerRect.Y = rect.Bottom - diameter;
        path.AddArc(cornerRect, 0, 90);
        cornerRect.X = rect.Left;
        path.AddArc(cornerRect, 90, 90);
        path.CloseFigure();

        return path;
    }

    private void CreateIconFile(string destination)
    {
        using var bitmap = new Bitmap(64, 64);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);
        using var brush = new SolidBrush(Color.FromArgb(120, 72, 170));
        graphics.FillEllipse(brush, 4, 4, 56, 56);

        IntPtr handle = bitmap.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(handle);
            using var stream = File.Open(destination, FileMode.Create);
            icon.Save(stream);
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    private void RemoveAllAdminUsersExceptDefault()
    {
        var allUsers = CurrentStore.Users;
        var nonAdmins = allUsers
            .Where(u => !(u.Role ?? string.Empty).Contains("Администратор", StringComparison.OrdinalIgnoreCase))
            .ToList();

        bool hasDefaultAdmin = nonAdmins.Any(u =>
            string.Equals(u.Login, "admin", StringComparison.OrdinalIgnoreCase) && u.Password == "1234");

        if (!hasDefaultAdmin)
        {
            nonAdmins.Add(new AppUser
            {
                Role = "Администратор",
                FullName = "Администратор",
                Login = "admin",
                Password = "1234"
            });
        }

        CurrentStore.Users = nonAdmins;
    }

    private void ComposeSampleOrders()
    {
        try
        {
            var productList = CurrentStore.Products ?? new List<Product>();
            var pickupPoints = CurrentStore.PickupPoints ?? new List<PickupPoint>();
            var firstClient = CurrentStore.Users
                .FirstOrDefault(u => !(u.Role ?? string.Empty).Contains("Администратор", StringComparison.OrdinalIgnoreCase))
                ?.FullName ?? "Клиент";

            var demoOrders = new List<Order>();
            var chosenProducts = productList.Take(8).ToList();

            for (int i = 0; i < 4; i++)
            {
                var orderItems = new List<OrderItem>();
                var firstProduct = chosenProducts.ElementAtOrDefault(i * 2);
                var secondProduct = chosenProducts.ElementAtOrDefault(i * 2 + 1);

                if (firstProduct != null)
                    orderItems.Add(new OrderItem { ProductArticle = firstProduct.Article, Quantity = 1 + i });
                if (secondProduct != null)
                    orderItems.Add(new OrderItem { ProductArticle = secondProduct.Article, Quantity = 1 + i });

                DateTime orderDate = DateTime.Today.AddDays(-i * 3);
                DateTime deliveryDate = orderDate.AddDays(7 + i);
                int pickupId = pickupPoints.FirstOrDefault()?.Id ?? 1;

                demoOrders.Add(new Order
                {
                    Number = i + 1,
                    Items = orderItems,
                    OrderDate = orderDate,
                    DeliveryDate = deliveryDate,
                    PickupPointId = pickupId,
                    ClientName = firstClient,
                    ReceiptCode = (900 + i).ToString(),
                    Status = i % 2 == 0 ? "Завершен" : "Новый"
                });
            }

            CurrentStore.Orders = demoOrders;
        }
        catch
        {
            // Сохраняем существующие заказы при ошибке
        }
    }

    private StoreData ExtractInitialDataFromExcels()
    {
        var freshData = new StoreData();

        // Товары
        var productRows = ParseExcelSheet(GetImportPath("Tovar.xlsx"));
        foreach (var row in productRows.Skip(1))
        {
            if (row.Count < 11 || string.IsNullOrWhiteSpace(row[0])) continue;
            freshData.Products.Add(new Product
            {
                Article = row[0],
                Name = row[1],
                Unit = row[2],
                Price = ConvertToDecimal(row[3]),
                Supplier = row[4],
                Manufacturer = row[5],
                Category = row[6],
                Discount = ConvertToDecimal(row[7]),
                Stock = ConvertToInteger(row[8]),
                Description = row[9],
                Photo = row[10]
            });
        }

        // Пользователи
        var userRows = ParseExcelSheet(GetImportPath("user_import.xlsx"));
        foreach (var row in userRows.Skip(1))
        {
            if (row.Count < 4 || string.IsNullOrWhiteSpace(row[2])) continue;
            freshData.Users.Add(new AppUser
            {
                Role = row[0],
                FullName = row[1],
                Login = row[2],
                Password = row[3]
            });
        }

        // Пункты выдачи
        int nextId = 1;
        var pickupRows = ParseExcelSheet(GetImportPath("Пункты выдачи_import.xlsx"));
        foreach (var row in pickupRows)
        {
            if (row.Count == 0 || string.IsNullOrWhiteSpace(row[0])) continue;
            freshData.PickupPoints.Add(new PickupPoint { Id = nextId++, Address = row[0] });
        }

        // Заказы
        var orderRows = ParseExcelSheet(GetImportPath("Заказ_import.xlsx"));
        foreach (var row in orderRows.Skip(1))
        {
            if (row.Count < 8 || !int.TryParse(row[0], out var orderNumber)) continue;
            freshData.Orders.Add(new Order
            {
                Number = orderNumber,
                Items = ConvertToOrderItems(row[1]),
                OrderDate = ConvertToDateTime(row[2]),
                DeliveryDate = ConvertToDateTime(row[3]),
                PickupPointId = ConvertToInteger(row[4]),
                ClientName = row[5],
                ReceiptCode = row[6],
                Status = row[7]
            });
        }

        return freshData;
    }

    private List<OrderItem> ConvertToOrderItems(string source)
    {
        var segments = source.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var items = new List<OrderItem>();
        for (int i = 0; i + 1 < segments.Length; i += 2)
        {
            items.Add(new OrderItem
            {
                ProductArticle = segments[i],
                Quantity = ConvertToInteger(segments[i + 1])
            });
        }
        return items;
    }

    private List<List<string>> ParseExcelSheet(string filePath)
    {
        using var zipArchive = ZipFile.OpenRead(filePath);
        var sharedTexts = ExtractSharedStrings(zipArchive);
        var workbookEntry = zipArchive.GetEntry("xl/worksheets/sheet1.xml")
            ?? throw new FileNotFoundException("Не найден лист sheet1.xml", filePath);

        using var sheetStream = workbookEntry.Open();
        var xmlDoc = new XmlDocument();
        xmlDoc.Load(sheetStream);
        XmlNamespaceManager nsMgr = new XmlNamespaceManager(xmlDoc.NameTable);
        nsMgr.AddNamespace("sp", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");

        var rows = xmlDoc.SelectNodes("//sp:row", nsMgr);
        var result = new List<List<string>>();

        if (rows != null)
        {
            foreach (XmlNode rowNode in rows)
            {
                var rowValues = new List<string>();
                var cells = rowNode.SelectNodes("sp:c", nsMgr);
                if (cells != null)
                {
                    foreach (XmlNode cell in cells)
                    {
                        string cellRef = cell.Attributes?["r"]?.Value ?? "A";
                        int colIndex = ComputeColumnIndex(cellRef);
                        while (rowValues.Count <= colIndex) rowValues.Add("");

                        var valueNode = cell.SelectSingleNode("sp:v", nsMgr);
                        string rawValue = valueNode?.InnerText ?? "";
                        if (cell.Attributes?["t"]?.Value == "s" && int.TryParse(rawValue, out int sharedIdx))
                        {
                            rawValue = (sharedIdx >= 0 && sharedIdx < sharedTexts.Count) ? sharedTexts[sharedIdx] : "";
                        }

                        rowValues[colIndex] = rawValue.Trim();
                    }
                }
                result.Add(rowValues);
            }
        }

        return result;
    }

    private List<string> ExtractSharedStrings(ZipArchive archive)
    {
        var entry = archive.GetEntry("xl/sharedStrings.xml");
        if (entry == null) return new List<string>();

        using var stream = entry.Open();
        var xmlDoc = new XmlDocument();
        xmlDoc.Load(stream);
        XmlNamespaceManager nsMgr = new XmlNamespaceManager(xmlDoc.NameTable);
        nsMgr.AddNamespace("sp", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");

        var stringNodes = xmlDoc.SelectNodes("//sp:si", nsMgr);
        var stringsList = new List<string>();
        if (stringNodes != null)
        {
            foreach (XmlNode si in stringNodes)
            {
                var textNodes = si.SelectNodes(".//sp:t", nsMgr);
                string combined = string.Empty;
                if (textNodes != null)
                {
                    foreach (XmlNode tNode in textNodes)
                        combined += tNode.InnerText;
                }
                stringsList.Add(combined);
            }
        }
        return stringsList;
    }

    private static int ComputeColumnIndex(string cellReference)
    {
        int index = 0;
        foreach (char ch in cellReference.TakeWhile(char.IsLetter))
        {
            index = index * 26 + (ch - 'A' + 1);
        }
        return Math.Max(0, index - 1);
    }

    private static decimal ConvertToDecimal(string input)
    {
        return decimal.TryParse(input.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var value) ? value : 0m;
    }

    private static int ConvertToInteger(string input)
    {
        return int.TryParse(input, NumberStyles.Any, CultureInfo.InvariantCulture, out var value) ? value : 0;
    }

    private static DateTime ConvertToDateTime(string input)
    {
        if (double.TryParse(input, NumberStyles.Any, CultureInfo.InvariantCulture, out var oaDate))
        {
            return DateTime.FromOADate(oaDate);
        }
        return DateTime.TryParse(input, CultureInfo.GetCultureInfo("ru-RU"), DateTimeStyles.None, out var date)
            ? date
            : DateTime.Today;
    }
}