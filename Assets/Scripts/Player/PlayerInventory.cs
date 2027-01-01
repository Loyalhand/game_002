using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// E picks up the item you're looking at and Tab opens the inventory, where items are dragged between slots.
// Decides where items go for the equipment window and the hotbar too.
[RequireComponent(typeof(PlayerStats))]
public class PlayerInventory : MonoBehaviour
{
    private PlayerStats stats;

    public bool IsOpen => window != null && window.activeSelf;

    // Picked-up objects are deactivated and kept, so dropping one restores its model and settings.
    private List<Item>[] slots;
    private ItemSlot[] squares;
    private GameObject window;
    private Text prompt, weightLabel;
    private Camera view;
    private LookSettings settings;
    private PlayerEquipment equipment;
    private PlayerHotbar hotbar;

    // Early, so the other player scripts find it when they start.
    private void Awake()
    {
        if (!TryGetComponent(out equipment)) equipment = gameObject.AddComponent<PlayerEquipment>();
        if (!TryGetComponent(out hotbar)) hotbar = gameObject.AddComponent<PlayerHotbar>();
    }

    private void Start()
    {
        stats = GetComponent<PlayerStats>();
        view = GetComponentInChildren<Camera>();
        settings = GetComponent<LookSettings>();
        slots = new List<Item>[stats.slotCount];
        for (int i = 0; i < slots.Length; i++) slots[i] = new List<Item>();
        BuildUi();
        window.SetActive(false);
    }

    private void Update()
    {
        bool busy = !CanUseKeys;
        Keyboard keyboard = Keyboard.current;
        if (!busy && keyboard.tabKey.wasPressedThisFrame) SetOpen(!IsOpen);
        // Set once per frame, because every change makes the text redraw.
        prompt.text = busy || IsOpen ? "" : LookForItem(keyboard);
    }

    // False while a menu, the console or dev view has the keyboard.
    public bool CanUseKeys => Keyboard.current != null && !settings.IsOpen && !DebugView.MouseMode && !GameConsole.IsOpen;

    // Picks up the aimed item if E is pressed, and returns what the prompt should say.
    private string LookForItem(Keyboard keyboard)
    {
        float carried = CarriedWeight;
        bool overloaded = stats.IsOverloaded(carried);
        string message = overloaded ? "Overloaded: press Tab and drop something" : "";
        Item item = FindAimedItem();
        if (item == null) return message;

        int slot = FindSlot(item);
        bool tooHeavy = !stats.CanCarry(carried + item.weight);
        if (!overloaded)
            message = slot < 0 ? "Inventory full" : tooHeavy ? item.itemName + " is too heavy to carry"
                : "[E] Pick up " + item.itemName + (stats.IsOverloaded(carried + item.weight) ? " (will overload you)" : "");
        if (slot >= 0 && !tooHeavy && keyboard.eKey.wasPressedThisFrame) Add(item);
        return message;
    }

    // Total weight of everything in the inventory, and of everything equipped.
    public float CarriedWeight
    {
        get
        {
            float total = equipment.Weight;
            foreach (var slot in slots)
                foreach (var held in slot) total += held.weight;
            return total;
        }
    }

    // The item under the crosshair, or else the reachable one with a visible part closest to it.
    private Item FindAimedItem()
    {
        Transform eye = view.transform;
        if (Physics.Raycast(eye.position, eye.forward, out RaycastHit direct, stats.interactReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Item aimed = direct.collider.GetComponentInParent<Item>();
            if (aimed != null) return aimed;
        }

        Item best = null;
        float bestAngle = stats.aimAssist;
        int count = Scan.Sphere(eye.position, stats.interactReach);
        for (int i = 0; i < count; i++)
        {
            Collider other = Scan.Touching[i];
            Item item = other.GetComponentInParent<Item>();
            if (item == null) continue;
            FindParts(other, eye);
            foreach (Vector3 part in parts)
            {
                Vector3 line = part - eye.position;
                float angle = Vector3.Angle(eye.forward, line);
                if (line.magnitude > stats.interactReach || angle >= bestAngle || IsBlocked(eye.position, line)) continue;
                best = item;
                bestAngle = angle;
            }
        }
        return best;
    }

    private readonly List<Vector3> parts = new List<Vector3>();

    // Points on the item to aim at: its centre, its ends, and the spots nearest the crosshair.
    private void FindParts(Collider shape, Transform eye)
    {
        parts.Clear();
        Bounds bounds = shape.bounds;
        parts.Add(bounds.center);
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
            parts.Add(shape.ClosestPoint(bounds.center + Vector3.Scale(bounds.extents, corner)));
        }
        const int Steps = 12;
        for (int i = 1; i <= Steps; i++) parts.Add(shape.ClosestPoint(eye.position + eye.forward * (stats.interactReach * i / Steps)));
    }

