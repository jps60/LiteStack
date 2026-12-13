using System;
using BepInEx;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Item = ItemDrop.ItemData;

namespace LiteStack;

[BepInPlugin("swiftfingers.valheim.litestack", "LiteStack", PluginVersion)]
[HarmonyPatch(typeof(InventoryGui), "Awake")]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginVersion = "1.0.0";
    private static readonly AccessTools.FieldRef<InventoryGui, Container> Current =
        AccessTools.FieldRefAccess<InventoryGui, Container>("m_currentContainer");
    private static readonly AccessTools.FieldRef<InventoryGui, Item> Drag =
        AccessTools.FieldRefAccess<InventoryGui, Item>("m_dragItem");
    private static readonly Action<Inventory, bool, bool> Changed =
        (Action<Inventory, bool, bool>)AccessTools.Method(typeof(Inventory), "Changed",
            new[] { typeof(bool), typeof(bool) }).CreateDelegate(typeof(Action<Inventory, bool, bool>));

    private void Awake() => new Harmony(Info.Metadata.GUID).PatchAll(typeof(Plugin));

    private static void Postfix(InventoryGui __instance)
    {
        AddButton(__instance, false);
        AddButton(__instance, true);
    }

    private static void AddButton(InventoryGui gui, bool chest)
    {
        var panel = chest ? gui.m_container : gui.m_player;
        var weight = chest ? gui.m_containerWeight : gui.m_weight;
        // Keep the native tab's layering behind the inventory frame.
        var original = (RectTransform)weight.transform.parent;
        var tab = Instantiate(original, original.parent, false);
        tab.name = "LiteStackTab";
        tab.SetSiblingIndex(original.GetSiblingIndex() + 1);
        foreach (var graphic in tab.GetComponentsInChildren<Graphic>(true))
        {
            graphic.raycastTarget = false;
            if (graphic is TMP_Text || graphic.name.IndexOf("icon", StringComparison.OrdinalIgnoreCase) >= 0)
                graphic.enabled = false;
        }
        var button = Instantiate(gui.m_takeAllButton, panel, false);
        button.name = "LiteStack";
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() => Click(gui, chest));
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        // The template also binds Take All to a controller shortcut.
        var shortcut = button.GetComponent<UIGamePad>();
        if (shortcut) { shortcut.enabled = false; Destroy(shortcut); }
        var hint = button.transform.Find("gamepad_hint");
        if (hint) Destroy(hint.gameObject);
        var label = button.transform.Find("Text").GetComponent<TMP_Text>();
        label.text = "Stack";
        label.enableAutoSizing = true;
        label.fontSizeMin = 12;
        label.fontSizeMax = 18;
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(62, 34);
        button.gameObject.SetActive(true);
        button.gameObject.AddComponent<StackPosition>().Setup(rect, tab, weight.rectTransform,
            chest ? null : gui.m_armor.rectTransform);
    }

    private static void Click(InventoryGui gui, bool chest)
    {
        var player = Player.m_localPlayer;
        if (!player || player.IsTeleporting() || Drag(gui) != null) return;
        if (!chest)
        {
            Merge(player.GetInventory());
            return;
        }
        var container = Current(gui);
        if (container && container.IsOwner() && gui.m_container.gameObject.activeInHierarchy)
            Merge(container.GetInventory());
    }

    private static void Merge(Inventory inventory)
    {
        if (Stacking.Merge(inventory)) Changed(inventory, false, false);
    }
}

internal sealed class StackPosition : MonoBehaviour
{
    private RectTransform button, tab, weight, armor;

    internal void Setup(RectTransform rect, RectTransform backing, RectTransform scale, RectTransform shield)
    {
        button = rect;
        tab = backing;
        weight = scale;
        armor = shield;
        LateUpdate();
    }

    private void LateUpdate()
    {
        var panel = button.parent;
        var pos = panel.InverseTransformPoint(weight.TransformPoint(weight.rect.center));
        if (armor)
            pos.y = (pos.y + panel.InverseTransformPoint(armor.TransformPoint(armor.rect.center)).y) / 2;
        else
            pos.y += 76;
        button.localPosition = pos;
        tab.position += button.position - tab.TransformPoint(tab.rect.center);
    }
}
