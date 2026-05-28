using System.ComponentModel;

namespace ShoeStoreApp;

public sealed class MainForm : Form
{
    private readonly DataStore _store;
    private readonly AppUser? _user;
    private readonly DataGridView _productsGrid = Grid();
    private readonly DataGridView _ordersGrid = Grid();
    private readonly TextBox _searchBox = new() { Width = 220, PlaceholderText = "Поиск" };
    private readonly ComboBox _categoryBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly ComboBox _sortBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };

    public MainForm(DataStore store, AppUser? user)
    {
        _store = store;
        _user = user;

        Text = "OOO \"Твой Шаг\" - информационная система";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(980, 620);
        BackColor = Color.FromArgb(247, 244, 250); // light lavender background for a web-like look
        Icon = LoadAppIcon();

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(Header(), 0, 0);
        root.Controls.Add(Tabs(), 0, 1);
        Controls.Add(root);

        ConfigureProducts();
        ConfigureOrders();
        RefreshProducts();
        RefreshOrders();
    }

    private Control Header()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(88, 24, 69), Padding = new Padding(18, 12, 18, 12) };
        var logo = new PictureBox { ImageLocation = _store.ImportFile("Icon.png"), SizeMode = PictureBoxSizeMode.Zoom, Width = 90, Dock = DockStyle.Left };
        var title = new Label
        {
            Text = "OOO \"Твой Шаг\"",
            Dock = DockStyle.Left,
            AutoSize = false,
            Width = 420,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 20F, FontStyle.Bold),
            ForeColor = Color.White
        };
        var userText = _user is null ? "Гость" : $"{_user.FullName} ({_user.Role})";
        var info = new Label { Text = userText, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 11F), ForeColor = Color.White };
        panel.Controls.Add(info);
        panel.Controls.Add(title);
        panel.Controls.Add(logo);
        return panel;
    }

    private TabControl Tabs()
    {
        var tabs = new TabControl { Dock = DockStyle.Fill, BackColor = BackColor };
        tabs.TabPages.Add(new TabPage("Товары") { BackColor = BackColor, Controls = { ProductsPage() } });

        if (CanViewOrders)
        {
            tabs.TabPages.Add(new TabPage("Заказы") { BackColor = BackColor, Controls = { OrdersPage() } });
        }

        return tabs;
    }

    private Control ProductsPage()
    {
        var page = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, Padding = new Padding(12) };
        page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.Controls.Add(ProductToolbar(), 0, 0);
        page.Controls.Add(_productsGrid, 0, 1);
        return page;
    }

    private FlowLayoutPanel ProductToolbar()
    {
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };

        // toolbar controls (search, category, sort) added below

        if (CanFilterProducts)
        {
            _categoryBox.Items.Add("Все категории");
            foreach (var category in _store.Data.Products.Select(p => p.Category).Distinct().Order())
            {
                _categoryBox.Items.Add(category);
            }
            _categoryBox.SelectedIndex = 0;

            // style search and selects to match theme
            _searchBox.BackColor = Color.White;
            _searchBox.ForeColor = Color.FromArgb(48, 18, 60);
            _searchBox.Font = new Font("Segoe UI", 10F);

            _categoryBox.FlatStyle = FlatStyle.Flat;
            _categoryBox.BackColor = Color.White;
            _categoryBox.ForeColor = Color.FromArgb(48, 18, 60);
            _categoryBox.Font = new Font("Segoe UI", 10F);

            _sortBox.FlatStyle = FlatStyle.Flat;
            _sortBox.BackColor = Color.White;
            _sortBox.ForeColor = Color.FromArgb(48, 18, 60);
            _sortBox.Font = new Font("Segoe UI", 10F);

            _sortBox.Items.AddRange(["Без сортировки", "Цена по возрастанию", "Цена по убыванию"]);
            _sortBox.SelectedIndex = 0;

            _searchBox.TextChanged += (_, _) => RefreshProducts();
            _categoryBox.SelectedIndexChanged += (_, _) => RefreshProducts();
            _sortBox.SelectedIndexChanged += (_, _) => RefreshProducts();

            toolbar.Controls.AddRange(new Control[] { _searchBox, _categoryBox, _sortBox });
        }

        if (IsAdmin)
        {
            var add = AccentButton("Добавить товар");
            var edit = new Button { Text = "Редактировать", Height = 34, Width = 140, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(110, 52, 148), ForeColor = Color.White };
            var delete = new Button { Text = "Удалить", Height = 34, Width = 100, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(160, 80, 180), ForeColor = Color.White };
            add.Click += (_, _) => EditProduct(null);
            edit.Click += (_, _) => EditSelectedProduct();
            delete.Click += (_, _) => DeleteSelectedProduct();
            toolbar.Controls.AddRange(new Control[] { add, edit, delete });
        }

        return toolbar;
    }

    private Control OrdersPage()
    {
        var page = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, Padding = new Padding(12) };
        page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        if (IsAdmin)
        {
            var add = AccentButton("Добавить заказ");
            var edit = new Button { Text = "Редактировать", Height = 34, Width = 140, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(110, 52, 148), ForeColor = Color.White };
            var delete = new Button { Text = "Удалить", Height = 34, Width = 100, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(160, 80, 180), ForeColor = Color.White };
            add.Click += (_, _) => EditOrder(null);
            edit.Click += (_, _) => EditSelectedOrder();
            delete.Click += (_, _) => DeleteSelectedOrder();
            toolbar.Controls.AddRange([add, edit, delete]);
        }

        page.Controls.Add(toolbar, 0, 0);
        page.Controls.Add(_ordersGrid, 0, 1);
        return page;
    }

   private void InitializeProductGridView()
{
    _productsGrid.AutoGenerateColumns = false;
    
    var builder = new ProductGridBuilder(_productsGrid);
    builder
        .AddColumn("Article", "Артикул", 90)
        .AddColumn("Name", "Название", 130)
        .AddColumn("Category", "Категория", 130)
        .AddColumn("Price", "Цена", 80)
        .AddColumn("Stock", "Кол-во", 90)
        .AddColumn("Supplier", "Поставщик", 120)
        .AddColumn("Manufacturer", "Компания", 130)
        .AddColumn("Description", "Описание", 320);
    
    _productsGrid.RowPrePaint += (grid, args) =>
    {
        var currentRow = _productsGrid.Rows[args.RowIndex];
        var currentProduct = currentRow.DataBoundItem as Product;
        
        if (currentProduct?.Discount > 15)
        {
            var style = currentRow.DefaultCellStyle;
            style.BackColor = Color.FromArgb(46, 139, 87);
            style.ForeColor = Color.White;
        }
    };
}

