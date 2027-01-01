using UnityEngine;
using UnityEngine.UI;

// Stamina used by sprinting, with a bar at the bottom of the screen.
[RequireComponent(typeof(PlayerStats))]
public class PlayerStamina : MonoBehaviour
{
    private PlayerStats stats;
    private float stamina;
    private float lastUseTime = float.NegativeInfinity;
    private bool exhausted;
    private Image fill;

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        stamina = stats.MaxStamina;
        fill = Ui.MakeBar(Ui.MakeCanvas("StaminaHud", -1), Color.white, 40f, 18f);
    }

    // True from running out until stamina reaches the recovery threshold.
    public bool IsExhausted => exhausted && !DebugView.IsActive;

    // Call once per frame while trying to sprint. Returns false if there isn't any stamina to use.
    public bool TryUse()
    {
        if (DebugView.IsActive) return true;
        if (exhausted) return false;

        stamina = Mathf.Max(0f, stamina - stats.drainPerSecond * Time.deltaTime);
        lastUseTime = Time.time;
        if (stamina <= 0f) exhausted = true;
        return true;
    }

    private void LateUpdate()
    {
        if (!DebugView.IsActive && Time.time - lastUseTime >= stats.regenDelay)
            stamina = Mathf.Min(stats.MaxStamina, stamina + stats.regenPerSecond * Time.deltaTime);
        // Changing to a class with less stamina lowers the maximum.
        stamina = Mathf.Min(stamina, stats.MaxStamina);
        if (stamina >= stats.MaxStamina * stats.recoveryThreshold) exhausted = false;

        Ui.Fill(fill, stamina / stats.MaxStamina);
        fill.color = exhausted ? new Color(0.85f, 0.25f, 0.2f) : new Color(0.95f, 0.75f, 0.2f);
    }
}
