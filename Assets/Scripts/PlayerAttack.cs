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
            // Walls between you and the enemy block the hit.
            if (Physics.Linecast(eye.position, other.bounds.center, out RaycastHit block, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && block.collider.GetComponentInParent<Enemy>() == null) continue;
            struck.Add(enemy);
            enemy.TakeDamage(Equipped != null ? Equipped.Damage : FistDamage);
        }

        if (DebugView.IsActive) Show(center, half, struck.Count > 0);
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
