using UnityEngine;

// Physics checks shared by the player, enemies and dev tools. They reuse the same arrays, so checking every frame creates no garbage.
// Each call overwrites the results of the last one of its kind, so use them straight away.
public static class Scan
{
    public static RaycastHit[] Hits = new RaycastHit[32];
    public static Collider[] Touching = new Collider[32];

    public static int Ray(Vector3 from, Vector3 direction, float distance, int layers = Physics.DefaultRaycastLayers)
    {
        int count;
        while ((count = Physics.RaycastNonAlloc(from, direction, Hits, distance, layers, QueryTriggerInteraction.Ignore)) == Hits.Length) Grow();
        return count;
    }

    public static int Capsule(Vector3 top, Vector3 bottom, float radius, Vector3 direction, float distance)
    {
        int count;
        while ((count = Physics.CapsuleCastNonAlloc(top, bottom, radius, direction, Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) == Hits.Length) Grow();
        return count;
    }

    public static int Box(Vector3 center, Vector3 half, Vector3 direction, Quaternion rotation, float distance)
    {
        int count;
        while ((count = Physics.BoxCastNonAlloc(center, half, direction, Hits, rotation, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) == Hits.Length) Grow();
        return count;
    }

    public static int Sphere(Vector3 center, float radius)
    {
        int count;
        while ((count = Physics.OverlapSphereNonAlloc(center, radius, Touching, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) == Touching.Length)
            Touching = new Collider[Touching.Length * 2];
        return count;
    }

    // Anything solid except the player, enemies and items.
    public static bool IsScenery(Collider other) => other.GetComponentInParent<Damageable>() == null && other.GetComponentInParent<Item>() == null;

    // The closest thing in front of the player's camera, or null.
    public static Collider Aimed(float distance, int layers = Physics.DefaultRaycastLayers)
    {
        PlayerHealth player = PlayerHealth.Current;
        if (player == null) return null;
        Transform eye = player.GetComponentInChildren<Camera>().transform;
        Collider aimed = null;
        float best = float.MaxValue;
        int count = Ray(eye.position, eye.forward, distance, layers);
        for (int i = 0; i < count; i++)
        {
            if (Hits[i].distance >= best || Hits[i].transform.IsChildOf(player.transform)) continue;
            best = Hits[i].distance;
            aimed = Hits[i].collider;
        }
        return aimed;
    }

    private static void Grow() => Hits = new RaycastHit[Hits.Length * 2];
}
