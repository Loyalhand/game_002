using UnityEngine;

public enum EnemyTier { Low, Medium, High, Boss }

// Base class for enemies. EnemyStats holds the numbers.
[RequireComponent(typeof(EnemyStats))]
public class Enemy : Damageable
{
    [SerializeField] private string enemyName = "Dummy";
    [SerializeField] private EnemyTier tier = EnemyTier.Low;

    private EnemyStats stats;
    private Renderer body;
    private Color baseColor;
    private float flashUntil;
    private bool flashing;
    private int measuredFrame = -1;
    private float playerDistance, targetDistance;

    public string Name => enemyName;
    public EnemyTier Tier => tier;
    public override float MaxHealth => stats.MaxHealth;
    public Collider Body { get; private set; }

    // Where dev view puts the enemy's label.
    public Vector3 Top => body != null ? new Vector3(body.bounds.center.x, body.bounds.max.y + 0.3f, body.bounds.center.z) : transform.position;

    // From the enemy's surface to the player's. Check that there is a player before using these.
    public float PlayerDistance { get { Measure(); return playerDistance; } }

    // The same, but to the edge of the safe zone if the player is in one. The zone has to be destroyed first.
    public float TargetDistance { get { Measure(); return targetDistance; } }

    protected virtual void Awake()
    {
        stats = GetComponent<EnemyStats>();
        Health = MaxHealth;
        Body = GetComponentInChildren<Collider>();
        body = GetComponentInChildren<Renderer>();
        if (body != null) baseColor = body.material.color;
    }

    // Measured once per frame, however many scripts ask.
    private void Measure()
    {
        if (measuredFrame == Time.frameCount) return;
        measuredFrame = Time.frameCount;
        playerDistance = targetDistance = float.PositiveInfinity;
        if (Body == null) return;
        PlayerHealth player = PlayerHealth.Current;
        Vector3 from = Body.ClosestPoint(player.Body.bounds.center);
        playerDistance = targetDistance = Vector3.Distance(from, player.Body.ClosestPoint(from));
        SafeZone zone = player.Zone;
        if (zone == null) return;
        from = Body.ClosestPoint(zone.ClosestPoint(Body.bounds.center));
        targetDistance = Vector3.Distance(from, zone.ClosestPoint(from));
    }

    protected override void OnDamaged()
    {
        flashUntil = Time.time + 0.1f;
        SetFlash(true);
    }

    protected override void Die()
    {
        PlayerHealth player = PlayerHealth.Current;
        if (player != null && player.TryGetComponent(out PlayerLevel level)) level.GainExperience(stats.Experience);
        Destroy(gameObject);
    }

    private void Update()
    {
        if (flashing && Time.time >= flashUntil) SetFlash(false);
    }

    private void SetFlash(bool on)
    {
        flashing = on;
        if (body != null) body.material.color = on ? Color.white : baseColor;
    }
}