public class ProductGridBuilder
{
    private DataGridView _grid;
    
    public ProductGridBuilder(DataGridView grid) => _grid = grid;
    
    public ProductGridBuilder AddColumn(string field, string title, int width)
    {
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = field,
            HeaderText = title,
            Width = width
        });
        return this;
    }
}
        };
        // header style
        _productsGrid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Header;
        _productsGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _productsGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _productsGrid.DefaultCellStyle.Font = Theme.RegularFont;
        _productsGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(252, 250, 254);
        _productsGrid.DefaultCellStyle.SelectionBackColor = Theme.Accent;
        _productsGrid.DefaultCellStyle.SelectionForeColor = Color.White;
        _productsGrid.DoubleClick += (_, _) =>
        {
            if (_productsGrid.CurrentRow?.DataBoundItem is Product p) ShowProductImage(p);
        };
    }

    private void ConfigureOrders()
    {
        _ordersGrid.AutoGenerateColumns = false;
        _ordersGrid.Columns.Add(TextColumn("Number", "Номер", 70));
        _ordersGrid.Columns.Add(TextColumn("OrderDateText", "Дата заказа", 110));
        _ordersGrid.Columns.Add(TextColumn("DeliveryDateText", "Дата доставки", 120));
        _ordersGrid.Columns.Add(TextColumn("PickupAddress", "Пункт выдачи", 260));
        _ordersGrid.Columns.Add(TextColumn("ClientName", "Клиент", 220));
        _ordersGrid.Columns.Add(TextColumn("ReceiptCode", "Код", 70));
        _ordersGrid.Columns.Add(TextColumn("Status", "Статус", 110));
        _ordersGrid.Columns.Add(TextColumn("ItemsText", "Состав заказа", 360));
        _ordersGrid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Header;
        _ordersGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _ordersGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _ordersGrid.DefaultCellStyle.Font = Theme.RegularFont;
        _ordersGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(252, 250, 254);
        _ordersGrid.DefaultCellStyle.SelectionBackColor = Theme.Accent;
        _ordersGrid.DefaultCellStyle.SelectionForeColor = Color.White;
        _ordersGrid.DoubleClick += (_, _) => EditSelectedOrder();
    }

    // preview disabled (ProductsGrid_MouseMove removed; double-click now shows image)
    private void ShowProductImage(Product product)
    {
        try
        {
            var imgPath = Path.Combine(AppContext.BaseDirectory, "import", product.Photo ?? "");
            if (!File.Exists(imgPath)) imgPath = Path.Combine(AppContext.BaseDirectory, "import", "placeholder.png");

            using var imgStream = File.OpenRead(imgPath);
            using var bmp = new Bitmap(imgStream);
            var form = new Form
            {
                Text = product.Name,
                StartPosition = FormStartPosition.CenterParent,
                Size = new Size(Math.Min(bmp.Width + 40, 900), Math.Min(bmp.Height + 80, 700)),
                BackColor = Theme.Background
            };
            var pb = new PictureBox { Dock = DockStyle.Fill, Image = new Bitmap(bmp), SizeMode = PictureBoxSizeMode.Zoom };
            form.Controls.Add(pb);
            form.ShowDialog(this);
            pb.Image?.Dispose();
            form.Dispose();
        }
        catch
        {
            MessageBox.Show("Не удалось загрузить изображение.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }



    private void RefreshProducts()
    {
        IEnumerable<Product> products = _store.Data.Products;
        if (CanFilterProducts)
        {
            var search = _searchBox.Text.Trim();
            if (search.Length > 0)
            {
                products = products.Where(p =>
                    p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    p.Description.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    p.Article.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            if (_categoryBox.SelectedIndex > 0)
            {
                products = products.Where(p => p.Category == _categoryBox.SelectedItem?.ToString());
            }

            products = _sortBox.SelectedIndex switch
            {
                1 => products.OrderBy(p => p.Price),
                2 => products.OrderByDescending(p => p.Price),
                3 => products.OrderByDescending(p => p.Discount),
                _ => products
            };
        }

        var list = products.ToList();
        _productsGrid.DataSource = new BindingList<Product>(list);
    }

    private void RefreshOrders()
    {
        _ordersGrid.DataSource = new BindingList<OrderRow>(_store.Data.Orders.Select(o => new OrderRow(o, _store.Data)).ToList());
    }

    private void EditSelectedProduct()
    {
        if (_productsGrid.CurrentRow?.DataBoundItem is Product product) EditProduct(product);
    }

    private void EditProduct(Product? product)
    {
        using var form = new ProductEditForm(product, _store.Data.Products);
        if (form.ShowDialog(this) != DialogResult.OK) return;

        if (product is null) _store.Data.Products.Add(form.Product);
        _store.Save();
        RefreshProducts();
    }

    private void DeleteSelectedProduct()
    {
        if (_productsGrid.CurrentRow?.DataBoundItem is not Product product) return;
        if (MessageBox.Show($"Удалить товар {product.Article}?", "Подтверждение", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

        _store.Data.Products.Remove(product);
        _store.Save();
        RefreshProducts();
    }

    private void EditSelectedOrder()
    {
        if (_ordersGrid.CurrentRow?.DataBoundItem is OrderRow row) EditOrder(row.Source);
    }

    private void EditOrder(Order? order)
    {
        using var form = new OrderEditForm(order, _store.Data);
        if (form.ShowDialog(this) != DialogResult.OK) return;

        if (order is null) _store.Data.Orders.Add(form.Order);
        _store.Save();
        RefreshOrders();
    }

    private void DeleteSelectedOrder()
    {
        if (_ordersGrid.CurrentRow?.DataBoundItem is not OrderRow row) return;
        if (MessageBox.Show($"Удалить заказ {row.Number}?", "Подтверждение", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

        _store.Data.Orders.Remove(row.Source);
        _store.Save();
        RefreshOrders();
    }

    private bool IsAdmin => _user?.Role.Contains("Администратор", StringComparison.OrdinalIgnoreCase) == true;
    private bool CanViewOrders => IsAdmin || _user?.Role.Contains("Менеджер", StringComparison.OrdinalIgnoreCase) == true;
    private bool CanFilterProducts => CanViewOrders;

    private static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
        BackgroundColor = Color.FromArgb(247, 244, 250),
        MultiSelect = false,
        EnableHeadersVisualStyles = false,
        ColumnHeadersHeight = 44,
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
        RowTemplate = { Height = 36 },
        BorderStyle = BorderStyle.None,
        GridColor = Color.FromArgb(230, 224, 235),
        CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
    };

    private static DataGridViewTextBoxColumn TextColumn(string property, string header, int width) => new()
    {
        DataPropertyName = property,
        HeaderText = header,
        Width = width
    };

    private static Button AccentButton(string text) => new() { Text = text, Height = 34, Width = 145, BackColor = Color.FromArgb(120, 72, 170), FlatStyle = FlatStyle.Flat, ForeColor = Color.White };

    private static Icon? LoadAppIcon()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "import", "Icon.ico");
        try
        {
            return File.Exists(path) ? new Icon(path) : null;
        }
        catch
        {
            return null;
        }
    }
}

public sealed class OrderRow
{
    public OrderRow(Order source, StoreData data)
    {
        Source = source;
        PickupAddress = data.PickupPoints.FirstOrDefault(p => p.Id == source.PickupPointId)?.Address ?? source.PickupPointId.ToString();
        ItemsText = string.Join("; ", source.Items.Select(i =>
        {
            var product = data.Products.FirstOrDefault(p => p.Article == i.ProductArticle);
            return $"{i.ProductArticle} {product?.Name ?? ""} x{i.Quantity}".Trim();
        }));
    }

    public Order Source { get; }
    public int Number => Source.Number;
    public string OrderDateText => Source.OrderDate.ToString("dd.MM.yyyy");
    public string DeliveryDateText => Source.DeliveryDate.ToString("dd.MM.yyyy");
    public string PickupAddress { get; }
    public string ClientName => Source.ClientName;
    public string ReceiptCode => Source.ReceiptCode;
    public string Status => Source.Status;
    public string ItemsText { get; }
}
