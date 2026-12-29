using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// E picks up the item you're looking at, Tab opens the inventory, clicking a slot drops one.
public class PlayerInventory : MonoBehaviour
{
    [SerializeField] private int slotCount = 20;
    [SerializeField] private float reach = 3f;

    public bool IsOpen => window != null && window.activeSelf;

    // Picked-up objects are deactivated and kept, so dropping one restores its model and settings.
    private List<GameObject>[] slots;
    private Image[] icons;
    private Text[] labels;
    private GameObject window;
    private Text prompt;
    private Camera view;
    private LookSettings settings;

    private void Start()
    {
        view = GetComponentInChildren<Camera>();
        settings = GetComponent<LookSettings>();
        slots = new List<GameObject>[slotCount];
        for (int i = 0; i < slotCount; i++) slots[i] = new List<GameObject>();
        BuildUi();
        window.SetActive(false);
    }

    private void Update()
    {
        prompt.text = "";
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || settings.IsOpen) return;
        if (keyboard.tabKey.wasPressedThisFrame) SetOpen(!IsOpen);
        if (IsOpen) return;

        if (!Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit, reach)) return;
        Item item = hit.collider.GetComponentInParent<Item>();
        if (item == null) return;

        int slot = FindSlot(item);
        prompt.text = slot < 0 ? "Inventory full" : "[E] Pick up " + item.itemName;
        if (slot >= 0 && keyboard.eKey.wasPressedThisFrame)
        {
            slots[slot].Add(item.gameObject);
            item.gameObject.SetActive(false);
            Refresh(slot);
        }
    }

    public void SetOpen(bool open)
    {
        window.SetActive(open);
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
            Item held = slots[i][0].GetComponent<Item>();
            if (held.itemName == item.itemName && slots[i].Count < held.maxStack) return i;
        }
        return empty;
    }

    private void Drop(int slot)
    {
        int count = slots[slot].Count;
        if (count == 0) return;
        GameObject dropped = slots[slot][count - 1];
        slots[slot].RemoveAt(count - 1);

        // Place it ahead of the player, stopping short of walls, then rest it on the ground.
        Vector3 forward = transform.forward;
        float distance = 1.5f;
        if (Physics.Raycast(view.transform.position, forward, out RaycastHit wall, distance))
            distance = Mathf.Max(0f, wall.distance - 0.4f);
        Vector3 position = view.transform.position + forward * distance;
        dropped.SetActive(true);
        dropped.transform.position = position;
        Physics.SyncTransforms();
        Collider shape = dropped.GetComponentInChildren<Collider>();
        float pivotHeight = dropped.transform.position.y - shape.bounds.min.y;
        shape.enabled = false;
        if (Physics.Raycast(position, Vector3.down, out RaycastHit ground, 50f))
            dropped.transform.position = ground.point + Vector3.up * pivotHeight;
        shape.enabled = true;
        Refresh(slot);
    }

    private void Refresh(int i)
    {
        int count = slots[i].Count;
        Item item = count > 0 ? slots[i][0].GetComponent<Item>() : null;
        icons[i].enabled = item != null;
        if (item != null) icons[i].color = item.iconColor;
        labels[i].text = item == null ? "" : item.itemName + " x" + count;
    }

    private void BuildUi()
    {
        Transform hud = MakeCanvas("InventoryHud", -1);
        Text crosshair = MakeText(hud, 28, Vector2.zero, new Vector2(40, 40));
        crosshair.text = "+";
        prompt = MakeText(hud, 28, new Vector2(0, -60), new Vector2(600, 40));

        window = MakeCanvas("InventoryWindow", 0).gameObject;
        window.AddComponent<GraphicRaycaster>();
        Image panel = MakeImage(window.transform, new Color(0.1f, 0.1f, 0.1f, 0.9f), Vector2.zero, new Vector2(760, 700));
        MakeText(panel.transform, 36, new Vector2(0, 310), new Vector2(700, 50)).text = "Inventory";
        MakeText(panel.transform, 22, new Vector2(0, -315), new Vector2(700, 40)).text = "Click a slot to drop one. Tab to close.";

        icons = new Image[slotCount];
        labels = new Text[slotCount];
        for (int i = 0; i < slotCount; i++)
        {
            int index = i;
            var position = new Vector2((i % 5 - 2) * 140, 200 - (i / 5) * 140);
            Image slot = MakeImage(panel.transform, new Color(0.25f, 0.25f, 0.25f), position, new Vector2(128, 128));
            slot.gameObject.AddComponent<Button>().onClick.AddListener(() => Drop(index));
            icons[i] = MakeImage(slot.transform, Color.white, new Vector2(0, 16), new Vector2(64, 64));
            icons[i].raycastTarget = false;
            icons[i].enabled = false;
            labels[i] = MakeText(slot.transform, 18, new Vector2(0, -44), new Vector2(124, 30));
        }
    }

    private static Transform MakeCanvas(string name, int order)
    {
        var canvas = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
        var component = canvas.GetComponent<Canvas>();
        component.renderMode = RenderMode.ScreenSpaceOverlay;
        component.sortingOrder = order;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas.transform;
    }

    private static Image MakeImage(Transform parent, Color color, Vector2 position, Vector2 size)
    {
        var image = new GameObject("Image", typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = size;
        return image;
    }

    private static Text MakeText(Transform parent, int fontSize, Vector2 position, Vector2 size)
    {
        var text = new GameObject("Label", typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = size;
        return text;
    }
}
