using System.ComponentModel;

namespace ShoeStoreApp;

public sealed class ShopMainWindow : Form
{
    private readonly DataStore _dataStorage;
    private readonly AppUser? _currentSessionUser;

    private readonly DataGridView _productsTableView = CreateGridView();
    private readonly DataGridView _ordersTableView = CreateGridView();

    private readonly TextBox _productSearchInput = new() { Width = 220, PlaceholderText = "Поиск" };
    private readonly ComboBox _categorySelector = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly ComboBox _sortingSelector = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };

    public ShopMainWindow(DataStore store, AppUser? user)
    {
        _dataStorage = store;
        _currentSessionUser = user;

        InitializeWindow();
        ConfigureProductView();
        ConfigureOrderView();
        ReloadProductList();
        ReloadOrderList();
    }

    // ------------------------------------------------------------------
    // Инициализация окна
    // ------------------------------------------------------------------
    private void InitializeWindow()
    {
        Text = "OOO \"Твой Шаг\" - информационная система";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(980, 620);
        BackColor = Color.FromArgb(247, 244, 250);
        Icon = LoadApplicationIcon();

        var mainLayout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        mainLayout.Controls.Add(CreateHeaderPanel(), 0, 0);
        mainLayout.Controls.Add(CreateTabControl(), 0, 1);

        Controls.Add(mainLayout);
    }

    private Icon? LoadApplicationIcon()
    {
        string iconPath = Path.Combine(AppContext.BaseDirectory, "import", "Icon.ico");
        try
        {
            return File.Exists(iconPath) ? new Icon(iconPath) : null;
        }
        catch
        {
            return null;
        }
    }

    // ------------------------------------------------------------------
    // Верхняя панель с логотипом, названием и информацией о пользователе
    // ------------------------------------------------------------------
    private Panel CreateHeaderPanel()
    {
        var header = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(88, 24, 69),
            Padding = new Padding(18, 12, 18, 12)
        };

        var logoBox = new PictureBox
        {
            ImageLocation = _dataStorage.ImportFile("Icon.png"),
            SizeMode = PictureBoxSizeMode.Zoom,
            Width = 90,
            Dock = DockStyle.Left
        };

        var titleLabel = new Label
        {
            Text = "OOO \"Твой Шаг\"",
            Dock = DockStyle.Left,
            AutoSize = false,
            Width = 420,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 20F, FontStyle.Bold),
            ForeColor = Color.White
        };

        string userDisplay = _currentSessionUser == null ? "Гость" : $"{_currentSessionUser.FullName} ({_currentSessionUser.Role})";
        var userInfo = new Label
        {
            Text = userDisplay,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 11F),
            ForeColor = Color.White
        };

        header.Controls.Add(userInfo);
        header.Controls.Add(titleLabel);
        header.Controls.Add(logoBox);
        return header;
    }

    // ------------------------------------------------------------------
    // Вкладки
    // ------------------------------------------------------------------
    private TabControl CreateTabControl()
    {
        var tabController = new TabControl { Dock = DockStyle.Fill, BackColor = BackColor };

        var productsPage = new TabPage("Товары") { BackColor = BackColor, Controls = { CreateProductsLayout() } };
        tabController.TabPages.Add(productsPage);

        if (CanAccessOrders)
        {
            var ordersPage = new TabPage("Заказы") { BackColor = BackColor, Controls = { CreateOrdersLayout() } };
            tabController.TabPages.Add(ordersPage);
        }

        return tabController;
    }

    // ------------------------------------------------------------------
    // Страница товаров
    // ------------------------------------------------------------------
    private TableLayoutPanel CreateProductsLayout()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, Padding = new Padding(12) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(BuildProductsToolbar(), 0, 0);
        layout.Controls.Add(_productsTableView, 0, 1);
        return layout;
    }

    private FlowLayoutPanel BuildProductsToolbar()
    {
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };

        if (CanFilterProducts)
        {
            PrepareCategoryFilter();
            PrepareSortingOptions();
            WireFilterEvents();

            toolbar.Controls.AddRange(new Control[] { _productSearchInput, _categorySelector, _sortingSelector });
        }

        if (IsAdministrator)
        {
            var addBtn = CreateStyledButton("Добавить товар");
            var editBtn = CreateStyledButton("Редактировать", 140);
            var deleteBtn = CreateStyledButton("Удалить", 100, Color.FromArgb(160, 80, 180));

            addBtn.Click += (_, _) => OpenProductEditor(null);
            editBtn.Click += (_, _) => EditSelectedProduct();
            deleteBtn.Click += (_, _) => RemoveSelectedProduct();

            toolbar.Controls.AddRange(new Control[] { addBtn, editBtn, deleteBtn });
        }

        return toolbar;
    }

    private void PrepareCategoryFilter()
    {
        _categorySelector.Items.Add("Все категории");
        var categories = _dataStorage.Data.Products.Select(p => p.Category).Distinct().OrderBy(c => c);
        foreach (var cat in categories) _categorySelector.Items.Add(cat);
        _categorySelector.SelectedIndex = 0;

        _productSearchInput.BackColor = _categorySelector.BackColor = _sortingSelector.BackColor = Color.White;
        _productSearchInput.ForeColor = _categorySelector.ForeColor = _sortingSelector.ForeColor = Color.FromArgb(48, 18, 60);
        _productSearchInput.Font = _categorySelector.Font = _sortingSelector.Font = new Font("Segoe UI", 10F);
        _categorySelector.FlatStyle = _sortingSelector.FlatStyle = FlatStyle.Flat;
    }

    private void PrepareSortingOptions()
    {
        _sortingSelector.Items.AddRange(new[] { "Без сортировки", "Цена по возрастанию", "Цена по убыванию" });
        _sortingSelector.SelectedIndex = 0;
    }

    private void WireFilterEvents()
    {
        _productSearchInput.TextChanged += (_, _) => ReloadProductList();
        _categorySelector.SelectedIndexChanged += (_, _) => ReloadProductList();
        _sortingSelector.SelectedIndexChanged += (_, _) => ReloadProductList();
    }

    // ------------------------------------------------------------------
    // Страница заказов
    // ------------------------------------------------------------------
    private TableLayoutPanel CreateOrdersLayout()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, Padding = new Padding(12) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        if (IsAdministrator)
        {
            var orderToolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            var addOrderBtn = CreateStyledButton("Добавить заказ");
            var editOrderBtn = CreateStyledButton("Редактировать", 140);
            var deleteOrderBtn = CreateStyledButton("Удалить", 100, Color.FromArgb(160, 80, 180));

            addOrderBtn.Click += (_, _) => OpenOrderEditor(null);
            editOrderBtn.Click += (_, _) => EditSelectedOrder();
            deleteOrderBtn.Click += (_, _) => DeleteSelectedOrder();

            orderToolbar.Controls.AddRange(new[] { addOrderBtn, editOrderBtn, deleteOrderBtn });
            layout.Controls.Add(orderToolbar, 0, 0);
        }

        layout.Controls.Add(_ordersTableView, 0, 1);
        return layout;
    }

    // ------------------------------------------------------------------
    // Настройка таблиц
    // ------------------------------------------------------------------
    private void ConfigureProductView()
    {
        _productsTableView.AutoGenerateColumns = false;

        new ProductTableBuilder(_productsTableView)
            .AddColumn("Article", "Артикул", 90)
            .AddColumn("Name", "Название", 130)
            .AddColumn("Category", "Категория", 130)
            .AddColumn("Price", "Цена", 80)
            .AddColumn("Stock", "Кол-во", 90)
            .AddColumn("Supplier", "Поставщик", 120)
            .AddColumn("Manufacturer", "Компания", 130)
            .AddColumn("Description", "Описание", 320);

        ApplyGridViewStyle(_productsTableView);
        _productsTableView.DoubleClick += (_, _) =>
        {
            if (_productsTableView.CurrentRow?.DataBoundItem is Product p)
                DisplayProductImage(p);
        };
    }

    private void ConfigureOrderView()
    {
        _ordersTableView.AutoGenerateColumns = false;
        _ordersTableView.Columns.Add(CreateColumn("Number", "Номер", 70));
        _ordersTableView.Columns.Add(CreateColumn("OrderDateText", "Дата заказа", 110));
        _ordersTableView.Columns.Add(CreateColumn("DeliveryDateText", "Дата доставки", 120));
        _ordersTableView.Columns.Add(CreateColumn("PickupAddress", "Пункт выдачи", 260));
        _ordersTableView.Columns.Add(CreateColumn("ClientName", "Клиент", 220));
        _ordersTableView.Columns.Add(CreateColumn("ReceiptCode", "Код", 70));
        _ordersTableView.Columns.Add(CreateColumn("Status", "Статус", 110));
        _ordersTableView.Columns.Add(CreateColumn("ItemsText", "Состав заказа", 360));

        ApplyGridViewStyle(_ordersTableView);
        _ordersTableView.DoubleClick += (_, _) => EditSelectedOrder();
    }

    private void ApplyGridViewStyle(DataGridView grid)
    {
        grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Header;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        grid.DefaultCellStyle.Font = Theme.RegularFont;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(252, 250, 254);
        grid.DefaultCellStyle.SelectionBackColor = Theme.Accent;
        grid.DefaultCellStyle.SelectionForeColor = Color.White;
        grid.RowPrePaint += (_, args) =>
        {
            if (grid.Rows[args.RowIndex].DataBoundItem is Product prod && prod.Discount > 15)
            {
                var style = grid.Rows[args.RowIndex].DefaultCellStyle;
                style.BackColor = Color.FromArgb(46, 139, 87);
                style.ForeColor = Color.White;
            }
        };
    }

    // ------------------------------------------------------------------
    // Вспомогательные методы для таблиц
    // ------------------------------------------------------------------
    private static DataGridViewColumn CreateColumn(string property, string header, int width) =>
        new DataGridViewTextBoxColumn
        {
            DataPropertyName = property,
            HeaderText = header,
            Width = width
        };

    // ------------------------------------------------------------------
    // Обновление данных
    // ------------------------------------------------------------------
    private void ReloadProductList()
    {
        var query = _dataStorage.Data.Products.AsEnumerable();

        if (CanFilterProducts)
        {
            string searchTerm = _productSearchInput.Text.Trim();
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(p =>
                    p.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                    p.Description.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                    p.Article.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));
            }

            if (_categorySelector.SelectedIndex > 0)
            {
                string selectedCat = _categorySelector.SelectedItem.ToString();
                query = query.Where(p => p.Category == selectedCat);
            }

            query = _sortingSelector.SelectedIndex switch
            {
                1 => query.OrderBy(p => p.Price),
                2 => query.OrderByDescending(p => p.Price),
                _ => query
            };
        }

        _productsTableView.DataSource = new BindingList<Product>(query.ToList());
    }

    private void ReloadOrderList()
    {
        var viewModels = _dataStorage.Data.Orders
            .Select(o => new OrderViewModel(o, _dataStorage.Data))
            .ToList();
        _ordersTableView.DataSource = new BindingList<OrderViewModel>(viewModels);
    }

    // ------------------------------------------------------------------
    // Действия с товарами
    // ------------------------------------------------------------------
    private void EditSelectedProduct()
    {
        if (_productsTableView.CurrentRow?.DataBoundItem is Product target)
            OpenProductEditor(target);
    }

    private void OpenProductEditor(Product? product)
    {
        using var editor = new ProductEditForm(product, _dataStorage.Data.Products);
        if (editor.ShowDialog(this) != DialogResult.OK) return;

        if (product == null)
            _dataStorage.Data.Products.Add(editor.Product);

        _dataStorage.Save();
        ReloadProductList();
    }

    private void RemoveSelectedProduct()
    {
        if (_productsTableView.CurrentRow?.DataBoundItem is not Product target) return;

        if (MessageBox.Show($"Удалить товар {target.Article}?", "Подтверждение", MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;

        _dataStorage.Data.Products.Remove(target);
        _dataStorage.Save();
        ReloadProductList();
    }

    private void DisplayProductImage(Product product)
    {
        try
        {
            string imagePath = Path.Combine(AppContext.BaseDirectory, "import", product.Photo ?? "");
            if (!File.Exists(imagePath))
                imagePath = Path.Combine(AppContext.BaseDirectory, "import", "placeholder.png");

            using var stream = File.OpenRead(imagePath);
            using var original = new Bitmap(stream);
            var preview = new Form
            {
                Text = product.Name,
                StartPosition = FormStartPosition.CenterParent,
                Size = new Size(Math.Min(original.Width + 40, 900), Math.Min(original.Height + 80, 700)),
                BackColor = Theme.Background
            };
            var picture = new PictureBox { Dock = DockStyle.Fill, Image = new Bitmap(original), SizeMode = PictureBoxSizeMode.Zoom };
            preview.Controls.Add(picture);
            preview.ShowDialog(this);
            picture.Image?.Dispose();
            preview.Dispose();
        }
        catch
        {
            MessageBox.Show("Не удалось загрузить изображение.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // ------------------------------------------------------------------
    // Действия с заказами
    // ------------------------------------------------------------------
    private void EditSelectedOrder()
    {
        if (_ordersTableView.CurrentRow?.DataBoundItem is OrderViewModel vm)
            OpenOrderEditor(vm.Source);
    }

    private void OpenOrderEditor(Order? order)
    {
        using var editor = new OrderEditForm(order, _dataStorage.Data);
        if (editor.ShowDialog(this) != DialogResult.OK) return;

        if (order == null)
            _dataStorage.Data.Orders.Add(editor.Order);

        _dataStorage.Save();
        ReloadOrderList();
    }

    private void DeleteSelectedOrder()
    {
        if (_ordersTableView.CurrentRow?.DataBoundItem is not OrderViewModel vm) return;

        if (MessageBox.Show($"Удалить заказ {vm.Number}?", "Подтверждение", MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;

        _dataStorage.Data.Orders.Remove(vm.Source);
        _dataStorage.Save();
        ReloadOrderList();
    }

    // ------------------------------------------------------------------
    // Свойства прав доступа
    // ------------------------------------------------------------------
    private bool IsAdministrator =>
        _currentSessionUser?.Role.Contains("Администратор", StringComparison.OrdinalIgnoreCase) == true;

    private bool CanAccessOrders =>
        IsAdministrator || (_currentSessionUser?.Role.Contains("Менеджер", StringComparison.OrdinalIgnoreCase) == true);

    private bool CanFilterProducts => CanAccessOrders;

    // ------------------------------------------------------------------
    // Статические вспомогательные методы
    // ------------------------------------------------------------------
    private static DataGridView CreateGridView() => new()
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

    private static Button CreateStyledButton(string caption, int width = 145, Color? backColor = null) => new()
    {
        Text = caption,
        Height = 34,
        Width = width,
        BackColor = backColor ?? Color.FromArgb(120, 72, 170),
        FlatStyle = FlatStyle.Flat,
        ForeColor = Color.White
    };
}

// ------------------------------------------------------------------
// Вспомогательный класс для построения колонок таблицы товаров
// ------------------------------------------------------------------
public class ProductTableBuilder
{
    private readonly DataGridView _targetGrid;

    public ProductTableBuilder(DataGridView grid) => _targetGrid = grid;

    public ProductTableBuilder AddColumn(string field, string title, int width)
    {
        _targetGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = field,
            HeaderText = title,
            Width = width
        });
        return this;
    }
}

// ------------------------------------------------------------------
// ViewModel для строки заказа
// ------------------------------------------------------------------
public sealed class OrderViewModel
{
    public OrderViewModel(Order source, StoreData data)
    {
        Source = source;
        PickupAddress = data.PickupPoints.FirstOrDefault(p => p.Id == source.PickupPointId)?.Address ?? source.PickupPointId.ToString();
        ItemsText = string.Join("; ", source.Items.Select(item =>
        {
            var product = data.Products.FirstOrDefault(p => p.Article == item.ProductArticle);
            return $"{item.ProductArticle} {product?.Name ?? ""} x{item.Quantity}".Trim();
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