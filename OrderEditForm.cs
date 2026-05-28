namespace ShoeStoreApp;

public sealed class OrderEditForm : Form
{
    private readonly NumericUpDown _number = Number(1, 1_000_000);
    private readonly TextBox _items = Box();
    private readonly DateTimePicker _orderDate = new() { Dock = DockStyle.Fill };
    private readonly DateTimePicker _deliveryDate = new() { Dock = DockStyle.Fill };
    private readonly ComboBox _pickup = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly TextBox _client = Box();
    private readonly TextBox _code = Box();
    private readonly ComboBox _status = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
    private readonly StoreData _data;
    private readonly Order? _source;

    public Order Order { get; private set; } = new();

    public OrderEditForm(Order? source, StoreData data)
    {
        _source = source;
        _data = data;

        Text = source is null ? "Добавление заказа" : "Редактирование заказа";
        Width = 620;
        Height = 440;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Background;

        foreach (var point in data.PickupPoints)
        {
            _pickup.Items.Add(new PickupItem(point.Id, point.Address));
        }
        if (_pickup.Items.Count > 0) _pickup.SelectedIndex = 0;
        _status.Items.AddRange(["Новый", "Завершен", "Отменен"]);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(layout, "Номер", _number);
        AddRow(layout, "Артикулы и кол-во", _items);
        AddRow(layout, "Дата заказа", _orderDate);
        AddRow(layout, "Дата доставки", _deliveryDate);
        AddRow(layout, "Пункт выдачи", _pickup);
        AddRow(layout, "Клиент", _client);
        AddRow(layout, "Код получения", _code);
        AddRow(layout, "Статус", _status);

        var save = Theme.AccentButton("Сохранить");
        save.Dock = DockStyle.Right;
        save.Click += (_, _) => Save();
        layout.Controls.Add(save, 1, layout.RowCount++);
        Controls.Add(layout);

        if (source is not null) Fill(source);
        else _number.Value = data.Orders.Count == 0 ? 1 : data.Orders.Max(o => o.Number) + 1;
    }

    private void Fill(Order order)
    {
        _number.Value = order.Number;
        _number.Enabled = false;
        _items.Text = string.Join(", ", order.Items.Select(i => $"{i.ProductArticle}, {i.Quantity}"));
        _orderDate.Value = order.OrderDate;
        _deliveryDate.Value = order.DeliveryDate;
        SelectPickup(order.PickupPointId);
        _client.Text = order.ClientName;
        _code.Text = order.ReceiptCode;
        _status.Text = order.Status;
    }

    private void Save()
    {
        var items = ParseItems(_items.Text);
        if (items.Count == 0)
        {
            MessageBox.Show("Укажите состав заказа в формате: А112Т4, 2, F635R4, 1");
            return;
        }

        if (_source is null && _data.Orders.Any(o => o.Number == (int)_number.Value))
        {
            MessageBox.Show("Заказ с таким номером уже существует.");
            return;
        }

        Order = _source ?? new Order();
        Order.Number = (int)_number.Value;
        Order.Items = items;
        Order.OrderDate = _orderDate.Value.Date;
        Order.DeliveryDate = _deliveryDate.Value.Date;
        Order.PickupPointId = _pickup.SelectedItem is PickupItem item ? item.Id : 1;
        Order.ClientName = _client.Text.Trim();
        Order.ReceiptCode = _code.Text.Trim();
        Order.Status = _status.Text.Trim();
        DialogResult = DialogResult.OK;
    }

    private static List<OrderItem> ParseItems(string value)
    {
        var parts = value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var result = new List<OrderItem>();
        for (var i = 0; i + 1 < parts.Length; i += 2)
        {
            if (int.TryParse(parts[i + 1], out var quantity))
            {
                result.Add(new OrderItem { ProductArticle = parts[i], Quantity = quantity });
            }
        }

        return result;
    }

    private void SelectPickup(int id)
    {
        for (var i = 0; i < _pickup.Items.Count; i++)
        {
            if (_pickup.Items[i] is PickupItem item && item.Id == id)
            {
                _pickup.SelectedIndex = i;
                return;
            }
        }
    }

    private static TextBox Box() => Theme.ThemedTextBox();
    private static NumericUpDown Number(decimal min, decimal max) => new() { Minimum = min, Maximum = max, Dock = DockStyle.Fill };

    private static void AddRow(TableLayoutPanel layout, string label, Control input)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(Theme.ThemedLabel(label), 0, layout.RowCount);
        layout.Controls.Add(input, 1, layout.RowCount++);
    }

    private sealed record PickupItem(int Id, string Address)
    {
        public override string ToString() => Address;
    }
}
