using UnityEngine;
using UnityEngine.UI;

// Builds the pieces that the HUD and menus are made of. Sizes are for a 1920 x 1080 screen and scale with it.
public static class Ui
{
    // Menus use order 0 and the HUD -1, so menus draw on top.
    public static Transform MakeCanvas(string name, int order)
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

    public static Image MakeImage(Transform parent, Color color, Vector2 position, Vector2 size)
    {
        var image = new GameObject("Image", typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = size;
        return image;
    }

    public static Text MakeText(Transform parent, int fontSize, Vector2 position, Vector2 size)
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

    // A bar at the bottom of the screen. Returns the coloured part, to be set with Fill.
    public static Image MakeBar(Transform hud, Color color, float y, float height)
    {
        Image back = MakeImage(hud, new Color(0f, 0f, 0f, 0.6f), Vector2.zero, Vector2.zero);
        PinToBottom(back.rectTransform, new Vector2(0f, y), new Vector2(400f, height));
        back.rectTransform.pivot = new Vector2(0.5f, 0f);
        Image fill = MakeImage(back.transform, color, Vector2.zero, Vector2.zero);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        return fill;
    }

    // How full a bar is, from 0 to 1.
    public static void Fill(Image bar, float share) => bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(share), 1f);

    // Places something relative to the middle of the screen's bottom edge.
    public static void PinToBottom(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
