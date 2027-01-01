using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

// Developer console. "/" opens it, Enter runs the command, Esc closes it.
//   /damage 25           hurts whatever you're looking at
//   /damage player 25    hurts the player
//   /damage dummy 25     hurts the nearest enemy whose name contains "dummy"
public class GameConsole : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private const string FieldName = "ConsoleInput";
    private const string DamageUsage = "Usage: /damage [player | enemy name] <amount>";

    private string input = "", message = "";
    private float messageUntil;
    private bool releaseFocus;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        IsOpen = false;
        if (Debug.isDebugBuild) DontDestroyOnLoad(new GameObject("GameConsole", typeof(GameConsole)));
    }

    // Closed, it needs no layout step. Open, the step is what gets the text field ready for the very next key.
    private void Awake() => useGUILayout = false;

    // Closes after every Update has run, so the same Esc press doesn't also open the settings menu.
    private void LateUpdate()
    {
        if (IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    private void OnGUI()
    {
        // Keyboard focus can only be given up from inside OnGUI.
        if (releaseFocus) { GUIUtility.keyboardControl = 0; releaseFocus = false; }

        Event e = Event.current;
        if (!IsOpen)
        {
            // Ignored while another text field has the keyboard.
            if (e.type == EventType.KeyDown && e.character == '/' && GUIUtility.keyboardControl == 0 && CanOpen())
            {
                IsOpen = useGUILayout = true;
                input = message = "";
                e.Use();
            }
        }
        else if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
        {
            e.Use();
            // Mistakes stay on screen so they can be corrected.
            if (Run(input, out message)) Close();
            messageUntil = Time.unscaledTime + 4f;
        }

        var row = new Rect(Screen.width / 2f - 300f, Screen.height - 170f, 600f, 30f);
        if (message.Length > 0 && Time.unscaledTime < messageUntil)
            GUI.Box(new Rect(row.x, row.y - 34f, row.width, row.height), message);
        if (!IsOpen) return;
        GUI.SetNextControlName(FieldName);
        input = GUI.TextField(row, input);
        if (GUI.GetNameOfFocusedControl() != FieldName) GUI.FocusControl(FieldName);
    }

    private bool CanOpen()
    {
        PlayerHealth player = PlayerHealth.Current;
        return player != null && !player.IsPaused && !player.GetComponent<PlayerInventory>().IsOpen;
    }

    private void Close()
    {
        IsOpen = useGUILayout = false;
        releaseFocus = true;
    }

    // Returns false if the command couldn't be carried out. The leading slash is optional.
    private bool Run(string line, out string result)
    {
        string[] words = line.Trim().TrimStart('/').Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) { result = ""; return true; }
        switch (words[0].ToLowerInvariant())
        {
            case "damage": return Damage(words, out result);
            default: result = "Unknown command: " + words[0]; return false;
        }
    }

    private bool Damage(string[] words, out string result)
    {
        // The amount is last, so names may contain spaces.
        if (words.Length < 2 || !float.TryParse(words[^1], NumberStyles.Float, CultureInfo.InvariantCulture, out float amount) || !(amount > 0f))
        {
            result = DamageUsage;
            return false;
        }

        string wanted = string.Join(" ", words, 1, words.Length - 2);
        Damageable target = wanted.Length == 0 ? FindAimed()
            : wanted.Equals("player", StringComparison.OrdinalIgnoreCase) ? PlayerHealth.Current
            : FindEnemy(wanted);
        if (target == null)
        {
            result = wanted.Length == 0 ? "You aren't looking at anything with health" : "No enemy matches \"" + wanted + "\"";
            return false;
        }

        string label = target is Enemy enemy ? enemy.Name : target.name;
        float before = target.Health;
        if (!target.TakeDamage(amount))
        {
            result = label + " can't take damage right now" + (target is PlayerHealth ? " (dev view or safe zone)" : "");
            return false;
        }
        result = amount >= before ? label + " died"
            : label + " took " + amount.ToString("0.##") + " damage: " + target.Health.ToString("0.#") + " / " + target.MaxHealth.ToString("0.#");
        return true;
    }

    // Whatever is under the crosshair, if it has health. Walls block it.
    private static Damageable FindAimed()
    {
        Collider aimed = Scan.Aimed(100f);
        return aimed != null ? aimed.GetComponentInParent<Damageable>() : null;
    }

    private static Enemy FindEnemy(string wanted)
    {
        PlayerHealth player = PlayerHealth.Current;
        Enemy nearest = null;
        float best = float.MaxValue;
        foreach (var enemy in FindObjectsByType<Enemy>())
        {
            if (enemy.Name.IndexOf(wanted, StringComparison.OrdinalIgnoreCase) < 0 && enemy.name.IndexOf(wanted, StringComparison.OrdinalIgnoreCase) < 0) continue;
            float distance = player != null ? (enemy.transform.position - player.transform.position).sqrMagnitude : 0f;
            if (distance >= best) continue;
            best = distance;
            nearest = enemy;
        }
        return nearest;
    }
}
