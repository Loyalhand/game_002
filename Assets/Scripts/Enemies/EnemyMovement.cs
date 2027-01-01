using UnityEngine;

// Chases the player and walks around obstacles in the way. Leave it off enemies that should stand still.
// It can't enter safe zones. If the player is in one it walks up to the edge, where EnemyAttack can destroy it.
// The CharacterController is also the enemy's hitbox.
[RequireComponent(typeof(Enemy), typeof(EnemyStats), typeof(CharacterController))]
public class EnemyMovement : MonoBehaviour
{
    private const float LookAhead = 1.5f;
    private const float SteerInterval = 0.1f; // Seconds between checks for obstacles.

    private Enemy enemy;
    private EnemyStats stats;
    private CharacterController controller;
    private float verticalVelocity;
    private float nextSteer;
    private float turn;     // Degrees away from the straight line to the target. 0 means the way is clear.
    private bool stuck;     // Every way is blocked.

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        stats = GetComponent<EnemyStats>();
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        PlayerHealth player = PlayerHealth.Current;
        if (player != null && player.IsPaused) return;
        if (transform.position.y < stats.killHeight) { Destroy(gameObject); return; } // No experience for a fall.

        // A small downward speed on the ground keeps isGrounded reliable.
        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity -= stats.gravity * Time.deltaTime;

        Vector3 velocity = Chase(player) * stats.Speed;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        Bounds body = controller.bounds;
        Vector3 push = SafeZone.PushOut(body.center, body.extents.x, body.extents.y);
        if (push != Vector3.zero) controller.Move(push);
    }

    // Turns towards the player, or the edge of the safe zone they are in, and returns the direction to walk or zero to stay put.
    private Vector3 Chase(PlayerHealth player)
    {
        if (player == null || enemy.PlayerDistance > stats.chaseRange) return Vector3.zero;
        SafeZone zone = player.Zone;
        Vector3 line = (zone != null ? zone.ClosestPoint(transform.position) : player.transform.position) - transform.position;
        line.y = 0f;
        float distance = line.magnitude;
        if (distance < 0.1f) return Vector3.zero;

        Vector3 forward = line / distance;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(forward), stats.turnSpeed * Time.deltaTime);
        if (Time.time >= nextSteer)
        {
            // The random part spreads the checks of many enemies over different frames.
            nextSteer = Time.time + SteerInterval * Random.Range(0.8f, 1.2f);
            Steer(forward, distance, zone);
        }

        // Something solid between them means it isn't really there yet.
        if (stuck || (turn == 0f && enemy.TargetDistance <= stats.stopDistance)) return Vector3.zero;
        return turn == 0f ? forward : Quaternion.Euler(0f, turn, 0f) * forward;
    }

    // Goes straight if it can, or else takes the smallest turn that leads somewhere open.
    // Keeps to the side it started on, so it doesn't dither.
    private void Steer(Vector3 forward, float distance, SafeZone target)
    {
        float side = turn == 0f ? 0f : Mathf.Sign(turn);
        stuck = false;
        turn = 0f;
        if (IsClear(forward, Mathf.Min(LookAhead, distance), target)) return;

        for (int pass = side == 0f ? 1 : 0; pass < 2; pass++)
            for (int angle = 30; angle <= 150; angle += 30)
                for (int way = 1; way >= -1; way -= 2)
                {
                    // The first pass tries only the side it was already on, the second only what is left.
                    if (side != 0f && (way == side) != (pass == 0)) continue;
                    if (!IsClear(Quaternion.Euler(0f, angle * way, 0f) * forward, LookAhead, target)) continue;
                    turn = angle * way;
                    return;
                }
        stuck = true;
    }

    // Whether the enemy's body fits that way. Items, the player and anything low enough to step on don't count.
    // Safe zones do, except the one it is heading for.
    private bool IsClear(Vector3 direction, float distance, SafeZone target)
    {
        Bounds body = controller.bounds;
        float radius = body.extents.x * 0.95f;
        Vector3 top = body.center + Vector3.up * (body.extents.y - radius);
        Vector3 bottom = body.center - Vector3.up * Mathf.Max(0f, body.extents.y - radius - controller.stepOffset);
        Transform player = PlayerHealth.Current.transform;
        int count = Scan.Capsule(top, bottom, radius, direction, distance);
        for (int i = 0; i < count; i++)
        {
            Transform hit = Scan.Hits[i].transform;
            if (!hit.IsChildOf(transform) && !hit.IsChildOf(player) && hit.GetComponentInParent<Item>() == null) return false;
        }
        return !SafeZone.Blocks(body.center, radius, body.extents.y, direction, distance, target);
    }
}
