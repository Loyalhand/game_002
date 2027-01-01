using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

// Developer overlay. F3 show/hide, F4 use the mouse, F5 inspect what you're looking at.
public class DebugView : MonoBehaviour
{
    public static bool MouseMode { get; private set; }

    public static bool IsActive { get; private set; }

    private bool visible;
    private GameObject target;
    private PlayerClass playerClass;
    private const int ClassSection = 1, SpawnSection = 2, FindSection = 4, InspectorSection = 8;
    private int openSections, toggled;
    private string spawnSearch = "";
    private GameObject[] catalog;
    private readonly List<GameObject> spawnMatches = new List<GameObject>();
    private string search = "";
    private float nextRefresh, fps;
    private Vector2 scroll;
    private readonly List<string> lines = new List<string>();
    private readonly List<GameObject> matches = new List<GameObject>();

    private Material lineMaterial;
    private string zoneLabel = "";

    private readonly Dictionary<Collider, LineRenderer> outlines = new Dictionary<Collider, LineRenderer>();
    private LineRenderer attackLine;
    private PlayerAttack attack;
    private Enemy[] enemies = new Enemy[0];
    private readonly List<Vector3> path = new List<Vector3>();

    // Outlines zones and everything you can attack or pick up, and removes outlines of destroyed objects.
    private void RefreshOutlines()
    {
        foreach (var zone in FindObjectsByType<SafeZone>()) AddOutline(zone.GetComponent<Collider>(), "ZoneOutline", Color.green, 0.04f);
        foreach (var zone in FindObjectsByType<DamageZone>()) AddOutline(zone.GetComponent<Collider>(), "ZoneOutline", Color.red, 0.04f);
        enemies = FindObjectsByType<Enemy>();
        foreach (var enemy in enemies) AddHitboxes(enemy, "EnemyHitbox", Color.cyan);
        foreach (var item in FindObjectsByType<Item>()) AddHitboxes(item, "ItemHitbox", Color.white);

        var gone = new List<Collider>();
        foreach (var pair in outlines)
            if (pair.Key == null) gone.Add(pair.Key);
        foreach (var shape in gone)
        {
            if (outlines[shape] != null) Destroy(outlines[shape].gameObject);
            outlines.Remove(shape);
        }
    }

    private void AddHitboxes(Component owner, string lineName, Color color)
    {
        foreach (var shape in owner.GetComponentsInChildren<Collider>())
        {
            bool hittable = !shape.isTrigger && (Physics.DefaultRaycastLayers & (1 << shape.gameObject.layer)) != 0;
            if (hittable) AddOutline(shape, lineName, color, 0.02f);
        }
    }

    private void AddOutline(Collider shape, string lineName, Color color, float width)
    {
        if (shape != null && !outlines.ContainsKey(shape)) outlines[shape] = NewLine(lineName, color, width);
    }

    // Where a swing would land: yellow when ready, grey while cooling down.
    // For a moment after a swing it stays where you swung: red for a hit, orange for a miss.
    private void DrawAttackBox()
    {
        if (attack == null) attack = FindAnyObjectByType<PlayerAttack>();
        if (attackLine == null) attackLine = NewLine("AttackBox", Color.yellow, 0.01f);
        attackLine.enabled = visible && attack != null && attack.isActiveAndEnabled;
        if (!attackLine.enabled) return;

        bool swung = Time.time < attack.LastSwingTime + 0.3f;
        PlayerAttack.Box box = swung ? attack.LastSwing : attack.CurrentBox();
        attackLine.startColor = attackLine.endColor = swung
            ? attack.LastSwingHit ? Color.red : new Color(1f, 0.5f, 0f)
            : attack.Ready ? Color.yellow : Color.grey;
        path.Clear();
        foreach (int c in BoxPath) path.Add(box.Eye.MultiplyPoint3x4(box.Center + Vector3.Scale(box.Half, Corner(c))));
        ApplyPath(attackLine);
    }

    private void ApplyPath(LineRenderer line)
    {
        line.positionCount = path.Count;
        for (int i = 0; i < path.Count; i++) line.SetPosition(i, path[i]);
    }

    // Every frame, so the outlines stay on moving objects.
    private void LateUpdate()
    {
        DrawAttackBox();
        foreach (var pair in outlines)
        {
            Collider shape = pair.Key;
            LineRenderer line = pair.Value;
            if (line == null) continue;
            line.enabled = visible && shape != null && shape.enabled && shape.gameObject.activeInHierarchy;
            if (!line.enabled) continue;
            TraceShape(shape);
            ApplyPath(line);
        }
    }

