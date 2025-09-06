using UnityEngine;
using Casms.ConsensusBasedNetworking;

/// <summary>
/// Distance-based authority adapter (no proto change):
/// - Each frame computes an Influence in [minInfluence,1] by distance to authoritySource.
/// - Writes it into ConsensusBasedConstraintsHandler.remoteInfluence (via reflection),
///   so the outgoing UpdateEntity.KineState.Influence carries "distance privilege".
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ConsensusBasedConstraintsHandler))]
public class DistanceWeightedInfluence : MonoBehaviour
{
    [Header("Authority Source")]
    [Tooltip("Authority center (controller/hand) used to compute distance privilege.")]
    public Transform authoritySource;

    [Header("Distance → Influence")]
    public float hardRadius = 0.12f;   // d <= hardRadius => influence=1
    public float softRadius = 0.45f;   // fade from hardRadius..softRadius to minInfluence
    [Range(0f,1f)] public float minInfluence = 0.05f;
    public float influenceExp = 2f;
    public float ownerStickMs = 150f;
    public float baseInfluence = 1.0f; // multiplied in (keep 1 if not needed)

    [Header("Debug")]
    public bool alsoSetFalloffToSoftRadius = true;

    double hardUntil;

    ConsensusBasedConstraintsHandler handler;
    Rigidbody rb;

    void Awake()
    {
        handler = GetComponent<ConsensusBasedConstraintsHandler>();
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        float w = ComputeInfluence();
        // write handler.remoteInfluence & falloff via reflection to avoid changing its code
        var f = handler.GetType().GetField("remoteInfluence");
        if (f != null) f.SetValue(handler, w * baseInfluence);

        if (alsoSetFalloffToSoftRadius)
        {
            var fall = handler.GetType().GetField("falloff");
            if (fall != null) fall.SetValue(handler, softRadius);
        }
    }

    float ComputeInfluence()
    {
        if (!authoritySource) return baseInfluence;

        float d = Vector3.Distance(transform.position, authoritySource.position);
        double now = Time.realtimeSinceStartupAsDouble;
        if (d <= hardRadius) { hardUntil = now + ownerStickMs / 1000.0; return 1f; }
        if (now < hardUntil) return 1f;
        if (d >= softRadius) return minInfluence;

        float t = Mathf.Clamp01((d - hardRadius) / Mathf.Max(1e-4f, softRadius - hardRadius));
        float w = Mathf.Pow(1f - t, influenceExp);
        return Mathf.Lerp(minInfluence, 1f, w);
    }
}