using UnityEngine;

public enum ClassType { Warrior, Tank, Rogue, Mage }

// Which class the player is. PlayerStats holds the base stats and each class's multipliers.
[RequireComponent(typeof(PlayerStats))]
public class PlayerClass : MonoBehaviour
{
    [SerializeField] private ClassType type = ClassType.Warrior;

    public ClassType Type => type;

    // Applies the new class straight away, with full health.
    public void Change(ClassType newType)
    {
        type = newType;
        if (TryGetComponent(out PlayerHealth health)) health.Refill();
    }
}
