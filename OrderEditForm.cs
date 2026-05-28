namespace ShoeStoreApp;

public sealed class OrderEditor : Form
{
    private readonly NumericUpDown _orderNumberInput = CreateNumericField(1, 1000000);
    private readonly TextBox _productsListBox = CreateInputField();
    private readonly DateTimePicker _creationDatePicker = new() { Dock = DockStyle.Fill };
    private readonly DateTimePicker _shippingDatePicker = new() { Dock = DockStyle.Fill };
    private readonly ComboBox _pickupPointSelector = CreateDropdown();
    private readonly TextBox _customerNameBox = CreateInputField();
    private readonly TextBox _accessCodeBox = CreateInputField();
    private readonly ComboBox _orderStateSelector = CreateDropdown(true);

    private readonly ApplicationDatabase _database;
    private readonly PurchaseOrder? _originalOrder;

    public PurchaseOrder ResultOrder { get; private set; } = new();

    public OrderEditor(PurchaseOrder? orderToEdit, ApplicationDatabase dbContext)
    {
        _originalOrder = orderToEdit;
        _database = dbContext;

        ConfigureWindow(orderToEdit == null);
        LoadPickupLocations();
        SetupStatusOptions();
        BuildLayout();

        if (orderToEdit != null)
            PrefillForm(orderToEdit);
        else
            AssignNewOrderNumber();
    }

    // ------------------------------------------------------------------
    // Инициализация окна
    // ------------------------------------------------------------------
    private void ConfigureWindow(bool isNewOrder)
    {
        Text = isNewOrder ? "Создание заказа" : "Изменение заказа";
        Width = 620;
        Height = 440;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Background;
    }

    private void LoadPickupLocations()
    {
        foreach (var spot in _database.DropOffSpots)
        {
            _pickupPointSelector.Items.Add(new LocationItem(spot.LocationId, spot.FullAddress));
        }
        if (_pickupPointSelector.Items.Count > 0)
            _pickupPointSelector.SelectedIndex = 0;
    }

    private void SetupStatusOptions()
    {
        _orderStateSelector.Items.AddRange(new[] { "Новый", "Завершен", "Отменен" });
    }

    // ------------------------------------------------------------------
    // Построение интерфейса
    // ------------------------------------------------------------------
    private void BuildLayout()
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 2
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        AddFormRow(grid, "Номер заказа", _orderNumberInput);
        AddFormRow(grid, "Товары (артикул, кол-во)", _productsListBox);
        AddFormRow(grid, "Дата создания", _creationDatePicker);
        AddFormRow(grid, "Дата доставки", _shippingDatePicker);
        AddFormRow(grid, "Пункт выдачи", _pickupPointSelector);
        AddFormRow(grid, "Покупатель", _customerNameBox);
        AddFormRow(grid, "Код получения", _accessCodeBox);
        AddFormRow(grid, "Статус", _orderStateSelector);

        var saveButton = Theme.AccentButton("Сохранить");
        saveButton.Dock = DockStyle.Right;
        saveButton.Click += (_, _) => CommitChanges();
        grid.Controls.Add(saveButton, 1, grid.RowCount++);

        Controls.Add(grid);
    }

    private void AddFormRow(TableLayoutPanel panel, string labelText, Control inputControl)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(Theme.ThemedLabel(labelText), 0, panel.RowCount);
        panel.Controls.Add(inputControl, 1, panel.RowCount++);
    }

    // ------------------------------------------------------------------
    // Заполнение данными
    // ------------------------------------------------------------------
    private void PrefillForm(PurchaseOrder order)
    {
        _orderNumberInput.Value = order.Id;
        _orderNumberInput.Enabled = false;

        string itemsLine = string.Join(", ", order.LineItems.Select(i => $"{i.ProductCode}, {i.Amount}"));
        _productsListBox.Text = itemsLine;

        _creationDatePicker.Value = order.DateCreated;
        _shippingDatePicker.Value = order.DateDelivered;
        SelectPickupLocationById(order.PickupLocationId);
        _customerNameBox.Text = order.Customer;
        _accessCodeBox.Text = order.ConfirmationCode;
        _orderStateSelector.Text = order.State;
    }

    private void SelectPickupLocationById(int targetId)
    {
        for (int i = 0; i < _pickupPointSelector.Items.Count; i++)
        {
            if (_pickupPointSelector.Items[i] is LocationItem loc && loc.Id == targetId)
            {
                _pickupPointSelector.SelectedIndex = i;
                break;
            }
        }
    }

    private void AssignNewOrderNumber()
    {
        int nextId = _database.Transactions.Count == 0 ? 1 : _database.Transactions.Max(o => o.Id) + 1;
        _orderNumberInput.Value = nextId;
    }

    // ------------------------------------------------------------------
    // Сохранение данных
    // ------------------------------------------------------------------
    private void CommitChanges()
    {
        var parsedItems = ExtractItemsFromString(_productsListBox.Text);
        if (parsedItems.Count == 0)
        {
            MessageBox.Show("Укажите состав заказа в формате: А112Т4, 2, F635R4, 1", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int currentNumber = (int)_orderNumberInput.Value;
        if (_originalOrder == null && _database.Transactions.Any(o => o.Id == currentNumber))
        {
            MessageBox.Show("Заказ с таким номером уже существует.", "Конфликт", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        ResultOrder = _originalOrder ?? new PurchaseOrder();
        ResultOrder.Id = currentNumber;
        ResultOrder.LineItems = parsedItems;
        ResultOrder.DateCreated = _creationDatePicker.Value.Date;
        ResultOrder.DateDelivered = _shippingDatePicker.Value.Date;
        ResultOrder.PickupLocationId = (_pickupPointSelector.SelectedItem as LocationItem)?.Id ?? 1;
        ResultOrder.Customer = _customerNameBox.Text.Trim();
        ResultOrder.ConfirmationCode = _accessCodeBox.Text.Trim();
        ResultOrder.State = _orderStateSelector.Text.Trim();

        DialogResult = DialogResult.OK;
    }

    private static List<PurchaseItem> ExtractItemsFromString(string source)
    {
        var chunks = source.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var result = new List<PurchaseItem>();
        for (int i = 0; i + 1 < chunks.Length; i += 2)
        {
            if (int.TryParse(chunks[i + 1], out int count))
            {
                result.Add(new PurchaseItem { ProductCode = chunks[i], Amount = count });
            }
        }
        return result;
    }

    // ------------------------------------------------------------------
    // Фабрики контролов
    // ------------------------------------------------------------------
    private static TextBox CreateInputField() => Theme.ThemedTextBox();

    private static NumericUpDown CreateNumericField(decimal min, decimal max) =>
        new() { Minimum = min, Maximum = max, Dock = DockStyle.Fill };

    private static ComboBox CreateDropdown(bool editable = false) =>
        new() { Dock = DockStyle.Fill, DropDownStyle = editable ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList };

    // ------------------------------------------------------------------
    // Вспомогательный класс для пункта выдачи
    // ------------------------------------------------------------------
    private sealed record LocationItem(int Id, string Address)
    {
        public override string ToString() => Address;
    }
}