using UnityEngine;
using UnityEngine.UI;

// Stamina used by sprinting, with a bar at the bottom of the screen.
public class PlayerStamina : MonoBehaviour
{
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float drainPerSecond = 25f;
    [SerializeField] private float regenPerSecond = 15f;
    [SerializeField] private float regenDelay = 1f;
    [Tooltip("After running out, the fraction needed before sprinting again.")]
    [SerializeField, Range(0f, 1f)] private float recoveryThreshold = 0.25f;

    private float stamina;
    private float lastUseTime = float.NegativeInfinity;
    private bool exhausted;
    private Image fill;

    private void Awake()
    {
        stamina = maxStamina;
        BuildBar();
    }

    // True from running out until stamina reaches the recovery threshold.
    public bool IsExhausted => exhausted && !DebugView.IsActive;

    // Call once per frame while trying to sprint. Returns false if there isn't any stamina to use.
    public bool TryUse()
    {
        if (DebugView.IsActive) return true;
        if (exhausted) return false;

        stamina = Mathf.Max(0f, stamina - drainPerSecond * Time.deltaTime);
        lastUseTime = Time.time;
        if (stamina <= 0f) exhausted = true;
        return true;
    }

    private void LateUpdate()
    {
        if (!DebugView.IsActive && Time.time - lastUseTime >= regenDelay)
            stamina = Mathf.Min(maxStamina, stamina + regenPerSecond * Time.deltaTime);
        if (stamina >= maxStamina * recoveryThreshold) exhausted = false;

        fill.rectTransform.anchorMax = new Vector2(stamina / maxStamina, 1f);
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
