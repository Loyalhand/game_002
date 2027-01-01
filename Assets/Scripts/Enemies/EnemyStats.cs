using System;
using UnityEngine;

// Every number that describes an enemy lives here. The other enemy scripts read from it.
// Works like PlayerStats, with the enemy's tier multiplying the base stats instead of a class.
[DisallowMultipleComponent]
public class EnemyStats : MonoBehaviour
{
    [Serializable]
    public struct TierMultipliers
    {
        [Min(0f)] public float strengthMultiplier;
        [Min(0f)] public float dexterityMultiplier;
        [Min(0.01f)] public float vitalityMultiplier;
        [Tooltip("Multiplies the experience the player gets for defeating it.")]
        [Min(0f)] public float experienceMultiplier;
    }

    [Header("Tier multipliers (1 = same as base)")]
    public TierMultipliers low = new TierMultipliers { strengthMultiplier = 1f, dexterityMultiplier = 1f, vitalityMultiplier = 1f, experienceMultiplier = 1f };
    public TierMultipliers medium = new TierMultipliers { strengthMultiplier = 1.5f, dexterityMultiplier = 1.1f, vitalityMultiplier = 1.5f, experienceMultiplier = 2f };
    public TierMultipliers high = new TierMultipliers { strengthMultiplier = 2f, dexterityMultiplier = 1.2f, vitalityMultiplier = 2.5f, experienceMultiplier = 4f };
    public TierMultipliers boss = new TierMultipliers { strengthMultiplier = 3f, dexterityMultiplier = 0.9f, vitalityMultiplier = 5f, experienceMultiplier = 10f };

    [Header("Level")]
    [Tooltip("Raises strength and vitality, so damage and max health, and the experience it gives.")]
    [Min(1)] public int level = 1;
    [Tooltip("Extra strength for each level above 1, as a share of level 1 strength. 0.1 = 10%.")]
    [Min(0f)] public float strengthPerLevel = 0.1f;
    [Tooltip("Extra vitality for each level above 1, as a share of level 1 vitality. 0.1 = 10%.")]
    [Min(0f)] public float vitalityPerLevel = 0.1f;
    [Tooltip("Extra experience given for each level above 1. 0.1 = 10%.")]
    [Min(0f)] public float experiencePerLevel = 0.1f;

    [Header("Reward")]
    [Tooltip("Experience the player gets for defeating it.")]
    [Min(0f)] public float baseExperience = 25f;

    [Header("Attributes")]
    [Tooltip("Scales attack damage. 10 = base damage.")]
    [Min(0f)] public float baseStrength = 10f;
    [Tooltip("Scales movement speed. 10 = base speed.")]
    [Min(0f)] public float baseDexterity = 10f;
    [Tooltip("Scales max health. 10 = base health.")]
    [Min(0.1f)] public float baseVitality = 10f;

    [Header("Health")]
    [Min(1f)] public float baseHealth = 100f;
    [Tooltip("Falling below this height removes the enemy, without giving experience.")]
    public float killHeight = -20f;

    [Header("Movement")]
    [Min(0f)] public float baseSpeed = 3f;
    [Tooltip("Degrees per second.")]
    [Min(0f)] public float turnSpeed = 360f;
    [Min(0f)] public float gravity = 20f;
    [Tooltip("Chases the player when they are at least this close.")]
    [Min(0f)] public float chaseRange = 12f;
    [Tooltip("Stops this far from the player. Keep it below Attack Reach or it can't hit.")]
    [Min(0f)] public float stopDistance = 0.4f;

    [Header("Attacking")]
    [Min(0f)] public float baseAttackDamage = 10f;
    [Tooltip("How close the player must be, measured from the enemy's surface to the player's.")]
    [Min(0f)] public float attackReach = 1f;
    [Tooltip("Seconds between hits.")]
    [Min(0.05f)] public float attackCooldown = 1.5f;
    [Tooltip("Seconds the player must be in reach before the first hit.")]
    [Min(0f)] public float attackWindup = 0.5f;

    // Base stats multiplied by the enemy's tier, and by level for strength and vitality. Other scripts should use these.
    public float MaxHealth => baseHealth * Vitality / 10f;
    public float AttackDamage => baseAttackDamage * Strength / 10f;
    public float Speed => baseSpeed * Dexterity / 10f;
    public float Strength => baseStrength * Current.strengthMultiplier * (1f + strengthPerLevel * (level - 1));
    public float Experience => baseExperience * Current.experienceMultiplier * (1f + experiencePerLevel * (level - 1));
    public float Dexterity => baseDexterity * Current.dexterityMultiplier;
    public float Vitality => baseVitality * Current.vitalityMultiplier * (1f + vitalityPerLevel * (level - 1));

    private Enemy enemy;

    private TierMultipliers Current
    {
        get
        {
            if (enemy == null) TryGetComponent(out enemy);
            EnemyTier tier = enemy != null ? enemy.Tier : EnemyTier.Low;
            return tier == EnemyTier.Boss ? boss : tier == EnemyTier.High ? high : tier == EnemyTier.Medium ? medium : low;
        }
    }
}
