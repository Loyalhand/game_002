using UnityEngine;

// Base class for anything with health. All damage in the game goes through TakeDamage here.
public abstract class Damageable : MonoBehaviour
{
    public float Health { get; protected set; }
    public abstract float MaxHealth { get; }

    // Return false to ignore damage right now.
    protected virtual bool CanTakeDamage => true;

    // Returns false if the damage was ignored.
    public bool TakeDamage(float amount)
    {
        if (amount <= 0f || Health <= 0f || !CanTakeDamage) return false;
        Health = Mathf.Max(0f, Health - amount);
        OnDamaged();
        if (Health <= 0f) Die();
        return true;
    }

    // Feedback such as a flash or a health bar.
    protected virtual void OnDamaged() { }

    protected abstract void Die();
}
