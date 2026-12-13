using LiteStack;
using Item = ItemDrop.ItemData;

static void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}

var player = new Inventory(35, 22, 6, 4);
var chest = new Inventory(2, 7);
player.items[3].m_customData["id"] = "special";
Check(Stacking.Merge(player) && player.Counts == "50,13,4", "Partial stacks and custom data");
Check(chest.Counts == "2,7" && !Stacking.Merge(player), "Isolation and repeat clicks");
Check(Stacking.Merge(chest) && chest.Counts == "9" && player.Counts == "50,13,4", "Chest only");

var arrows = new Inventory(20, 50, 10);
var full = arrows.items[1];
var equipped = arrows.items[2];
equipped.m_equipped = true;
Check(Stacking.Merge(arrows) && arrows.items.SequenceEqual(new[] { full, equipped })
    && arrows.Counts == "50,30", "Equipped and full slots");

foreach (var change in new Action<Item>[] {
    i => i.m_shared.m_name = "Stone", i => i.m_dropPrefab = new object(),
    i => i.m_shared.m_maxStackSize = 20, i => i.m_quality++, i => i.m_variant++,
    i => i.m_worldLevel++, i => i.m_cheated = true, i => i.m_crafterID++,
    i => i.m_crafterName = "Other", i => i.m_customData["id"] = "different",
    i => i.m_durability++
})
{
    var inv = new Inventory(7, 3);
    foreach (var i in inv.items) { i.m_customData["id"] = "same"; i.m_shared.m_useDurability = true; }
    change(inv.items[1]);
    Check(!Stacking.Merge(inv) && inv.Counts == "7,3", "Incompatible items merged");
}

var random = new Random(47);
for (int n = 0; n < 1000; ++n)
{
    var inv = new Inventory(Enumerable.Range(0, random.Next(41)).Select(_ => random.Next(1, 51)).ToArray());
    int total = inv.items.Sum(i => i.m_stack);
    Stacking.Merge(inv);
    Check(inv.items.Sum(i => i.m_stack) == total && inv.items.Count == (total + 49) / 50
        && inv.items.All(i => i.m_stack is > 0 and <= 50) && !Stacking.Merge(inv), "Conservation or capacity");
}
Console.WriteLine("Stacking checks passed.");

// Minimal game doubles. The check project compiles the production merge implementation.
class Inventory(params int[] counts)
{
    public List<Item> items = counts.Select(n => new Item { m_stack = n }).ToList();
    public string Counts => string.Join(",", items.Select(i => i.m_stack));
    public List<Item> GetAllItems() => items;
    public List<Item> GetAllItemsInGridOrder() => items.ToList();
}

class ItemDrop
{
    public class ItemData
    {
        public Shared m_shared = new();
        public int m_stack, m_quality, m_variant, m_worldLevel;
        public bool m_equipped, m_cheated;
        public float m_durability;
        public long m_crafterID;
        public string m_crafterName = "";
        public object m_dropPrefab;
        public Dictionary<string, string> m_customData = new();
    }

    public class Shared
    {
        public string m_name = "Wood";
        public int m_maxStackSize = 50;
        public bool m_useDurability;
    }
}
