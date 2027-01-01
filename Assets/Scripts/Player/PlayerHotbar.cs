using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Four slots beside the health bar. The first always shows the equipped weapon and the second the off hand.
// Keys 1 and 2 put those away and bring them back. The player assigns items to the other two, and keys 3 and 4 put them on or take them off.
[RequireComponent(typeof(PlayerInventory), typeof(PlayerEquipment))]
public class PlayerHotbar : MonoBehaviour
{
    private const int Count = 4, FirstFree = 2;

    // What each key acts on: the last item worn for the first two, and the player's choice for the free ones.
    private readonly Item[] assigned = new Item[Count];
    private PlayerInventory inventory;
    private PlayerEquipment equipment;
    private ItemSlot[] slots;

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        equipment = GetComponent<PlayerEquipment>();

        Transform hud = Ui.MakeCanvas("Hotbar", -1);
        hud.gameObject.AddComponent<GraphicRaycaster>();
        slots = new ItemSlot[Count];
        for (int i = 0; i < Count; i++)
        {
            slots[i] = ItemSlot.Create(hud, SlotKind.Hotbar, i, Vector2.zero, 84f, 14, inventory.Move, inventory.QuickUse);
            Ui.PinToBottom((RectTransform)slots[i].transform, new Vector2(270f + i * 92f, 58f), new Vector2(84f, 84f));
            Text key = Ui.MakeText(slots[i].transform, 18, new Vector2(-30f, 29f), new Vector2(20f, 24f));
            key.text = (i + 1).ToString();
            key.color = Color.yellow;
        }
    }

    private void Update()
    {
        if (!inventory.CanUseKeys) return;
        for (int i = 0; i < Count; i++)
            if (Keyboard.current[Key.Digit1 + i].wasPressedThisFrame) inventory.Toggle(assigned[i]);
    }

    public static bool IsFree(int slot) => slot >= FirstFree;

    // The equipment slot that a fixed slot stands for.
    public static int WornSlot(int slot) => PlayerEquipment.FirstOf(slot == 0 ? EquipmentType.Weapon : EquipmentType.OffHand);

    public Item At(int slot) => IsFree(slot) ? assigned[slot] : equipment.ItemAt(WornSlot(slot));

    // Points a free slot at an item, or at nothing with null. An item can only be in one of them.
    public void Assign(int slot, Item item)
    {
        for (int i = FirstFree; i < Count; i++)
            if (assigned[i] == item) assigned[i] = null;
        assigned[slot] = item;
        Refresh();
    }

    public void SwapAssigned(int a, int b)
    {
        (assigned[a], assigned[b]) = (assigned[b], assigned[a]);
        Refresh();
    }

    public void Refresh()
    {
        for (int i = 0; i < Count; i++)
        {
            // Items are inactive while the player has them, so an active one has been dropped.
            if (assigned[i] != null && assigned[i].gameObject.activeSelf) assigned[i] = null;
            Item shown = At(i);
            if (shown != null) assigned[i] = shown;
            slots[i].Show(shown);
        }
    }
}
