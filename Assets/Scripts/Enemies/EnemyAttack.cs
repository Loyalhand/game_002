using UnityEngine;

// Hits the player while they are close enough and not behind a wall. If they are in a safe zone, it hits the zone instead.
// Leave it off enemies that shouldn't fight.
[RequireComponent(typeof(Enemy), typeof(EnemyStats))]
public class EnemyAttack : MonoBehaviour
{
    private Enemy enemy;
    private EnemyStats stats;
    private float readyAt;

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        stats = GetComponent<EnemyStats>();
    }

    private void Update()
    {
        PlayerHealth player = PlayerHealth.Current;
        // Out of reach keeps pushing the next hit back, so walking up to an enemy never hurts instantly.
        if (player == null || player.IsPaused || enemy.TargetDistance > stats.attackReach)
        {
            readyAt = Mathf.Max(readyAt, Time.time + stats.attackWindup);
            return;
        }

        // While cooling down for longer than a wind-up, a wall couldn't delay the next hit, so there is no need to look for one.
        if (readyAt > Time.time + stats.attackWindup) return;
        SafeZone zone = player.Zone;
        if (IsBlocked(player, zone)) readyAt = Mathf.Max(readyAt, Time.time + stats.attackWindup);
        else if (Time.time >= readyAt && (zone != null ? zone : (Damageable)player).TakeDamage(stats.AttackDamage)) readyAt = Time.time + stats.attackCooldown;
    }

    // Only scenery blocks. Items and other enemies don't.
    private bool IsBlocked(PlayerHealth player, SafeZone zone)
    {
        Vector3 start = enemy.Body.bounds.center;
        Vector3 line = (zone != null ? zone.ClosestPoint(start) : player.Body.bounds.center) - start;
        int count = Scan.Ray(start, line.normalized, line.magnitude);
        for (int i = 0; i < count; i++)
            if (Scan.IsScenery(Scan.Hits[i].collider)) return true;
        return false;
    }
}
