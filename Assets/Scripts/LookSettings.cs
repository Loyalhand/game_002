using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// In-game settings menu (Esc) for mouse sensitivity and field of view.
public class LookSettings : MonoBehaviour
{
    [Range(0.01f, 1f)] public float mouseSensitivity = 0.1f;
    [Range(40f, 110f)] public float fieldOfView = 60f;

    public bool IsOpen => menu != null && menu.activeSelf;

    private Camera view;
    private GameObject menu;

    private void Start()
    {
        view = GetComponentInChildren<Camera>();
        mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", mouseSensitivity);
        fieldOfView = PlayerPrefs.GetFloat("FieldOfView", fieldOfView);
        view.fieldOfView = fieldOfView;
        BuildMenu();
        SetOpen(false);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            var inventory = GetComponent<PlayerInventory>();
            if (inventory != null && inventory.IsOpen) inventory.SetOpen(false);
            else SetOpen(!IsOpen);
        }
        else if (!DebugView.MouseMode && !IsOpen && !(TryGetComponent(out PlayerInventory bag) && bag.IsOpen) && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            SetOpen(false);
    }

    private void SetOpen(bool open)
    {
        menu.SetActive(open);
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
        if (!open) PlayerPrefs.Save();
    }

    private void BuildMenu()
    {
        if (EventSystem.current == null)
            new GameObject("EventSystem", typeof(EventSystem))
                .AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

        var canvas = new GameObject("SettingsMenu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        menu = canvas;

        var panel = new GameObject("Panel", typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        panel.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
        ((RectTransform)panel.transform).sizeDelta = new Vector2(600, 420);

        Label(panel.transform, "Settings", 160);
        AddSlider(panel.transform, "Mouse Sensitivity", "MouseSensitivity", 0.01f, 1f, mouseSensitivity, "0.00", 90,
            v => mouseSensitivity = v);
        AddSlider(panel.transform, "Field of View", "FieldOfView", 40f, 110f, fieldOfView, "0", -30,
            v => view.fieldOfView = fieldOfView = v);

        var button = new GameObject("ResumeButton", typeof(Image), typeof(Button));
        button.transform.SetParent(panel.transform, false);
        var rect = (RectTransform)button.transform;
        rect.sizeDelta = new Vector2(220, 60);
        rect.anchoredPosition = new Vector2(0, -150);
        button.GetComponent<Image>().color = new Color(0.25f, 0.45f, 0.8f);
        button.GetComponent<Button>().onClick.AddListener(() => SetOpen(false));
        Label(button.transform, "Resume", 0);
    }

    private static void AddSlider(Transform parent, string title, string key, float min, float max, float value,
        string format, float y, System.Action<float> apply)
    {
        var label = Label(parent, title + ": " + value.ToString(format), y);

        var slider = DefaultControls.CreateSlider(new DefaultControls.Resources()).GetComponent<Slider>();
        slider.transform.SetParent(parent, false);
        var rect = (RectTransform)slider.transform;
        rect.sizeDelta = new Vector2(440, 30);
        rect.anchoredPosition = new Vector2(0, y - 50);

        slider.transform.Find("Background").GetComponent<Image>().color = new Color(0.35f, 0.35f, 0.35f);
        slider.fillRect.GetComponent<Image>().color = new Color(0.25f, 0.45f, 0.8f);
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(v =>
        {
            apply(v);
            label.text = title + ": " + v.ToString(format);
            PlayerPrefs.SetFloat(key, v);
        });
    }

    private static Text Label(Transform parent, string content, float y)
    {
        var text = new GameObject("Label", typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 32;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.text = content;
        text.rectTransform.sizeDelta = new Vector2(500, 50);
        text.rectTransform.anchoredPosition = new Vector2(0, y);
        return text;
    }
}
