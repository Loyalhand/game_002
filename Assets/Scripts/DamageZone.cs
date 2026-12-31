using UnityEngine;

// Put this on an object whose collider has Is Trigger ticked. Standing inside it hurts.
public class DamageZone : MonoBehaviour
{
    [SerializeField] private float damagePerSecond = 20f;

    public string DebugInfo => "Damage zone: " + damagePerSecond.ToString("0") + " per second";

    private void OnTriggerStay(Collider other)
    {
        if (other.TryGetComponent(out PlayerHealth health))
            health.TakeDamage(damagePerSecond * Time.deltaTime);
    }
}
