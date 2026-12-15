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
    public const string PluginVersion = "1.1.0";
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

    private static Sprite plates, key;

    private static Sprite LoadSprite(string file)
    {
        using var stream = typeof(Plugin).Assembly.GetManifestResourceStream("LiteStack." + file);
        using var buffer = new System.IO.MemoryStream();
        stream.CopyTo(buffer);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
        texture.LoadImage(buffer.ToArray(), true);
        texture.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
    }

    private static void AddButton(InventoryGui gui, bool chest)
    {
        var weight = chest ? gui.m_containerWeight : gui.m_weight;
        var original = (RectTransform)weight.transform.parent;
        var tab = Instantiate(original, original.parent, false);
        tab.name = "LiteStackTab";
        tab.SetSiblingIndex(original.GetSiblingIndex() + 1);
        foreach (var graphic in tab.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        // The wood sits behind the inventory frame. Hit-test in front, excluding
        // the 14 units hidden under the frame so adjacent item slots stay usable.
        var hit = new GameObject("LiteStack", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        hit.gameObject.layer = tab.gameObject.layer;
        hit.transform.SetParent(tab.parent, false);
        hit.rectTransform.sizeDelta = tab.rect.size;
        hit.color = Color.clear;
        hit.raycastPadding = new Vector4(14, 0, 0, 0);
        var icon = tab.Find("weight_icon").GetComponent<Image>();
        icon.transform.SetParent(hit.transform, false);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(.5f, 1);
        icon.rectTransform.anchoredPosition = new Vector2(6, -2);
        icon.raycastTarget = true;
        if (!plates) plates = LoadSprite("plates.png");
        icon.sprite = plates;
        icon.color = Color.white;
        var label = tab.GetComponentInChildren<TMP_Text>(true);
        label.text = "Stack";
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.yellow;

        var face = new GameObject("Stack key", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        face.gameObject.layer = tab.gameObject.layer;
        face.transform.SetParent(hit.transform, false);
        if (!key) key = LoadSprite("key.png");
        face.sprite = key;
        face.rectTransform.sizeDelta = new Vector2(56, 24);
        face.rectTransform.anchoredPosition = new Vector2(6, -5);
        label.rectTransform.SetParent(face.transform, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(2, 2);
        label.rectTransform.offsetMax = new Vector2(-2, 0);
        face.raycastTarget = false;

        var button = hit.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.highlightedColor = new Color(1.28f, 1.22f, 1.12f);
        colors.pressedColor = new Color(.68f, .65f, .6f);
        colors.fadeDuration = .08f;
        button.colors = colors;
        // ButtonSfx registers an unconditional listener. Only use its prefab for a no-op.
        var click = gui.m_takeAllButton.GetComponent<ButtonSfx>();
        if (!click || !click.m_sfxPrefab)
            click = gui.m_stackAllButton.GetComponent<ButtonSfx>();
        var regularClick = click ? click.m_sfxPrefab : null;
        var dust = StackDust.Attach(face.rectTransform);
        button.onClick.AddListener(() =>
        {
            if (TryStack(gui, chest))
            {
                dust.Play();
                if (gui.m_moveItemEffects?.HasEffects() == true)
                {
                    gui.m_moveItemEffects.Create(gui.transform.position, Quaternion.identity);
                    return;
                }
            }
            if (regularClick) Instantiate(regularClick);
        });
        hit.gameObject.AddComponent<StackPosition>().Setup(tab, original,
            chest ? null : (RectTransform)gui.m_armor.transform.parent, face.rectTransform);
    }

    private static bool TryStack(InventoryGui gui, bool chest)
    {
        var player = Player.m_localPlayer;
        if (!player || player.IsTeleporting() || Drag(gui) != null) return false;
        Inventory inventory;
        if (chest)
        {
            var container = Current(gui);
            if (!container || !container.IsOwner() || !gui.m_container.gameObject.activeInHierarchy) return false;
            inventory = container.GetInventory();
        }
        else
        {
            inventory = player.GetInventory();
        }

        if (!Stacking.Merge(inventory)) return false;
        Changed(inventory, false, false);
        return true;
    }
}

internal sealed class StackPosition : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler,
    UnityEngine.EventSystems.IPointerUpHandler
{
    private RectTransform tab, weight, armor, face;
    private Vector2 rest;

    internal void Setup(RectTransform target, RectTransform scale, RectTransform shield, RectTransform key)
    {
        tab = target;
        weight = scale;
        armor = shield;
        face = key;
        rest = key.anchoredPosition;
        LateUpdate();
    }

    private void LateUpdate()
    {
        var center = weight.TransformPoint(weight.rect.center);
        if (armor)
            center.y = (center.y + armor.TransformPoint(armor.rect.center).y) * .5f;
        else
            center += weight.TransformVector(Vector3.up * 78);
        transform.position = center;
        tab.position += center - tab.TransformPoint(tab.rect.center);
    }

    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData data)
    {
        if (data.button == UnityEngine.EventSystems.PointerEventData.InputButton.Left)
            face.anchoredPosition = rest + Vector2.down;
    }

    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData data) => face.anchoredPosition = rest;

    private void OnDisable()
    {
        if (face) face.anchoredPosition = rest;
    }
}
