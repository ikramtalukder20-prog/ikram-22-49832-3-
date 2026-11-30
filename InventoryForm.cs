using Microsoft.Data.Sqlite;

namespace InventoryDesk;

internal sealed class InventoryForm : Form
{
    private static readonly Color Ink = Color.FromArgb(26, 43, 56);
    private static readonly Color Accent = Color.FromArgb(0, 102, 96);
    private readonly InventoryRepository repository;
    private readonly TextBox search = new() { MaxLength = 100, PlaceholderText = "Search by name or category", Dock = DockStyle.Top };
    private readonly TextBox name = new() { MaxLength = 100, Dock = DockStyle.Top };
    private readonly TextBox category = new() { MaxLength = 60, Dock = DockStyle.Top };
    private readonly NumericUpDown quantity = new() { Maximum = 1000000, ThousandsSeparator = true, Dock = DockStyle.Top };
    private readonly NumericUpDown price = new() { Maximum = 999999.99m, DecimalPlaces = 2, ThousandsSeparator = true, Dock = DockStyle.Top };
    private readonly Label editorTitle = new() { AutoSize = true, Font = new Font("Segoe UI", 14, FontStyle.Bold) };
    private readonly Label status = new() { AutoSize = true, Padding = new Padding(0, 10, 0, 0) };
    private readonly Button add = MakeButton("Add item", Accent, Color.White);
    private readonly Button update = MakeButton("Update", Accent, Color.White);
    private readonly Button delete = MakeButton("Delete", Color.FromArgb(145, 42, 48), Color.White);
    private readonly DataGridView grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoGenerateColumns = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.None,
        CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
        GridColor = Color.FromArgb(229, 235, 239),
        EnableHeadersVisualStyles = false,
        ColumnHeadersHeight = 36
    };
    private InventoryItem? selected;
    private bool refreshing;

    public InventoryForm(InventoryRepository repository)
    {
        this.repository = repository;
        Text = "Inventory Desk";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1000, 600);
        MinimumSize = new Size(800, 530);
        Font = new Font("Segoe UI", 10);
        ForeColor = Ink;
        BackColor = Color.FromArgb(240, 245, 247);

        grid.ColumnHeadersDefaultCellStyle.BackColor = Ink;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(213, 239, 232);
        grid.DefaultCellStyle.SelectionForeColor = Ink;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(247, 250, 251);
        grid.RowTemplate.Height = 32;
        grid.Columns.Add(Column(nameof(InventoryItem.Id), "ID", 42));
        grid.Columns.Add(Column(nameof(InventoryItem.Name), "Item name", 150));
        grid.Columns.Add(Column(nameof(InventoryItem.Category), "Category", 112));
        grid.Columns.Add(Column(nameof(InventoryItem.Quantity), "Quantity", 80, "N0"));
        grid.Columns.Add(Column(nameof(InventoryItem.UnitPrice), "Unit price", 91, "N2"));

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22), ColumnCount = 2, RowCount = 3 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 255));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var heading = new Label { Text = "Inventory Desk", AutoSize = true, Font = new Font("Segoe UI", 25, FontStyle.Bold) };
        root.Controls.Add(heading, 0, 0);
        root.SetColumnSpan(heading, 2);
        var listing = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0, 0, 16, 0) };
        listing.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        listing.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        listing.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        listing.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        listing.Controls.Add(new Label { Text = "Search inventory", AutoSize = true }, 0, 0);
        listing.Controls.Add(search, 0, 1);
        listing.Controls.Add(grid, 0, 2);
        root.Controls.Add(listing, 0, 1);

        var editor = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 1,
            BackColor = Color.White, Margin = Padding.Empty, AutoScroll = true
        };
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddEditorRow(editor, editorTitle);
        AddField(editor, "Item name", name);
        AddField(editor, "Category", category);
        AddField(editor, "Quantity", quantity);
        AddField(editor, "Unit price", price);
        var clear = MakeButton("Clear form", Color.FromArgb(231, 238, 241), Ink);
        AddEditorRow(editor, add);
        AddEditorRow(editor, update);
        AddEditorRow(editor, delete);
        AddEditorRow(editor, clear);
        root.Controls.Add(editor, 1, 1);
        root.Controls.Add(status, 0, 2);
        root.SetColumnSpan(status, 2);
        Controls.Add(root);

        search.TextChanged += (_, _) => RunDatabaseAction(() => RefreshGrid());
        grid.SelectionChanged += (_, _) => SelectItem();
        // Clicking an already-current row after clearing the selection also loads it.
        grid.CellClick += (_, e) => { if (e.RowIndex >= 0) SelectItem(); };
        add.Click += (_, _) => SaveItem(false);
        update.Click += (_, _) => SaveItem(true);
        delete.Click += (_, _) => DeleteItem();
        clear.Click += (_, _) => { grid.ClearSelection(); SetEditor(null); name.Focus(); };

        Load += (_, _) => RefreshGrid();
    }

    private static DataGridViewTextBoxColumn Column(string property, string label, float weight, string? format = null)
    {
        var column = new DataGridViewTextBoxColumn
        {
            DataPropertyName = property, HeaderText = label, FillWeight = weight,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        if (format != null)
        {
            column.DefaultCellStyle.Format = format;
            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        return column;
    }

    private static Button MakeButton(string label, Color background, Color foreground)
    {
        var button = new Button
        {
            Text = label, BackColor = background, ForeColor = foreground, Height = 31,
            Dock = DockStyle.Top, FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static void AddEditorRow(TableLayoutPanel panel, Control control)
    {
        int row = panel.RowCount++;
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(control, 0, row);
    }

    private static void AddField(TableLayoutPanel panel, string label, Control field)
    {
        AddEditorRow(panel, new Label { Text = label, AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
        AddEditorRow(panel, field);
    }

    private void RefreshGrid(string? message = null)
    {
        var items = repository.Find(search.Text.Trim());
        refreshing = true;
        try
        {
            grid.DataSource = items;
            grid.CurrentCell = null;
            grid.ClearSelection();
        }
        finally
        {
            refreshing = false;
        }

        SetEditor(null);
        string count = items.Count == 1 ? "1 item shown" : $"{items.Count} items shown";
        status.Text = message == null ? count : $"{message}   •   {count}";
    }

    private void SelectItem()
    {
        if (!refreshing)
            SetEditor(grid.SelectedRows.Count == 1 ? grid.SelectedRows[0].DataBoundItem as InventoryItem : null);
    }

    private void SetEditor(InventoryItem? item)
    {
        selected = item;
        editorTitle.Text = item == null ? "New item" : $"Edit item #{item.Id}";
        name.Text = item?.Name ?? "";
        category.Text = item?.Category ?? "";
        quantity.Value = item?.Quantity ?? 0;
        price.Value = item?.UnitPrice ?? 0;
        add.Visible = item == null;
        update.Visible = item != null;
        delete.Visible = item != null;
    }

    private void SaveItem(bool editing)
    {
        if (editing && selected == null)
            return;
        if (string.IsNullOrWhiteSpace(name.Text) || string.IsNullOrWhiteSpace(category.Text))
        {
            MessageBox.Show(this, "Enter an item name and category.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            (string.IsNullOrWhiteSpace(name.Text) ? name : category).Focus();
            return;
        }

        var item = new InventoryItem(selected?.Id ?? 0, name.Text.Trim(), category.Text.Trim(),
            decimal.ToInt32(quantity.Value), decimal.ToInt64(decimal.Round(price.Value * 100m, 0, MidpointRounding.AwayFromZero)));
        RunDatabaseAction(() =>
        {
            if (editing)
            {
                RefreshGrid(repository.Update(item) ? "Item updated." : "That item no longer exists.");
                return;
            }

            repository.Add(item);
            RefreshGrid("Item added.");
        });
    }

    private void DeleteItem()
    {
        if (selected is not { } item)
            return;
        if (MessageBox.Show(this, $"Delete \"{item.Name}\"?", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;

        RunDatabaseAction(() => RefreshGrid(repository.Delete(item.Id) ? "Item deleted." : "That item no longer exists."));
    }

    private void RunDatabaseAction(Action action)
    {
        try
        {
            action();
        }
        catch (SqliteException ex)
        {
            MessageBox.Show(this, $"The database operation failed.\n\n{ex.Message}", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
