namespace InventoryDesk;

internal sealed record InventoryItem(int Id, string Name, string Category, int Quantity, long PriceCents)
{
    public decimal UnitPrice => PriceCents / 100m;
}
