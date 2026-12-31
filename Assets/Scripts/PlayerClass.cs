using UnityEngine;

public enum ClassType { Warrior, Tank, Rogue, Mage }

// The player's class sets their starting health and strength.
public class PlayerClass : MonoBehaviour
{
    [SerializeField] private ClassType type = ClassType.Warrior;

    public ClassType Type => type;

    // Applies the new class straight away, with full health.
    public void Change(ClassType newType)
    {
        type = newType;
        if (TryGetComponent(out PlayerHealth health)) health.SetMaxHealth(StartingHealth);
    }

    public float StartingHealth => type == ClassType.Mage ? 60f : type == ClassType.Tank ? 150f : type == ClassType.Rogue ? 75f : 100f;
    // Multiplies fist damage.
    public float StrengthMultiplier => type == ClassType.Tank ? 3f : type == ClassType.Warrior ? 2f : type == ClassType.Rogue ? 1.5f : 1f;
}
