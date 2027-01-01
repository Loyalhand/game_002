using UnityEngine;

public enum EnemyTier { Low, Medium, High, Boss }

// Base class for enemies.
public class Enemy : Damageable
{
    [SerializeField] private string enemyName = "Dummy";
    [SerializeField] private EnemyTier tier = EnemyTier.Low;
    [SerializeField, Min(1f)] private float maxHealth = 100f;

    private float flashUntil;
    private Renderer body;
    private Color baseColor;

    public string Name => enemyName;
    public EnemyTier Tier => tier;
    public override float MaxHealth => maxHealth;

    protected virtual void Awake()
    {
        Health = maxHealth;
        body = GetComponentInChildren<Renderer>();
        if (body != null) baseColor = body.material.color;
    }

    protected override void OnDamaged() => flashUntil = Time.time + 0.1f;

    protected override void Die() => Destroy(gameObject);

    private void Update()
    {
        if (body != null) body.material.color = Time.time < flashUntil ? Color.white : baseColor;
    }

    // Name, tier and health above the enemy, in dev view only.
    private void OnGUI()
    {
        if (!DebugView.IsActive) return;
        Camera view = Camera.main;
        if (view == null) return;
        Vector3 top = body != null ? new Vector3(body.bounds.center.x, body.bounds.max.y + 0.3f, body.bounds.center.z) : transform.position;
        Vector3 screen = view.WorldToScreenPoint(top);
        if (screen.z <= 0f || screen.z > 15f) return;
        var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter };
        GUI.Box(new Rect(screen.x - 110, Screen.height - screen.y - 12, 220, 24), enemyName + " [" + tier + "]" + "  " + Mathf.CeilToInt(Health) + " / " + maxHealth, style);
    }
}
