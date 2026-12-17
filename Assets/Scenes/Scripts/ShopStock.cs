using System.Collections.Generic;

// What a Shop node sells, and whether the player can pay. Plain C# (no Unity calls) so it can be tested outside
// the editor. ShopController uses it with the node's own random numbers, so a shop always offers the same stock.
public static class ShopStock
{
    public const int Slots = 6; // cards on the shop screen

    // min..max different items (fewer if there aren't that many), in a random order.
    public static List<string> Pick(IReadOnlyList<ItemDef> items, System.Random rng, int min = 4, int max = 6)
    {
        var ids = new List<string>();
        if (items == null) return ids;
        foreach (ItemDef item in items)
            if (item != null && !string.IsNullOrEmpty(item.id) && !ids.Contains(item.id)) ids.Add(item.id);

        int count = System.Math.Min(rng.Next(min, max + 1), ids.Count);
        // Partial Fisher-Yates: the first `count` entries end up a random selection.
        for (int i = 0; i < count; i++)
        {
            int swap = rng.Next(i, ids.Count);
            (ids[i], ids[swap]) = (ids[swap], ids[i]);
        }
        ids.RemoveRange(count, ids.Count - count);
        return ids;
    }

    public static bool CanAfford(int gold, int price) => gold >= price;

    // Coins for an item. One added to items.json without a price costs this, so nothing is ever free by mistake.
    public const int DefaultPrice = 15;

    public static int PriceOf(ItemDef item) => item != null && item.price > 0 ? item.price : DefaultPrice;
}