    // Fills the path with the collider's real shape. Shapes other than capsules, spheres and boxes get a plain box.
    private void TraceShape(Collider shape)
    {
        path.Clear();
        Transform t = shape.transform;
        Vector3 scale = t.lossyScale;
        scale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        if (shape is CapsuleCollider capsule)
        {
            int up = capsule.direction, side = (up + 1) % 3, front = (up + 2) % 3;
            float radius = capsule.radius * Mathf.Max(scale[side], scale[front]);
            float straight = Mathf.Max(0f, capsule.height * scale[up] / 2f - radius);
            TraceCapsule(t.TransformPoint(capsule.center), t.rotation * Axis(up), t.rotation * Axis(side), t.rotation * Axis(front), radius, straight);
        }
        else if (shape is CharacterController)
        {
            // Always upright, whatever the object's rotation.
            Bounds b = shape.bounds;
            TraceCapsule(b.center, Vector3.up, Vector3.right, Vector3.forward, b.extents.x, Mathf.Max(0f, b.extents.y - b.extents.x));
        }
        else if (shape is SphereCollider sphere)
            TraceCapsule(t.TransformPoint(sphere.center), t.up, t.right, t.forward, sphere.radius * Mathf.Max(scale.x, scale.y, scale.z), 0f);
        else
        {
            var box = shape as BoxCollider;
            Vector3 center = box != null ? box.center : shape.bounds.center;
            Vector3 half = box != null ? box.size / 2f : shape.bounds.extents;
            foreach (int c in BoxPath)
            {
                Vector3 corner = center + Vector3.Scale(half, Corner(c));
                path.Add(box != null ? t.TransformPoint(corner) : corner);
            }
        }
    }

