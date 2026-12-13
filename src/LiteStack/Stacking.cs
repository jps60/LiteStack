using System;
using System.Linq;
using Item = ItemDrop.ItemData;

namespace LiteStack;

internal static class Stacking
{
    internal static bool Merge(Inventory inventory)
    {
        // Fill equipped ammunition first so its equipped slot survives consolidation.
        var items = inventory.GetAllItemsInGridOrder().OrderByDescending(item => item.m_equipped).ToList();
        bool changed = false;
        for (int i = 0; i < items.Count; ++i)
        {
            var target = items[i];
            int space = target.m_shared.m_maxStackSize - target.m_stack;
            if (target.m_stack <= 0 || space <= 0) continue;
            for (int j = items.Count - 1; j > i && space > 0; --j)
            {
                var source = items[j];
                if (source.m_stack <= 0 || source.m_equipped ||
                    source.m_stack >= source.m_shared.m_maxStackSize || !Compatible(target, source)) continue;
                int amount = Math.Min(space, source.m_stack);
                target.m_stack += amount;
                source.m_stack -= amount;
                space -= amount;
                if (source.m_stack == 0) inventory.GetAllItems().Remove(source);
                changed = true;
            }
        }
        return changed;
    }

    private static bool Compatible(Item a, Item b) =>
        a.m_shared.m_name == b.m_shared.m_name && a.m_dropPrefab == b.m_dropPrefab &&
        a.m_shared.m_maxStackSize == b.m_shared.m_maxStackSize &&
        a.m_quality == b.m_quality && a.m_variant == b.m_variant && a.m_worldLevel == b.m_worldLevel &&
        a.m_cheated == b.m_cheated && a.m_crafterID == b.m_crafterID && a.m_crafterName == b.m_crafterName &&
        (!a.m_shared.m_useDurability || a.m_durability == b.m_durability) &&
        a.m_customData.Count == b.m_customData.Count &&
        a.m_customData.All(pair => b.m_customData.TryGetValue(pair.Key, out var value) && value == pair.Value);
}
