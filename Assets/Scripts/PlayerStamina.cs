using UnityEngine;
using UnityEngine.UI;

// Stamina used by sprinting, with a bar at the bottom of the screen.
[RequireComponent(typeof(PlayerStats))]
public class PlayerStamina : MonoBehaviour
{
    private PlayerStats stats;
    private float stamina;
    private float lastUseTime = float.NegativeInfinity;
    private bool exhausted;
    private Image fill;

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        stamina = stats.MaxStamina;
        BuildBar();
    }

    // True from running out until stamina reaches the recovery threshold.
    public bool IsExhausted => exhausted && !DebugView.IsActive;

    // Call once per frame while trying to sprint. Returns false if there isn't any stamina to use.
    public bool TryUse()
    {
        if (DebugView.IsActive) return true;
        if (exhausted) return false;

        stamina = Mathf.Max(0f, stamina - stats.drainPerSecond * Time.deltaTime);
        lastUseTime = Time.time;
        if (stamina <= 0f) exhausted = true;
        return true;
    }

    private void LateUpdate()
    {
        if (!DebugView.IsActive && Time.time - lastUseTime >= stats.regenDelay)
            stamina = Mathf.Min(stats.MaxStamina, stamina + stats.regenPerSecond * Time.deltaTime);
        // Changing to a class with less stamina lowers the maximum.
        stamina = Mathf.Min(stamina, stats.MaxStamina);
        if (stamina >= stats.MaxStamina * stats.recoveryThreshold) exhausted = false;

        fill.rectTransform.anchorMax = new Vector2(stamina / stats.MaxStamina, 1f);
        fill.color = exhausted ? new Color(0.85f, 0.25f, 0.2f) : new Color(0.95f, 0.75f, 0.2f);
    }

    private void BuildBar()
    {
        var canvas = new GameObject("StaminaHud", typeof(Canvas), typeof(CanvasScaler));
        var settings = canvas.GetComponent<Canvas>();
        settings.renderMode = RenderMode.ScreenSpaceOverlay;
        settings.sortingOrder = -1; // Draw behind the settings menu.
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var back = new GameObject("Background", typeof(Image)).GetComponent<Image>();
        back.transform.SetParent(canvas.transform, false);
        back.color = new Color(0f, 0f, 0f, 0.6f);
        var rect = back.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 40f);
        rect.sizeDelta = new Vector2(400f, 18f);

        fill = new GameObject("Fill", typeof(Image)).GetComponent<Image>();
        fill.transform.SetParent(back.transform, false);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
    }
}
