using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// E picks up the item you're looking at, Tab opens the inventory, clicking a slot drops one.
[RequireComponent(typeof(PlayerStats))]
public class PlayerInventory : MonoBehaviour
{
    private PlayerStats stats;

    public bool IsOpen => window != null && window.activeSelf;

    // Picked-up objects are deactivated and kept, so dropping one restores its model and settings.
    private List<Item>[] slots;
    private Image[] icons;
    private Text[] labels;
    private GameObject window;
    private Text prompt, weightLabel;
    private Camera view;
    private LookSettings settings;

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
        Keyboard keyboard = Keyboard.current;
        bool busy = keyboard == null || settings.IsOpen || DebugView.MouseMode || GameConsole.IsOpen;
        if (!busy && keyboard.tabKey.wasPressedThisFrame) SetOpen(!IsOpen);
        // Set once per frame, because every change makes the text redraw.
        prompt.text = busy || IsOpen ? "" : LookForItem(keyboard);
    }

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
        if (slot >= 0 && !tooHeavy && keyboard.eKey.wasPressedThisFrame)
        {
            slots[slot].Add(item);
            item.gameObject.SetActive(false);
            Refresh(slot);
        }
        return message;
    }

    // Total weight of everything in the inventory, including the equipped weapon.
    public float CarriedWeight
    {
        get
        {
            float total = 0f;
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
        if (open) for (int i = 0; i < slots.Length; i++) Refresh(i);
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
            if (held.itemName == item.itemName && slots[i].Count < held.maxStack) return i;
        }
        return empty;
    }

    private void Drop(int slot)
    {
        int count = slots[slot].Count;
        if (count == 0) return;
        Item dropped = slots[slot][count - 1];
        slots[slot].RemoveAt(count - 1);

        // Place it ahead of the player, stopping short of walls.
        Vector3 forward = transform.forward;
        float distance = 1.5f;
        if (Physics.Raycast(view.transform.position, forward, out RaycastHit wall, distance))
            distance = Mathf.Max(0f, wall.distance - 0.4f);
        Vector3 position = view.transform.position + forward * distance;
        dropped.gameObject.SetActive(true);
        dropped.transform.position = position;
        // Toss it forward and let physics land it.
        if (dropped.TryGetComponent(out Rigidbody body))
        {
            body.position = position;
            body.linearVelocity = forward * 2f;
            body.angularVelocity = Vector3.zero;
        }
        Refresh(slot);
    }

    private void Equip(int slot)
    {
        if (slots[slot].Count == 0 || !slots[slot][0].TryGetComponent(out Weapon weapon)) return;
        if (!TryGetComponent(out PlayerAttack attack)) return;
        attack.Equip(weapon);
        for (int i = 0; i < slots.Length; i++) Refresh(i);
    }

    private void Refresh(int i)
    {
        int count = slots[i].Count;
        Item item = count > 0 ? slots[i][0] : null;
        icons[i].enabled = item != null;
        if (item != null) icons[i].color = item.iconColor;
        labels[i].text = item == null ? "" : item.itemName + " x" + count;
        // The equipped weapon's name is yellow.
        bool equipped = item != null && TryGetComponent(out PlayerAttack attack) && attack.Equipped != null && attack.Equipped.gameObject == item.gameObject;
        labels[i].color = equipped ? Color.yellow : Color.white;
        if (equipped) labels[i].text = item.itemName;

        // Yellow while slowed down, red when overloaded.
        float carried = CarriedWeight;
        weightLabel.text = "Weight " + carried.ToString("0.#") + " / " + stats.WeightLimit.ToString("0.#");
        weightLabel.color = stats.IsOverloaded(carried) ? Color.red : stats.IsSlowed(carried) ? Color.yellow : Color.white;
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
        Ui.MakeText(panel.transform, 22, new Vector2(0, -315), new Vector2(700, 40)).text = "Left-click drops one. Right-click equips a weapon. Tab to close.";

        icons = new Image[slots.Length];
        labels = new Text[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            var position = new Vector2((i % 5 - 2) * 140, 200 - (i / 5) * 140);
            Image slot = Ui.MakeImage(panel.transform, new Color(0.25f, 0.25f, 0.25f), position, new Vector2(128, 128));
            slot.gameObject.AddComponent<Button>().onClick.AddListener(() => Drop(index));
            var rightClick = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            rightClick.callback.AddListener(data =>
            {
                if (((PointerEventData)data).button == PointerEventData.InputButton.Right) Equip(index);
            });
            slot.gameObject.AddComponent<EventTrigger>().triggers.Add(rightClick);
            icons[i] = Ui.MakeImage(slot.transform, Color.white, new Vector2(0, 16), new Vector2(64, 64));
            icons[i].raycastTarget = false;
            icons[i].enabled = false;
            labels[i] = Ui.MakeText(slot.transform, 18, new Vector2(0, -44), new Vector2(124, 30));
        }
    }
}