    private static Vector3 Corner(int c) => new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1);

    private static Vector3 Axis(int index) => index == 0 ? Vector3.right : index == 1 ? Vector3.up : Vector3.forward;

    // One path: a ring at each end of the straight part, and two outlines over the top and bottom.
    private void TraceCapsule(Vector3 center, Vector3 up, Vector3 side, Vector3 front, float radius, float straight)
    {
        radius += 0.01f; // Just outside the model, so the lines aren't buried in it.
        Vector3 top = center + up * straight, bottom = center - up * straight;
        Arc(top, side, front, radius, 0f, 360f);
        Arc(top, side, up, radius, 0f, 180f);
        Arc(bottom, side, up, radius, 180f, 360f);
        Arc(bottom, side, front, radius, 0f, 360f);
        Arc(top, side, up, radius, 0f, 90f);
        Arc(top, front, up, radius, 90f, 180f);
        Arc(bottom, front, up, radius, 180f, 360f);
        Arc(top, front, up, radius, 0f, 90f);
    }

    private void Arc(Vector3 center, Vector3 x, Vector3 y, float radius, float start, float end)
    {
        int steps = Mathf.CeilToInt((end - start) / 15f);
        for (int i = 0; i <= steps; i++)
        {
            float angle = Mathf.Lerp(start, end, (float)i / steps) * Mathf.Deg2Rad;
            path.Add(center + (x * Mathf.Cos(angle) + y * Mathf.Sin(angle)) * radius);
        }
    }

    private LineRenderer NewLine(string lineName, Color color, float width)
    {
        if (lineMaterial == null) lineMaterial = new Material(Shader.Find("Sprites/Default"));
        var line = new GameObject(lineName).AddComponent<LineRenderer>();
        line.transform.SetParent(transform);
        line.sharedMaterial = lineMaterial;
        line.widthMultiplier = width;
        line.startColor = line.endColor = color;
        return line;
    }

    // One path that covers all twelve edges of a box.
    private static readonly int[] BoxPath = { 0, 1, 3, 2, 0, 4, 5, 1, 5, 7, 3, 7, 6, 2, 6, 4 };

    // Names the nearest zone under the crosshair, including one you are standing in.
    private void UpdateZoneLabel()
    {
        zoneLabel = "";
        Camera view = Camera.main;
        var player = PlayerHealth.Current;
        if (player != null) view = player.GetComponentInChildren<Camera>();
        if (view == null) return;
        var ray = new Ray(view.transform.position, view.transform.forward);
        float best = float.MaxValue;
        foreach (var pair in outlines)
        {
            if (pair.Key == null || pair.Value == null || !pair.Value.enabled) continue;
            pair.Key.TryGetComponent(out SafeZone safe);
            pair.Key.TryGetComponent(out DamageZone damage);
            if (safe == null && damage == null) continue;
            Bounds b = pair.Key.bounds;
            float distance = 0f;
            bool inside = b.Contains(ray.origin);
            if (!inside && !b.IntersectRay(ray, out distance)) continue;
            if (distance >= best) continue;
            best = distance;
            string info = safe != null ? safe.DebugInfo : damage.DebugInfo;
            zoneLabel = pair.Key.name + "\n" + info + (inside ? "\n(you are inside)" : "\n" + distance.ToString("0.0") + " m away");
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        MouseMode = IsActive = false;
        if (Debug.isDebugBuild) DontDestroyOnLoad(new GameObject("DebugView", typeof(DebugView)));
    }

    // Hidden, it needs no layout step.
    private void Awake() => useGUILayout = false;

    private void Update()
    {
        Keyboard keys = Keyboard.current;
        if (keys == null) return;
        if (keys.f3Key.wasPressedThisFrame)
        {
            visible = IsActive = useGUILayout = !visible;
            openSections = toggled = 0; // Every section starts closed.
            if (!visible && MouseMode) SetMouse(false);
            nextRefresh = 0f;
        }
        if (!visible) return;
        openSections ^= toggled;
        toggled = 0;
        UpdateZoneLabel();
        if (keys.f4Key.wasPressedThisFrame) SetMouse(!MouseMode);
        if (keys.f5Key.wasPressedThisFrame) PickLookedAt();

        fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.1f);
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.2f;
        RefreshOutlines();
        Refresh();
    }

    private void SetMouse(bool on)
    {
        MouseMode = on;
        Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = on;
    }

    private void PickLookedAt()
    {
        Collider aimed = Scan.Aimed(100f, ~0);
        if (aimed != null) target = aimed.gameObject;
        nextRefresh = 0f;
    }

    private static string Kind(GameObject prefab) =>
        prefab.GetComponent<Enemy>() != null ? "Enemy" : prefab.TryGetComponent(out Equipment piece) ? piece.Type.ToString() : "Item";

    private void Spawn(GameObject prefab)
    {
        GameObject spawned = Instantiate(prefab);
        spawned.name = prefab.name;
        Place(spawned);
    }

    // Everything spawnable lives in Assets/Resources/Spawnables. Typing narrows the list.
    private void FindSpawnables()
    {
        if (catalog == null) catalog = Resources.LoadAll<GameObject>("Spawnables");
        spawnMatches.Clear();
        foreach (var prefab in catalog)
        {
            if (prefab.GetComponent<Item>() == null && prefab.GetComponent<Enemy>() == null) continue;
            string text = prefab.name + " " + Kind(prefab);
            if (spawnMatches.Count < 8 && text.IndexOf(spawnSearch, StringComparison.OrdinalIgnoreCase) >= 0)
                spawnMatches.Add(prefab);
        }
    }

    private void SpawnCopy()
    {
        // The player can't be copied.
        if (target == null || target.GetComponentInParent<PlayerMovement>() != null || target.GetComponentInChildren<PlayerMovement>() != null) return;
        GameObject copy = Instantiate(target);
        copy.name = target.name;
        copy.SetActive(true);
        Place(copy);
    }

    // Sets the object on the ground a few units in front of the player.
    private void Place(GameObject spawned)
    {
        var player = PlayerHealth.Current;
        if (player == null) return;
        Vector3 spot = player.transform.position + player.transform.forward * 3f;
        spawned.SetActive(false);
        float ground = player.transform.position.y - 0.85f;
        if (Physics.Raycast(spot + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 50f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            ground = hit.point.y;
        spawned.SetActive(true);
        spawned.transform.position = spot;
        Physics.SyncTransforms();
        float lift = 0f;
        if (spawned.TryGetComponent(out Collider shape)) lift = spot.y - shape.bounds.min.y;
        spawned.transform.position = new Vector3(spot.x, ground + lift, spot.z);
        Physics.SyncTransforms(); // Or a CharacterController would move it back.
        nextRefresh = 0f;
    }

    private void Refresh()
    {
        FindSpawnables();
        if (playerClass == null) playerClass = FindAnyObjectByType<PlayerClass>();
        if (target == null)
        {
            var player = PlayerHealth.Current;
            if (player != null) target = player.gameObject;
        }

        matches.Clear();
        if (search.Length > 0)
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                if (matches.Count < 10 && t.gameObject.scene.IsValid() && t.name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                    matches.Add(t.gameObject);

        lines.Clear();
        if (target == null) return;
        lines.Add("<b>" + target.name + "</b>  active: " + target.activeInHierarchy + "  layer: " + LayerMask.LayerToName(target.layer));
        foreach (var component in target.GetComponents<Component>())
        {
            if (component == null) continue;
            Type type = component.GetType();
            lines.Add("\n<b>[" + type.Name + "]</b>");
            if (component is MonoBehaviour && type.Assembly == typeof(DebugView).Assembly) AddFields(component, type);
            else AddProperties(component, type);
        }
    }

    // Your scripts: every field, including private and static ones, plus their properties.
    private void AddFields(object owner, Type type)
    {
        const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        for (; type != null && type != typeof(MonoBehaviour); type = type.BaseType)
        {
            foreach (var field in type.GetFields(all))
                if (!field.Name.StartsWith("<")) Add(field.Name, () => field.GetValue(owner));
            foreach (var property in type.GetProperties(all))
                if (property.CanRead && property.GetIndexParameters().Length == 0) Add(property.Name, () => property.GetValue(owner));
        }
    }

    // Built-in components: public properties, skipping ones that create copies when read.
    private void AddProperties(object owner, Type type)
    {
        foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            string name = property.Name;
            if (!property.CanRead || property.GetIndexParameters().Length > 0 || property.IsDefined(typeof(ObsoleteAttribute), true)) continue;
            if (name == "material" || name == "materials" || name == "mesh") continue;
            Add(name, () => property.GetValue(owner));
        }
    }

    private void Add(string name, Func<object> read)
    {
        try { lines.Add(name + ": " + Format(read())); }
        catch { lines.Add(name + ": (unavailable)"); }
    }

    private static string Format(object value)
    {
        if (value == null) return "null";
        if (value is UnityEngine.Object unityObject) return unityObject ? unityObject.name : "null";
        if (value is string text) return text;
        if (value is IEnumerable list)
        {
            var parts = new List<string>();
            int count = 0;
            foreach (var item in list)
                if (count++ < 5) parts.Add(item is IEnumerable && !(item is UnityEngine.Object) ? "[...]" : Format(item));
            return "(" + count + ") " + string.Join(", ", parts);
        }
        return value.ToString();
    }

    // A dropdown title. Clicks take effect next frame so the layout stays consistent.
    private bool Header(int section, string title)
    {
        bool open = (openSections & section) != 0;
        if (GUILayout.Button((open ? "▼ " : "► ") + title) && MouseMode) toggled ^= section;
        return open;
    }

    // Name, tier and health above each nearby enemy.
    private void DrawEnemyLabels()
    {
        Camera view = Camera.main;
        if (view == null || Event.current.type != EventType.Repaint) return;
        var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter };
        foreach (var enemy in enemies)
        {
            if (enemy == null) continue;
            Vector3 screen = view.WorldToScreenPoint(enemy.Top);
            if (screen.z <= 0f || screen.z > 15f) continue;
            GUI.Box(new Rect(screen.x - 110, Screen.height - screen.y - 12, 220, 24), enemy.Name + " [" + enemy.Tier + "]  " + Mathf.CeilToInt(enemy.Health) + " / " + Mathf.CeilToInt(enemy.MaxHealth), style);
        }
    }

    private void OnGUI()
    {
        if (!visible) return;
        DrawEnemyLabels();
        GUI.skin.label.richText = true;
        if (zoneLabel.Length > 0)
        {
            var style = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(Screen.width / 2f - 170, Screen.height / 2f + 60, 340, 105), zoneLabel, style);
        }
        GUILayout.BeginArea(new Rect(10, 10, 440, Screen.height - 20));
        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label("FPS " + fps.ToString("0") + "   F3 hide | F4 mouse " + (MouseMode ? "on" : "off") + " | F5 inspect aim | F6 fly");

        if (Header(ClassSection, "Class" + (playerClass != null ? ": " + playerClass.Type : "")) && playerClass != null)
        {
            GUILayout.BeginHorizontal();
            foreach (ClassType option in Enum.GetValues(typeof(ClassType)))
                if (GUILayout.Button(option.ToString()) && MouseMode) { playerClass.Change(option); nextRefresh = 0f; }
            GUILayout.EndHorizontal();
        }

        if (Header(SpawnSection, "Spawn"))
        {
            string wanted = GUILayout.TextField(spawnSearch);
            if (wanted != spawnSearch) { spawnSearch = wanted; nextRefresh = 0f; }
            foreach (var prefab in spawnMatches)
                if (GUILayout.Button(prefab.name + "  (" + Kind(prefab) + ")") && MouseMode) Spawn(prefab);
            if (GUILayout.Button("Copy selected") && MouseMode) SpawnCopy();
        }

        if (Header(FindSection, "Find object"))
        {
            string typed = GUILayout.TextField(search);
            if (typed != search) { search = typed; nextRefresh = 0f; }
            foreach (var match in matches)
                if (match != null && GUILayout.Button(match.name)) { target = match; search = ""; nextRefresh = 0f; }
        }

        if (Header(InspectorSection, "Inspector" + (target != null ? ": " + target.name : "")))
        {
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (var line in lines) GUILayout.Label(line);
            GUILayout.EndScrollView();
        }
        GUILayout.EndVertical();
        GUILayout.EndArea();
    }
}
