using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum SlotKind { Bag, Worn, Hotbar }

// A square that shows an item and can be dragged from, dropped on and right-clicked. PlayerInventory decides what that does.
public class ItemSlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler
{
    private static ItemSlot dragged;
    private static Image ghost; // Follows the mouse while dragging.

    public SlotKind Kind { get; private set; }
    public int Index { get; private set; }

    // From the first slot to the second. The second is null when it was let go outside every window.
    private Action<ItemSlot, ItemSlot> moved;
    private Action<ItemSlot> rightClicked;
    private Image icon;
    private Text label;

    public static ItemSlot Create(Transform parent, SlotKind kind, int index, Vector2 position, float size, int fontSize,
        Action<ItemSlot, ItemSlot> moved, Action<ItemSlot> rightClicked)
    {
        Image box = Ui.MakeImage(parent, new Color(0.25f, 0.25f, 0.25f), position, new Vector2(size, size));
        var slot = box.gameObject.AddComponent<ItemSlot>();
        slot.Kind = kind;
        slot.Index = index;
        slot.moved = moved;
        slot.rightClicked = rightClicked;
        slot.icon = Ui.MakeImage(box.transform, Color.white, new Vector2(0f, size * 0.13f), new Vector2(size, size) * 0.5f);
        slot.icon.raycastTarget = false;
        slot.label = Ui.MakeText(box.transform, fontSize, new Vector2(0f, size * -0.33f), new Vector2(size - 2f, size * 0.32f));
        // Long names shrink instead of being cut off.
        slot.label.resizeTextForBestFit = true;
        slot.label.resizeTextMinSize = 8;
        slot.label.resizeTextMaxSize = fontSize;
        slot.Show(null);
        return slot;
    }

    public void Show(Item item, int count = 1)
    {
        icon.enabled = item != null;
        if (item != null) icon.color = item.iconColor;
        label.text = item == null ? "" : count > 1 ? item.itemName + " x" + count : item.itemName;
    }

    // Ends a drag without moving anything.
    public static void CancelDrag()
    {
        dragged = null;
        if (ghost != null) ghost.enabled = false;
    }

    public void OnBeginDrag(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || !icon.enabled) return;
        dragged = this;
        if (ghost == null)
        {
            ghost = Ui.MakeImage(Ui.MakeCanvas("DraggedItem", 1), Color.white, Vector2.zero, new Vector2(56f, 56f));
            ghost.raycastTarget = false;
        }
        ghost.enabled = true;
        ghost.color = icon.color;
        ghost.transform.position = data.position;
    }

    public void OnDrag(PointerEventData data)
    {
        if (dragged == this) ghost.transform.position = data.position;
    }

    // Unity calls this on the slot under the mouse, before OnEndDrag.
    public void OnDrop(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || dragged == null) return;
        ItemSlot from = dragged;
        CancelDrag();
        if (from != this) moved(from, this);
    }

    public void OnEndDrag(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || dragged != this) return;
        CancelDrag();
        // Letting go on a window but not on a slot does nothing.
        if (data.pointerCurrentRaycast.gameObject == null) moved(this, null);
    }

    public void OnPointerClick(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Right && !data.dragging) rightClicked(this);
    }
}
