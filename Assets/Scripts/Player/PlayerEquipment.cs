using System;
using UnityEngine;
using UnityEngine.UI;

// What the player is wearing and holding. Equipped items leave the inventory, but their weight still counts.
// PlayerInventory moves items in and out.
[RequireComponent(typeof(PlayerStats), typeof(PlayerInventory))]
public class PlayerEquipment : MonoBehaviour
{
    // Three rows of three, in the order they are drawn.
    private static readonly EquipmentType[] Layout =
    {
        EquipmentType.Ring, EquipmentType.Head, EquipmentType.Pendant,
        EquipmentType.Weapon, EquipmentType.Chest, EquipmentType.OffHand,
        EquipmentType.Ring, EquipmentType.Legs, EquipmentType.Arms
    };

    private readonly Equipment[] worn = new Equipment[Layout.Length];
    private PlayerStats stats;
    private PlayerInventory inventory;
    private GameObject window;
    private ItemSlot[] slots;
    private Text total;

    public Weapon Weapon { get; private set; }
    public float ExperienceBonus { get; private set; }

    public float Weight
    {
        get
        {
            float sum = 0f;
            foreach (var piece in worn)
                if (piece != null) sum += piece.Item.weight;
            return sum;
        }
    }

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        inventory = GetComponent<PlayerInventory>();
        BuildWindow();
    }

    public static EquipmentType TypeOf(int slot) => Layout[slot];
    public static int FirstOf(EquipmentType type) => Array.IndexOf(Layout, type);

    public Equipment At(int slot) => worn[slot];
    public Item ItemAt(int slot) => worn[slot] != null ? worn[slot].Item : null;

    // Where an item is worn, or -1.
    public int Find(Item item) => item == null ? -1 : Array.FindIndex(worn, piece => piece != null && piece.Item == item);

    // The slot a piece would go into: an empty one if there is one, otherwise the first of its kind.
    public int SlotFor(Equipment piece)
    {
        for (int i = 0; i < Layout.Length; i++)
            if (Layout[i] == piece.Type && worn[i] == null) return i;
        return FirstOf(piece.Type);
    }

    // Puts a piece in a slot, or empties the slot with null. Whatever was there has to be dealt with by the caller.
    public void Set(int slot, Equipment piece)
    {
        worn[slot] = piece;
        Weapon = null;
        ExperienceBonus = 0f;
        foreach (var each in worn)
        {
            if (each == null) continue;
            ExperienceBonus += each.ExperienceBonus;
            if (each is Weapon held) Weapon = held;
        }
        inventory.Refresh();
    }

    public void SetOpen(bool open) => window.SetActive(open);

    public void Refresh()
    {
        for (int i = 0; i < worn.Length; i++) slots[i].Show(ItemAt(i));
        total.text = "Experience x" + stats.ExperienceMultiplier.ToString("0.##");
    }

    // Sits to the left of the inventory and opens with it.
    private void BuildWindow()
    {
        window = Ui.MakeCanvas("EquipmentWindow", 0).gameObject;
        window.AddComponent<GraphicRaycaster>();
        Image panel = Ui.MakeImage(window.transform, new Color(0.1f, 0.1f, 0.1f, 0.9f), new Vector2(-560f, 0f), new Vector2(330f, 700f));
        Ui.MakeText(panel.transform, 30, new Vector2(0f, 310f), new Vector2(310f, 50f)).text = "Equipment";
        total = Ui.MakeText(panel.transform, 22, new Vector2(0f, 275f), new Vector2(310f, 30f));
        Ui.MakeText(panel.transform, 22, new Vector2(0f, -315f), new Vector2(310f, 40f)).text = "Right-click takes off.";

        slots = new ItemSlot[Layout.Length];
        for (int i = 0; i < Layout.Length; i++)
        {
            var position = new Vector2((i % 3 - 1) * 106f, 155f - (i / 3) * 175f);
            string title = Layout[i] == EquipmentType.OffHand ? "Off hand" : Layout[i].ToString();
            Ui.MakeText(panel.transform, 20, position + new Vector2(0f, 64f), new Vector2(104f, 26f)).text = title;
            slots[i] = ItemSlot.Create(panel.transform, SlotKind.Worn, i, position, 98f, 15, inventory.Move, inventory.QuickUse);
        }
        window.SetActive(false);
    }
}
