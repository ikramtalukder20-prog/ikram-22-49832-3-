# Inventory Desk

Inventory Desk is a C# Windows Forms app for tracking stock. It stores inventory in a local SQLite database and displays records in a read-only DataGridView. To edit a record, select its row and use the form beside the grid.

## Features

| Operation | How to use it |
| --- | --- |
| Create | Enter an item name, category, quantity, and unit price, then select **Add item**. |
| Read | View the inventory in the grid or search by item name or category. Clear the search to see all records. |
| Update | Select a row, change its values in the form, and select **Update**. |
| Delete | Select a row, select **Delete**, and confirm. Select **No** to keep the record. |
| Clear form | Deselect the current row and open a blank form for a new item. |

Item names and categories are required. The quantity is a whole number from 0 to 1,000,000. The unit price ranges from 0.00 to 999,999.99. The app stores prices as integer cents so values such as 19.99 are stored exactly.

## Screenshots

**Inventory list and new item form**

![Inventory grid showing two sample records beside the new item form](docs/screenshots/inventory.png)

**Search results**

![The search box filters the grid to Wireless Mouse](docs/screenshots/search.png)

**Editing a selected item**

![A selected row with quantity 18 and the Update and Delete buttons](docs/screenshots/edit.png)

**Delete confirmation**

![Inventory Desk asks for confirmation before deleting Wireless Mouse](docs/screenshots/delete.png)

## Run on Windows

1. Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
2. Open PowerShell in the folder containing `InventoryDesk.csproj`.
3. Run these commands.

```powershell
dotnet restore
dotnet run --project InventoryDesk.csproj
```

You can also open `InventoryDesk.csproj` in Visual Studio 2022 with the **.NET desktop development** workload and press **F5**. The grid starts empty on first launch. Add an item to get started.

## Database

The app creates `%LOCALAPPDATA%\InventoryDesk\inventory.db` on first start using [database/schema.sql](database/schema.sql). Data persists between launches. SQLite runs in-process and requires no separate server.

| Column | SQLite type | Purpose |
| --- | --- | --- |
| `id` | INTEGER | Automatically assigned primary key |
| `name` | TEXT | Item name, up to 100 characters |
| `category` | TEXT | Category, up to 60 characters |
| `quantity` | INTEGER | Number of units in stock |
| `price_cents` | INTEGER | Unit price stored in cents |

`InventoryForm` handles the editor, DataGridView binding, and validation. `InventoryRepository` owns SQLite access and runs parameterized queries. `InventoryItem` represents a record and exposes the decimal unit price displayed in the grid.

## Demonstration

Follow the [recording script](docs/demo-script.md) to demonstrate all four operations, search, and persistence.
