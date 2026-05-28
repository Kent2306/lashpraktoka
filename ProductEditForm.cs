namespace ShoeStoreApp;

public sealed class ItemEditorForm : Form
{
    private readonly TextBox _productCode = CreateTextBox();
    private readonly TextBox _productTitle = CreateTextBox();
    private readonly TextBox _measureUnit = CreateTextBox("шт.");
    private readonly NumericUpDown _unitPrice = CreateNumberField(0, 1_000_000);
    private readonly TextBox _vendorName = CreateTextBox();
    private readonly TextBox _brandName = CreateTextBox();
    private readonly TextBox _productCategory = CreateTextBox();
    private readonly NumericUpDown _discountRate = CreateNumberField(0, 100);
    private readonly NumericUpDown _availableQuantity = CreateNumberField(0, 100_000);
    private readonly TextBox _fullDescription = CreateTextBox();
    private readonly TextBox _imageFileName = CreateTextBox();

    private readonly MerchandiseItem? _originalItem;
    private readonly List<MerchandiseItem> _catalog;

    public MerchandiseItem ResultItem { get; private set; } = new();

    public ItemEditorForm(MerchandiseItem? itemToEdit, List<MerchandiseItem> existingItems)
    {
        _originalItem = itemToEdit;
        _catalog = existingItems;

        ConfigureWindow(itemToEdit == null);
        BuildLayout();

        if (itemToEdit != null)
            PrefillForm(itemToEdit);
    }

    // ------------------------------------------------------------------
    // Настройка окна
    // ------------------------------------------------------------------
    private void ConfigureWindow(bool isNewProduct)
    {
        Text = isNewProduct ? "Добавление товара" : "Редактирование товара";
        Width = 520;
        Height = 650;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Background;
    }

    private void BuildLayout()
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 2,
            AutoScroll = true
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        AddFormField(grid, "Артикул", _productCode);
        AddFormField(grid, "Наименование", _productTitle);
        AddFormField(grid, "Единица измерения", _measureUnit);
        AddFormField(grid, "Цена (руб.)", _unitPrice);
        AddFormField(grid, "Поставщик", _vendorName);
        AddFormField(grid, "Производитель", _brandName);
        AddFormField(grid, "Категория", _productCategory);
        AddFormField(grid, "Скидка (%)", _discountRate);
        AddFormField(grid, "Остаток на складе", _availableQuantity);
        AddFormField(grid, "Описание", _fullDescription);
        AddFormField(grid, "Имя файла фото", _imageFileName);

        var saveButton = Theme.AccentButton("Сохранить");
        saveButton.Dock = DockStyle.Right;
        saveButton.Click += (_, _) => CommitChanges();
        grid.Controls.Add(saveButton, 1, grid.RowCount++);

        Controls.Add(grid);
    }

    private void AddFormField(TableLayoutPanel panel, string label, Control input)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(Theme.ThemedLabel(label), 0, panel.RowCount);
        panel.Controls.Add(input, 1, panel.RowCount++);
    }

    // ------------------------------------------------------------------
    // Заполнение данными существующего товара
    // ------------------------------------------------------------------
    private void PrefillForm(MerchandiseItem item)
    {
        _productCode.Text = item.Code;
        _productCode.Enabled = false;
        _productTitle.Text = item.Title;
        _measureUnit.Text = item.Measure;
        _unitPrice.Value = item.Cost;
        _vendorName.Text = item.Vendor;
        _brandName.Text = item.Producer;
        _productCategory.Text = item.Type;
        _discountRate.Value = item.SalePercent;
        _availableQuantity.Value = item.QuantityOnHand;
        _fullDescription.Text = item.Details;
        _imageFileName.Text = item.ImageFile;
    }

    // ------------------------------------------------------------------
    // Сохранение
    // ------------------------------------------------------------------
    private void CommitChanges()
    {
        string code = _productCode.Text.Trim();
        string name = _productTitle.Text.Trim();

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Заполните артикул и наименование товара.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_originalItem == null && _catalog.Any(p => p.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show("Товар с таким артикулом уже существует.", "Конфликт", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        ResultItem = _originalItem ?? new MerchandiseItem();
        ResultItem.Code = code;
        ResultItem.Title = name;
        ResultItem.Measure = _measureUnit.Text.Trim();
        ResultItem.Cost = _unitPrice.Value;
        ResultItem.Vendor = _vendorName.Text.Trim();
        ResultItem.Producer = _brandName.Text.Trim();
        ResultItem.Type = _productCategory.Text.Trim();
        ResultItem.SalePercent = _discountRate.Value;
        ResultItem.QuantityOnHand = (int)_availableQuantity.Value;
        ResultItem.Details = _fullDescription.Text.Trim();
        ResultItem.ImageFile = _imageFileName.Text.Trim();

        DialogResult = DialogResult.OK;
    }

    // ------------------------------------------------------------------
    // Фабрики контролов
    // ------------------------------------------------------------------
    private static TextBox CreateTextBox(string defaultValue = "") => Theme.ThemedTextBox(defaultValue);

    private static NumericUpDown CreateNumberField(decimal min, decimal max) =>
        new() { Minimum = min, Maximum = max, DecimalPlaces = 2, Dock = DockStyle.Fill };
}