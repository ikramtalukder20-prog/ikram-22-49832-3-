using Microsoft.Data.Sqlite;

namespace InventoryDesk;

internal sealed class InventoryRepository
{
    private readonly string connectionString;

    public InventoryRepository(string databasePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();

        using var connection = Open();
        using var command = connection.CreateCommand();
        using var schema = typeof(InventoryRepository).Assembly
            .GetManifestResourceStream("InventoryDesk.Schema.sql")!;
        using var reader = new StreamReader(schema);
        command.CommandText = reader.ReadToEnd();
        command.ExecuteNonQuery();
    }

    public List<InventoryItem> Find(string filter)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, category, quantity, price_cents
            FROM items
            WHERE name LIKE $pattern ESCAPE '!' OR category LIKE $pattern ESCAPE '!'
            ORDER BY name COLLATE NOCASE, id;
            """;
        string escaped = filter.Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");
        command.Parameters.AddWithValue("$pattern", $"%{escaped}%");

        using var reader = command.ExecuteReader();
        var items = new List<InventoryItem>();
        while (reader.Read())
        {
            items.Add(new InventoryItem(reader.GetInt32(0), reader.GetString(1),
                reader.GetString(2), reader.GetInt32(3), reader.GetInt64(4)));
        }
        return items;
    }

    public void Add(InventoryItem item) => Save("""
        INSERT INTO items (name, category, quantity, price_cents)
        VALUES ($name, $category, $quantity, $price);
        """, item);

    public bool Update(InventoryItem item) => Save("""
        UPDATE items SET name = $name, category = $category, quantity = $quantity, price_cents = $price
        WHERE id = $id;
        """, item) == 1;

    public bool Delete(int id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM items WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() == 1;
    }

    private int Save(string sql, InventoryItem item)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$name", item.Name);
        command.Parameters.AddWithValue("$category", item.Category);
        command.Parameters.AddWithValue("$quantity", item.Quantity);
        command.Parameters.AddWithValue("$price", item.PriceCents);
        if (item.Id != 0)
            command.Parameters.AddWithValue("$id", item.Id);
        return command.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
