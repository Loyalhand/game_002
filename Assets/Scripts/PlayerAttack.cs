using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Left click hits every enemy inside a box in front of the camera.
public class PlayerAttack : MonoBehaviour
{
    [Tooltip("Multiplied by the class's strength when no weapon is equipped.")]
    [SerializeField] private float fistDamage = 5f;
    [SerializeField] private float range = 2.5f;
    [SerializeField] private float width = 0.6f;
    [SerializeField] private float height = 0.6f;
    [SerializeField] private float cooldown = 0.5f;

    private const float Near = 0.5f;
    private Camera view;
    private LineRenderer outline;
    private float nextAttack, hideAt;

    // The weapon stays in the inventory while equipped.
    public Weapon Equipped { get; private set; }

    // Equipping the same weapon again puts it away.
    public void Equip(Weapon weapon) => Equipped = Equipped == weapon ? null : weapon;

    public float FistDamage => fistDamage * (TryGetComponent(out PlayerClass chosen) ? chosen.StrengthMultiplier : 1f);

    private void Start()
    {
        view = GetComponentInChildren<Camera>();
        outline = new GameObject("AttackBox").AddComponent<LineRenderer>();
        outline.transform.SetParent(view.transform, false);
        outline.useWorldSpace = false;
        outline.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        outline.widthMultiplier = 0.01f;
        outline.enabled = false;
    }

    private void Update()
    {
        if (!DebugView.IsActive || Time.time >= hideAt) outline.enabled = false;

        // A dropped weapon becomes active again, so it is no longer equipped.
        if (Equipped != null && Equipped.gameObject.activeSelf) Equipped = null;

        Mouse mouse = Mouse.current;
        // The cursor is only locked when no menu is using the mouse.
        if (mouse == null || Cursor.lockState != CursorLockMode.Locked) return;
        if (!mouse.leftButton.wasPressedThisFrame || Time.time < nextAttack) return;
        nextAttack = Time.time + (Equipped != null ? Equipped.Cooldown : cooldown);
        float reach = Equipped != null ? Equipped.Range : range;

        Transform eye = view.transform;
        var half = new Vector3(width, height, reach - Near) / 2f;
        var center = new Vector3(0f, 0f, Near + half.z);
        var struck = new HashSet<Enemy>();
        foreach (var other in Physics.OverlapBox(eye.TransformPoint(center), half, eye.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Enemy enemy = other.GetComponentInParent<Enemy>();
            if (enemy == null || struck.Contains(enemy)) continue;
            if (!CanReach(eye, other, center, half)) continue;
            struck.Add(enemy);
            enemy.TakeDamage(Equipped != null ? Equipped.Damage : FistDamage);
        }

        if (DebugView.IsActive) Show(center, half, struck.Count > 0);
    }

    // True if any part of the enemy inside the attack box is in the open: head, legs or one side.
    private static bool CanReach(Transform eye, Collider target, Vector3 center, Vector3 half)
    {
        if (IsClear(eye.position, target.bounds.center, target)) return true;

        // The part of the attack box the enemy fills, as seen from the camera.
        Bounds bounds = target.bounds;
        Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
            Vector3 local = eye.InverseTransformPoint(bounds.center + Vector3.Scale(bounds.extents, corner));
            min = Vector3.Min(min, local);
            max = Vector3.Max(max, local);
        }
        min = Vector3.Max(min, center - half);
        max = Vector3.Min(max, center + half);

        // Look at a grid of spots across that area.
        const int Spots = 9;
        float depth = (min.z + max.z) / 2f;
        var box = new Bounds(center, half * 2f + Vector3.one * 0.01f);
        for (int x = 0; x < Spots; x++)
            for (int y = 0; y < Spots; y++)
            {
                var spot = new Vector3(Mathf.Lerp(min.x, max.x, (x + 0.5f) / Spots), Mathf.Lerp(min.y, max.y, (y + 0.5f) / Spots), depth);
                Vector3 end = eye.TransformPoint(spot * ((center.z + half.z) / depth));
                if (IsClear(eye.position, end, target, out Vector3 touched) && box.Contains(eye.InverseTransformPoint(touched))) return true;
            }
        return false;
    }

    // True if nothing solid is between the camera and the target's centre.
    private static bool IsClear(Vector3 from, Vector3 to, Collider target)
    {
        Trace(from, to, target, out float targetDistance, out float blockDistance);
        // The line never touches the target when the camera is inside it.
        return Mathf.Min(targetDistance, Vector3.Distance(from, to)) <= blockDistance;
    }

    // True if the line touches the target before anything solid.
    private static bool IsClear(Vector3 from, Vector3 to, Collider target, out Vector3 touched)
    {
        Trace(from, to, target, out float targetDistance, out float blockDistance);
        bool clear = !float.IsInfinity(targetDistance) && targetDistance <= blockDistance;
        touched = clear ? from + (to - from).normalized * targetDistance : from;
        return clear;
    }

    // Distances to the target and to the nearest solid thing. Enemies and items never block.
    private static void Trace(Vector3 from, Vector3 to, Collider target, out float targetDistance, out float blockDistance)
    {
        targetDistance = blockDistance = float.PositiveInfinity;
        Vector3 line = to - from;
        foreach (var hit in Physics.RaycastAll(from, line.normalized, line.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider == target) targetDistance = hit.distance;
            else if (hit.collider.GetComponentInParent<Enemy>() == null && hit.collider.GetComponentInParent<Item>() == null)
                blockDistance = Mathf.Min(blockDistance, hit.distance);
        }
    }

    // Draws the box for a moment: red if it hit something, yellow if not.
    private void Show(Vector3 c, Vector3 h, bool hit)
    {
        int[] path = { 0, 1, 3, 2, 0, 4, 5, 1, 5, 7, 3, 7, 6, 2, 6, 4 };
        outline.positionCount = path.Length;
        for (int i = 0; i < path.Length; i++)
        {
            int p = path[i];
            outline.SetPosition(i, c + Vector3.Scale(h, new Vector3((p & 1) == 0 ? -1 : 1, (p & 2) == 0 ? -1 : 1, (p & 4) == 0 ? -1 : 1)));
        }
        outline.startColor = outline.endColor = hit ? Color.red : Color.yellow;
        outline.enabled = true;
        hideAt = Time.time + 0.3f;
    }
}
