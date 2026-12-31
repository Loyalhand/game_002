using System.Collections.Generic;
using UnityEngine;

// No damage inside this box. Set Heal Amount above 0 to make it a healing zone.
[RequireComponent(typeof(BoxCollider))]
public class SafeZone : MonoBehaviour
{
    [Tooltip("Total health this zone can give. 0 = safe only.")]
    [SerializeField, Min(0f)] private float healAmount = 0f;
    [SerializeField, Min(0f)] private float healPerSecond = 20f;

    private static readonly List<SafeZone> zones = new List<SafeZone>();
    private BoxCollider area;
    private Renderer marker;
    private float remaining;

    public string DebugInfo => healAmount > 0f
        ? "Healing zone: " + remaining.ToString("0") + " / " + healAmount.ToString("0") + " health left"
        : "Safe zone: no damage";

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
        BuildMarker();
    }

    private void OnEnable() => zones.Add(this);
    private void OnDisable() => zones.Remove(this);

    private bool Contains(Vector3 point) => (area.ClosestPoint(point) - point).sqrMagnitude < 0.0001f;

    public static bool IsSafe(Vector3 point)
    {
        foreach (var zone in zones)
            if (zone.Contains(point)) return true;
        return false;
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
            if (zone.remaining <= 0f) zone.marker.material.color = Color.green;
            return;
        }
    }

    // A thin coloured floor: green is safe, blue still has healing.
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
        marker.material.color = healAmount > 0f ? Color.blue : Color.green;
    }
}
