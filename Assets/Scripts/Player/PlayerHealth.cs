using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Health with a bar above the stamina bar. At zero the run ends and the level starts over.
[RequireComponent(typeof(PlayerStats))]
public class PlayerHealth : Damageable
{
    // The player in the level, or null. Saves everything else from searching for it.
    public static PlayerHealth Current { get; private set; }

    public CharacterController Body { get; private set; }

    private PlayerStats stats;
    private LookSettings menu;
    private Vector3 spawnPoint;
    private Image fill;
    private SafeZone zone;
    private int zoneFrame = -1;

    public override float MaxHealth => stats.MaxHealth;

    // Enemies and world damage wait while the settings menu is open.
    public bool IsPaused => menu != null && menu.IsOpen;

    // The safe zone the player is in, or null. Looked up once per frame, however many enemies ask.
    public SafeZone Zone
    {
        get
        {
            if (zoneFrame == Time.frameCount) return zone;
            zoneFrame = Time.frameCount;
            return zone = SafeZone.At(transform.position);
        }
    }

    // Dev view and safe zones block all damage.
    protected override bool CanTakeDamage => !DebugView.IsActive && !SafeZone.IsSafe(transform.position);

    private void Awake()
    {
        Current = this;
        stats = GetComponent<PlayerStats>();
        Body = GetComponent<CharacterController>();
        menu = GetComponent<LookSettings>();
        Health = MaxHealth;
        spawnPoint = transform.position;
        fill = Ui.MakeBar(Ui.MakeCanvas("HealthHud", -1), new Color(0.8f, 0.15f, 0.15f), 66f, 18f);
    }

    private void OnDestroy()
    {
        if (ReferenceEquals(Current, this)) Current = null;
    }

    public void Refill()
    {
        Health = MaxHealth;
        UpdateBar();
    }

    public float Missing => Mathf.Max(0f, MaxHealth - Health);

    protected override void OnDamaged() => UpdateBar();

    // Reloading resets everything in the level: the player, their level, stats and items, and the enemies.
    protected override void Die() => SceneManager.LoadScene(SceneManager.GetActiveScene().path);

    public void Heal(float amount)
    {
        if (DebugView.IsActive || amount <= 0f) return;
        Health = Mathf.Min(MaxHealth, Health + amount);
        UpdateBar();
    }

    // For when max health goes up: the extra comes filled in.
    public void Grow(float amount)
    {
        Health = Mathf.Clamp(Health + amount, 0f, MaxHealth);
        UpdateBar();
    }

    private void Update()
    {
        if (transform.position.y < stats.killHeight)
        {
            // Dev view can't die, so it only goes back to the start.
            if (DebugView.IsActive) Respawn();
            else Die();
            return;
        }

        if (DebugView.IsActive) return;
        if (Zone != null) SafeZone.HealAt(transform.position, this);
        else if (!IsPaused) TakeDamage(stats.worldDamagePerSecond * Time.deltaTime);
    }

    private void Respawn()
    {
        // A CharacterController overrides teleports unless it is off.
        Body.enabled = false;
        transform.position = spawnPoint;
        Body.enabled = true;
        if (TryGetComponent(out PlayerMovement movement)) movement.StopFalling();
    }

    private void UpdateBar() => Ui.Fill(fill, Health / MaxHealth);
}
