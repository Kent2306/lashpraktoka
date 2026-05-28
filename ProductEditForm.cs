namespace ShoeStoreApp;

public sealed class ProductEditForm : Form
{
    private readonly TextBox _article = Box();
    private readonly TextBox _name = Box();
    private readonly TextBox _unit = Box("шт.");
    private readonly NumericUpDown _price = Number(0, 1_000_000);
    private readonly TextBox _supplier = Box();
    private readonly TextBox _manufacturer = Box();
    private readonly TextBox _category = Box();
    private readonly NumericUpDown _discount = Number(0, 100);
    private readonly NumericUpDown _stock = Number(0, 100_000);
    private readonly TextBox _description = Box();
    private readonly TextBox _photo = Box();
    private readonly Product? _source;
    private readonly List<Product> _products;

    public Product Product { get; private set; } = new();

    public ProductEditForm(Product? source, List<Product> products)
    {
        _source = source;
        _products = products;

        Text = source is null ? "Добавление товара" : "Редактирование товара";
        Width = 520;
        Height = 650;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Background;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, AutoScroll = true };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(layout, "Артикул", _article);
        AddRow(layout, "Наименование", _name);
        AddRow(layout, "Единица", _unit);
        AddRow(layout, "Цена", _price);
        AddRow(layout, "Поставщик", _supplier);
        AddRow(layout, "Производитель", _manufacturer);
        AddRow(layout, "Категория", _category);
        AddRow(layout, "Скидка, %", _discount);
        AddRow(layout, "На складе", _stock);
        AddRow(layout, "Описание", _description);
        AddRow(layout, "Фото", _photo);

        var save = Theme.AccentButton("Сохранить");
        save.Dock = DockStyle.Right;
        save.Click += (_, _) => Save();
        layout.Controls.Add(save, 1, layout.RowCount++);
        Controls.Add(layout);

        if (source is not null) Fill(source);
    }

    private void Fill(Product product)
    {
        _article.Text = product.Article;
        _article.Enabled = false;
        _name.Text = product.Name;
        _unit.Text = product.Unit;
        _price.Value = product.Price;
        _supplier.Text = product.Supplier;
        _manufacturer.Text = product.Manufacturer;
        _category.Text = product.Category;
        _discount.Value = product.Discount;
        _stock.Value = product.Stock;
        _description.Text = product.Description;
        _photo.Text = product.Photo;
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_article.Text) || string.IsNullOrWhiteSpace(_name.Text))
        {
            MessageBox.Show("Заполните артикул и наименование.");
            return;
        }

        if (_source is null && _products.Any(p => p.Article.Equals(_article.Text.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show("Товар с таким артикулом уже существует.");
            return;
        }

        Product = _source ?? new Product();
        Product.Article = _article.Text.Trim();
        Product.Name = _name.Text.Trim();
        Product.Unit = _unit.Text.Trim();
        Product.Price = _price.Value;
        Product.Supplier = _supplier.Text.Trim();
        Product.Manufacturer = _manufacturer.Text.Trim();
        Product.Category = _category.Text.Trim();
        Product.Discount = _discount.Value;
        Product.Stock = (int)_stock.Value;
        Product.Description = _description.Text.Trim();
        Product.Photo = _photo.Text.Trim();
        DialogResult = DialogResult.OK;
    }

    private static TextBox Box(string text = "") => Theme.ThemedTextBox(text);
    private static NumericUpDown Number(decimal min, decimal max) => new() { Minimum = min, Maximum = max, DecimalPlaces = 2, Dock = DockStyle.Fill };

    private static void AddRow(TableLayoutPanel layout, string label, Control input)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(Theme.ThemedLabel(label), 0, layout.RowCount);
        layout.Controls.Add(input, 1, layout.RowCount++);
    }
}
