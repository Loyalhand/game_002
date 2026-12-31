using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Left click hits every enemy touching the attack box in front of the camera. Walls block it.
[RequireComponent(typeof(PlayerStats))]
public class PlayerAttack : MonoBehaviour
{
    // Attack boxes start this far from the camera, or halfway along when the reach is short.
    private const float Near = 0.5f;
    private PlayerStats stats;
    private Camera view;
    private float nextAttack;

    // The attack box as dev view draws it. Walls shorten it.
    public struct Box
    {
        public Matrix4x4 Eye;
        public Vector3 Center, Half;
    }

    public bool Ready => Time.time >= nextAttack;
    public Box LastSwing { get; private set; }
    public bool LastSwingHit { get; private set; }
    public float LastSwingTime { get; private set; } = float.NegativeInfinity;

    // The weapon stays in the inventory while equipped.
    public Weapon Equipped { get; private set; }

    // Equipping the same weapon again puts it away.
    public void Equip(Weapon weapon) => Equipped = Equipped == weapon ? null : weapon;

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        view = GetComponentInChildren<Camera>();
    }

    private void Update()
    {
        // A dropped weapon becomes active again, so it is no longer equipped.
        if (Equipped != null && Equipped.gameObject.activeSelf) Equipped = null;

        Mouse mouse = Mouse.current;
        // The cursor is only locked when no menu is using the mouse.
        if (mouse == null || Cursor.lockState != CursorLockMode.Locked) return;
        if (!mouse.leftButton.wasPressedThisFrame || Time.time < nextAttack) return;
        nextAttack = Time.time + (Equipped != null ? Equipped.Cooldown : stats.fistCooldown);

        Box box = FullBox();
        var struck = FindTargets(box.Eye, box.Center, box.Half, out float depth);
        foreach (var enemy in struck) enemy.TakeDamage(Equipped != null ? Equipped.Damage : stats.PunchDamage);

        LastSwing = Shorten(box, depth);
        LastSwingHit = struck.Count > 0;
        LastSwingTime = Time.time;
    }

    // Where a swing would land right now.
    public Box CurrentBox()
    {
        Box box = FullBox();
        SweepToWalls(box.Eye, box.Center, box.Half, out float depth);
        return Shorten(box, depth);
    }

    private Box FullBox()
    {
        float reach = Equipped != null ? Equipped.Range : stats.fistReach;
        float start = Mathf.Min(Near, reach / 2f);
        var half = new Vector3(stats.attackWidth, stats.attackHeight, reach - start) / 2f;
        return new Box
        {
            // Position and rotation only: the player's stretched scale would push the box off target when looking up or down.
            Eye = Matrix4x4.TRS(view.transform.position, view.transform.rotation, Vector3.one),
            Center = new Vector3(0f, 0f, start + half.z),
            Half = half
        };
    }

    private static Box Shorten(Box box, float depth)
    {
        float start = box.Center.z - box.Half.z;
        box.Half.z = Mathf.Max(0f, depth - start) / 2f;
        box.Center.z = start + box.Half.z;
        return box;
    }

    // Every enemy touching the attack box that isn't fully behind a wall. Each is listed once.
    private HashSet<Enemy> FindTargets(Matrix4x4 eye, Vector3 center, Vector3 half, out float depth)
    {
        var found = new HashSet<Enemy>();
        HashSet<Collider> open = SweepToWalls(eye, center, half, out depth);
        foreach (var other in Physics.OverlapBox(eye.MultiplyPoint3x4(center), half, eye.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Enemy enemy = other.GetComponentInParent<Enemy>();
            if (enemy != null && open.Contains(other)) found.Add(enemy);
        }
        return found;
    }

    // Splits the attack box into a grid of small boxes and pushes each one forward from the camera until it meets a wall.
    // Returns the enemy colliders they touch on the way, and how far the furthest one got. Partial cover only stops the small boxes it covers.
    private HashSet<Collider> SweepToWalls(Matrix4x4 eye, Vector3 center, Vector3 half, out float depth)
    {
        const int Cells = 5;
        const float Thin = 0.01f;
        var touched = new HashSet<Collider>();
        var cell = new Vector3(half.x / Cells, half.y / Cells, Thin);
        Vector3 forward = eye.MultiplyVector(Vector3.forward);
        float length = center.z + half.z - Thin;
        depth = 0f;
        for (int x = 0; x < Cells; x++)
            for (int y = 0; y < Cells; y++)
            {
                var start = new Vector3(center.x - half.x + cell.x * (2 * x + 1), center.y - half.y + cell.y * (2 * y + 1), 0f);
                var hits = Physics.BoxCastAll(eye.MultiplyPoint3x4(start), cell, forward, eye.rotation, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float wall = float.PositiveInfinity;
                foreach (var hit in hits)
                    if (IsWall(hit.collider)) wall = Mathf.Min(wall, hit.distance);
                depth = Mathf.Max(depth, Mathf.Min(wall, length) + Thin);
                foreach (var hit in hits)
                    if (hit.distance <= wall && hit.collider.GetComponentInParent<Enemy>() != null) touched.Add(hit.collider);
            }
        return touched;
    }

    // Anything solid except enemies, items and the player.
    private bool IsWall(Collider other) =>
        !other.transform.IsChildOf(transform) && other.GetComponentInParent<Enemy>() == null && other.GetComponentInParent<Item>() == null;
}
