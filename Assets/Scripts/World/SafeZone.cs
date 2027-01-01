using System.Collections.Generic;
using UnityEngine;

// The player takes no damage inside this box and enemies can't enter it, but they can destroy it to get to the player.
// Set Heal Amount above 0 to make it a healing zone.
[RequireComponent(typeof(BoxCollider))]
public class SafeZone : Damageable
{
    [Tooltip("How much damage enemies must do to destroy it.")]
    [SerializeField, Min(1f)] private float maxHealth = 300f;
    [Tooltip("Total health this zone can give. 0 = safe only.")]
    [SerializeField, Min(0f)] private float healAmount = 0f;
    [SerializeField, Min(0f)] private float healPerSecond = 20f;

    private static readonly List<SafeZone> zones = new List<SafeZone>();
    private BoxCollider area;
    private Renderer marker;
    private float remaining;

    public override float MaxHealth => maxHealth;

    public string DebugInfo => (healAmount > 0f
        ? "Healing zone: " + remaining.ToString("0") + " / " + healAmount.ToString("0") + " health left"
        : "Safe zone: no damage") + "\nDestroyed in " + Mathf.CeilToInt(Health) + " / " + Mathf.CeilToInt(MaxHealth) + " damage";

    private void Reset()
    {
        var box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(6f, 4f, 6f);
        gameObject.layer = 2; // Ignore Raycast, so items inside can still be picked up.
    }

    private void Awake()
    {
        area = GetComponent<BoxCollider>();
        area.isTrigger = true;
        gameObject.layer = 2;
        remaining = healAmount;
        Health = maxHealth;
        BuildMarker();
    }

    private void OnEnable() => zones.Add(this);
    private void OnDisable() => zones.Remove(this);

    protected override void OnDamaged() => Paint();

    protected override void Die() => Destroy(gameObject);

    private bool Contains(Vector3 point) => (area.ClosestPoint(point) - point).sqrMagnitude < 0.0001f;

    public static bool IsSafe(Vector3 point) => At(point) != null;

    // The zone at this point, or null.
    public static SafeZone At(Vector3 point)
    {
        foreach (var zone in zones)
            if (zone.Contains(point)) return zone;
        return null;
    }

    public Vector3 ClosestPoint(Vector3 point) => area.ClosestPoint(point);

    // The sideways move that gets an upright body out of every zone, or zero if it isn't in one. One zone can be left out.
    public static Vector3 PushOut(Vector3 center, float radius, float halfHeight, SafeZone except = null)
    {
        Vector3 push = Vector3.zero;
        foreach (var zone in zones)
            if (zone != except) push += zone.PushOutOne(center + push, radius, halfHeight);
        return push;
    }

    // Whether an upright body moving that way would run into a zone. One zone can be left out.
    public static bool Blocks(Vector3 center, float radius, float halfHeight, Vector3 direction, float distance, SafeZone except)
    {
        const float Step = 0.25f;
        foreach (var zone in zones)
        {
            // Most zones are nowhere near, so rule those out first.
            if (zone == except || zone.area.bounds.SqrDistance(center) > (distance + radius) * (distance + radius)) continue;
            for (float ahead = Mathf.Min(Step, distance); ; ahead = Mathf.Min(ahead + Step, distance))
            {
                if (zone.PushOutOne(center + direction * ahead, radius, halfHeight) != Vector3.zero) return true;
                if (ahead >= distance) break;
            }
        }
        return false;
    }

    private Vector3 PushOutOne(Vector3 center, float radius, float halfHeight)
    {
        Bounds bounds = area.bounds;
        if (center.y - halfHeight >= bounds.max.y || center.y + halfHeight <= bounds.min.y) return Vector3.zero;

        // Measured along the box's own sides, in world units.
        Vector3 scale = transform.lossyScale;
        Vector3 half = Vector3.Scale(area.size, scale) / 2f;
        Vector3 spot = Quaternion.Inverse(transform.rotation) * (center - transform.TransformPoint(area.center));
        var offset = new Vector2(spot.x, spot.z);
        var size = new Vector2(Mathf.Abs(half.x), Mathf.Abs(half.z));
        Vector2 outside = offset - new Vector2(Mathf.Clamp(offset.x, -size.x, size.x), Mathf.Clamp(offset.y, -size.y, size.y));

        Vector2 push = Vector2.zero;
        if (outside != Vector2.zero)
        {
            if (outside.magnitude < radius) push = outside.normalized * (radius - outside.magnitude);
        }
        // Its centre is inside, so leave by the nearest side.
        else if (size.x - Mathf.Abs(offset.x) < size.y - Mathf.Abs(offset.y)) push.x = Mathf.Sign(offset.x) * (size.x - Mathf.Abs(offset.x) + radius);
        else push.y = Mathf.Sign(offset.y) * (size.y - Mathf.Abs(offset.y) + radius);
        return transform.rotation * new Vector3(push.x, 0f, push.y);
    }

    // Heals from the first zone at this point that still has health left to give.
    public static void HealAt(Vector3 point, PlayerHealth health)
    {
        foreach (var zone in zones)
        {
            if (zone.remaining <= 0f || !zone.Contains(point)) continue;
            float amount = Mathf.Min(zone.remaining, zone.healPerSecond * Time.deltaTime, health.Missing);
            zone.remaining -= amount;
            health.Heal(amount);
            if (zone.remaining <= 0f) zone.Paint();
            return;
        }
    }

    // Green is safe, blue still has healing. Turns red as it gets closer to being destroyed.
    private void Paint() => marker.material.color = Color.Lerp(Color.red, remaining > 0f ? Color.blue : Color.green, Health / maxHealth);

    // A thin coloured floor.
    private void BuildMarker()
    {
        // A copied zone brings the original's floor with it.
        Transform old = transform.Find("ZoneMarker");
        if (old != null) Destroy(old.gameObject);

        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var solid = floor.GetComponent<Collider>();
        solid.enabled = false;
        Destroy(solid);
        floor.name = "ZoneMarker";
        floor.layer = 2;
        Bounds bounds = area.bounds;
        floor.transform.position = new Vector3(bounds.center.x, bounds.min.y + 0.02f, bounds.center.z);
        floor.transform.localScale = new Vector3(bounds.size.x, 0.02f, bounds.size.z);
        floor.transform.SetParent(transform, true);
        marker = floor.GetComponent<Renderer>();
        Paint();
    }
}
