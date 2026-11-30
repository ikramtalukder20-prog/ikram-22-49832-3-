using Microsoft.Data.Sqlite;

namespace InventoryDesk;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        string databasePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "InventoryDesk", "inventory.db");
        try
        {
            using var form = new InventoryForm(new InventoryRepository(databasePath));
            Application.Run(form);
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"The inventory database could not be opened.\n\n{databasePath}\n\n{ex.Message}",
                "Inventory Desk", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