    // No picking things up through walls. Other items never block.
    private bool IsBlocked(Vector3 from, Vector3 line)
    {
        // Stops just short, so the floor an item rests on doesn't count.
        float distance = line.magnitude - 0.02f;
        if (distance <= 0f) return false;
        int count = Scan.Ray(from, line.normalized, distance);
        for (int i = 0; i < count; i++)
            if (!Scan.Hits[i].transform.IsChildOf(transform) && Scan.Hits[i].collider.GetComponentInParent<Item>() == null) return true;
        return false;
    }

    public void SetOpen(bool open)
    {
        window.SetActive(open);
        equipment.SetOpen(open);
        if (open) Refresh();
        else ItemSlot.CancelDrag();
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
    }

    // A matching stack with room comes first, then an empty slot. -1 means full.
    private int FindSlot(Item item)
    {
        int empty = -1;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i].Count == 0) { if (empty < 0) empty = i; continue; }
            Item held = slots[i][0];
            if (held.itemName == item.itemName && slots[i].Count < held.StackLimit) return i;
        }
        return empty;
    }

    // Puts an item in the inventory. Returns false if there is no room.
    public bool Add(Item item)
    {
        int slot = FindSlot(item);
        if (slot < 0) return false;
        slots[slot].Add(item);
        item.gameObject.SetActive(false);
        Refresh();
        return true;
    }

    // Everything dragging can do. "to" is null when something was let go outside the windows.
    public void Move(ItemSlot from, ItemSlot to)
    {
        if (!IsOpen) return; // The hotbar stays on screen, but only works with the mouse while the inventory is open.

        // The free hotbar slots only point at items, so dragging off one just clears it.
        if (from.Kind == SlotKind.Hotbar && PlayerHotbar.IsFree(from.Index))
        {
            if (to != null && to.Kind == SlotKind.Hotbar && PlayerHotbar.IsFree(to.Index)) hotbar.SwapAssigned(from.Index, to.Index);
            else hotbar.Assign(from.Index, null);
            return;
        }

        // The fixed ones stand for the weapon and off-hand slots.
        bool fromBag = from.Kind == SlotKind.Bag;
        int source = from.Kind == SlotKind.Hotbar ? PlayerHotbar.WornSlot(from.Index) : from.Index;
        if (to == null)
        {
            if (fromBag) DropStack(source);
            else DropWorn(source);
            return;
        }
        if (to.Kind == SlotKind.Hotbar && PlayerHotbar.IsFree(to.Index))
        {
            hotbar.Assign(to.Index, fromBag ? slots[source][0] : equipment.ItemAt(source));
            return;
        }

        bool toBag = to.Kind == SlotKind.Bag;
        int target = to.Kind == SlotKind.Hotbar ? PlayerHotbar.WornSlot(to.Index) : to.Index;
        if (fromBag && toBag) MoveStack(source, target);
        else if (fromBag) Equip(source, target);
        else if (toBag) TakeOff(source, target);
        else if (PlayerEquipment.TypeOf(source) == PlayerEquipment.TypeOf(target))
        {
            Equipment other = equipment.At(target);
            equipment.Set(target, equipment.At(source));
            equipment.Set(source, other);
        }
    }

    // Right-click: equips from the inventory, takes off from anywhere else.
    public void QuickUse(ItemSlot slot)
    {
        if (!IsOpen) return;
        if (slot.Kind == SlotKind.Hotbar) Toggle(hotbar.At(slot.Index));
        else if (slot.Kind == SlotKind.Worn) TakeOff(slot.Index);
        else if (slots[slot.Index].Count > 0 && slots[slot.Index][0].TryGetComponent(out Equipment piece)) Equip(slot.Index, equipment.SlotFor(piece));
    }

    // Puts an item the player has on, or takes it off if it is already on.
    public void Toggle(Item item)
    {
        if (item == null) return;
        int place = equipment.Find(item);
        if (place >= 0) { TakeOff(place); return; }
        int slot = System.Array.FindIndex(slots, stack => stack.Contains(item));
        if (slot < 0 || !item.TryGetComponent(out Equipment piece)) return;
        Equip(slot, equipment.SlotFor(piece));
    }

    // Joins two stacks of the same item as far as they fit, otherwise swaps them.
    private void MoveStack(int from, int to)
    {
        List<Item> a = slots[from], b = slots[to];
        if (from == to || a.Count == 0) return;
        if (b.Count > 0 && b[0].itemName == a[0].itemName && b.Count < b[0].StackLimit)
        {
            while (a.Count > 0 && b.Count < b[0].StackLimit)
            {
                b.Add(a[a.Count - 1]);
                a.RemoveAt(a.Count - 1);
            }
        }
        else (slots[from], slots[to]) = (b, a);
        Refresh();
    }

    // Moves an item to an equipment slot of its kind. Whatever it replaces takes its place. Equipment never stacks, so there is only one.
    private void Equip(int slot, int place)
    {
        List<Item> stack = slots[slot];
        if (stack.Count == 0 || !stack[0].TryGetComponent(out Equipment piece) || piece.Type != PlayerEquipment.TypeOf(place)) return;
        Item old = equipment.ItemAt(place);
        stack.Clear();
        if (old != null) stack.Add(old);
        equipment.Set(place, piece);
    }

    // Moves an equipped item to an inventory slot, or to the first with room. It stays on if it doesn't fit.
    private void TakeOff(int place, int slot = -1)
    {
        Item item = equipment.ItemAt(place);
        if (item == null) return;
        if (slot < 0) slot = FindSlot(item);
        if (slot < 0) return;

        List<Item> stack = slots[slot];
        if (stack.Count == 0 || (stack[0].itemName == item.itemName && stack.Count < stack[0].StackLimit))
        {
            stack.Add(item);
            equipment.Set(place, null);
        }
        else Equip(slot, place); // Swaps if that item can go there, otherwise does nothing.
    }

    private void DropStack(int slot)
    {
        List<Item> stack = slots[slot];
        for (int i = 0; i < stack.Count; i++) Throw(stack[i], i);
        stack.Clear();
        Refresh();
    }

    private void DropWorn(int place)
    {
        Item item = equipment.ItemAt(place);
        if (item == null) return;
        Throw(item, 0);
        equipment.Set(place, null);
    }

    // Puts an item in front of the player, stopping short of walls. Several at once are stacked upwards.
    private void Throw(Item item, int height)
    {
        Vector3 forward = transform.forward;
        float distance = 1.5f;
        if (Physics.Raycast(view.transform.position, forward, out RaycastHit wall, distance))
            distance = Mathf.Max(0f, wall.distance - 0.4f);
        Vector3 position = view.transform.position + forward * distance + Vector3.up * (height * 0.4f);
        item.gameObject.SetActive(true);
        item.transform.position = position;
        // Toss it forward and let physics land it.
        if (!item.TryGetComponent(out Rigidbody body)) return;
        body.position = position;
        body.linearVelocity = forward * 2f;
        body.angularVelocity = Vector3.zero;
    }

    // Updates every window and the hotbar.
    public void Refresh()
    {
        for (int i = 0; i < slots.Length; i++) squares[i].Show(slots[i].Count > 0 ? slots[i][0] : null, slots[i].Count);

        // Yellow while slowed down, red when overloaded.
        float carried = CarriedWeight;
        weightLabel.text = "Weight " + carried.ToString("0.#") + " / " + stats.WeightLimit.ToString("0.#");
        weightLabel.color = stats.IsOverloaded(carried) ? Color.red : stats.IsSlowed(carried) ? Color.yellow : Color.white;
        equipment.Refresh();
        hotbar.Refresh();
    }

    private void BuildUi()
    {
        Transform hud = Ui.MakeCanvas("InventoryHud", -1);
        Text crosshair = Ui.MakeText(hud, 28, Vector2.zero, new Vector2(40, 40));
        crosshair.text = "+";
        prompt = Ui.MakeText(hud, 28, new Vector2(0, -60), new Vector2(600, 40));

        window = Ui.MakeCanvas("InventoryWindow", 0).gameObject;
        window.AddComponent<GraphicRaycaster>();
        Image panel = Ui.MakeImage(window.transform, new Color(0.1f, 0.1f, 0.1f, 0.9f), Vector2.zero, new Vector2(760, 700));
        Ui.MakeText(panel.transform, 36, new Vector2(0, 310), new Vector2(700, 50)).text = "Inventory";
        weightLabel = Ui.MakeText(panel.transform, 22, new Vector2(0, 280), new Vector2(700, 30));
        Ui.MakeText(panel.transform, 22, new Vector2(0, -315), new Vector2(700, 40)).text = "Drag to move, equip or assign. Drag outside to drop. Right-click equips.";

        squares = new ItemSlot[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            var position = new Vector2((i % 5 - 2) * 140, 200 - (i / 5) * 140);
            squares[i] = ItemSlot.Create(panel.transform, SlotKind.Bag, i, position, 128f, 18, Move, QuickUse);
        }
    }
}
