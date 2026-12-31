using UnityEngine;
using UnityEngine.UI;

// Health with a bar above the stamina bar. At zero the player respawns where they started.
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    [Tooltip("Falling below this height kills the player.")]
    [SerializeField] private float killHeight = -20f;

    [Tooltip("Damage per second anywhere outside a safe zone.")]
    [SerializeField] private float worldDamagePerSecond = 5f;

    private float health;
    private Vector3 spawnPoint;
    private Image fill;

    private void Awake()
    {
        if (TryGetComponent(out PlayerClass chosen)) maxHealth = chosen.StartingHealth;
        health = maxHealth;
        spawnPoint = transform.position;
        BuildBar();
    }

    public void SetMaxHealth(float amount)
    {
        maxHealth = health = amount;
        UpdateBar();
    }

    public float Missing => maxHealth - health;

    public void TakeDamage(float amount)
    {
        if (DebugView.IsActive || amount <= 0f || SafeZone.IsSafe(transform.position)) return;
        health -= amount;
        if (health <= 0f) Respawn();
        else UpdateBar();
    }

    public void Heal(float amount)
    {
        if (DebugView.IsActive || amount <= 0f) return;
        health = Mathf.Min(maxHealth, health + amount);
        UpdateBar();
    }

    private void Update()
    {
        if (transform.position.y < killHeight) Respawn();

        if (DebugView.IsActive) return;
        if (SafeZone.IsSafe(transform.position)) SafeZone.HealAt(transform.position, this);
        else if (!(TryGetComponent(out LookSettings menu) && menu.IsOpen))
            TakeDamage(worldDamagePerSecond * Time.deltaTime);
    }

    private void Respawn()
    {
        // A CharacterController overrides teleports unless it is off.
        var controller = GetComponent<CharacterController>();
        controller.enabled = false;
        transform.position = spawnPoint;
        controller.enabled = true;
        if (TryGetComponent(out PlayerMovement movement)) movement.StopFalling();
        if (!DebugView.IsActive) health = maxHealth;
        UpdateBar();
    }

    private void UpdateBar()
    {
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(health / maxHealth), 1f);
    }

    private void BuildBar()
    {
        var canvas = new GameObject("HealthHud", typeof(Canvas), typeof(CanvasScaler));
        var component = canvas.GetComponent<Canvas>();
        component.renderMode = RenderMode.ScreenSpaceOverlay;
        component.sortingOrder = -1;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var back = new GameObject("Background", typeof(Image)).GetComponent<Image>();
        back.transform.SetParent(canvas.transform, false);
        back.color = new Color(0f, 0f, 0f, 0.6f);
        var rect = back.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 66f);
        rect.sizeDelta = new Vector2(400f, 18f);

        fill = new GameObject("Fill", typeof(Image)).GetComponent<Image>();
        fill.transform.SetParent(back.transform, false);
        fill.color = new Color(0.8f, 0.15f, 0.15f);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
    }
}
