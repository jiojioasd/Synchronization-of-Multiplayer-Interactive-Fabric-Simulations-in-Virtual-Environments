using System.Linq;
using UnityEngine;
using Casms.Scenegraphbus;
using Casms.ConsensusBasedNetworking;

/// <summary>
/// Bootstraps a CBN-based multi-user synchronization for a cloth ("fabrics") object.
/// Anchors are the only networked DOFs; cloth sim runs locally and is driven by anchors.
/// Supports "hard when grabbed, soft otherwise" without changing proto.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(fabricsPBD))]
public class ClothCBNSync : MonoBehaviour
{
    [Header("Anchors")]
    [Tooltip("If true, will create a 3x3 grid of child anchor transforms if none are assigned on fabrics.")]
    public bool autoCreateAnchors = true;

    [Tooltip("Optional prefab used for anchors (should contain a Rigidbody). If null, a simple sphere will be created.")]
    public GameObject anchorPrefab;

    [Tooltip("Scale of auto-created anchor visual.")]
    public float anchorVisualScale = 0.05f;

    [Header("CBN Settings")]
    [Tooltip("Initial remote influence weight for the CBN constraint handler (will be overridden by DistanceWeightedInfluence if present).")]
    public float baseRemoteInfluence = 1.0f;

    [Tooltip("If true, anchors' rigidbodies are non-kinematic in SOFT mode so cloth can push back.")]
    public bool twoWayInSoft = true;

    private fabricsPBD cloth;

    void Awake()
    {
        cloth = GetComponent<fabricsPBD>();
        if (!cloth)
        {
            Debug.LogError("[ClothCBNSync] Missing fabrics component.");
            enabled = false;
            return;
        }
    }

    void Start()
    {
        EnsureAnchors();
        WireCBN();
        ConfigureCloth();
        Debug.Log("[ClothCBNSync] CBN cloth sync (hard-on-grab) initialized.");
    }

    void EnsureAnchors()
    {
        var clothType = cloth.GetType();
        var anchorField = clothType.GetField("anchorPoints"); // for backward compatibility; ignored if not found
        Transform[] anchors = anchorField != null ? (anchorField.GetValue(cloth) as Transform[]) : null;

        if (anchors == null || anchors.Length != 9 || anchors.Any(t => t == null))
        {
            if (!autoCreateAnchors)
            {
                Debug.LogWarning("[ClothCBNSync] fabrics.anchorPoints missing or invalid (expect 9).");
                return;
            }

            anchors = new Transform[9];

            var rend = GetComponentInChildren<Renderer>();
            var b = rend ? rend.bounds : new Bounds(transform.position, UnityEngine.Vector3.one * 0.5f);
            UnityEngine.Vector3 min = transform.InverseTransformPoint(new UnityEngine.Vector3(b.min.x, b.max.y, b.min.z));
            UnityEngine.Vector3 max = transform.InverseTransformPoint(new UnityEngine.Vector3(b.max.x, b.max.y, b.max.z));

            for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++)
            {
                int idx = r * 3 + c;
                string name = $"CBNAnchor_{r}_{c}";
                Transform t = transform.Find(name);
                if (!t)
                {
                    var go = CreateAnchorGO(name);
                    go.transform.parent = transform;
                    float u = c / 2f, v = r / 2f;
                    UnityEngine.Vector3 p = new UnityEngine.Vector3(Mathf.Lerp(min.x, max.x, u), max.y, Mathf.Lerp(min.z, max.z, v));
                    go.transform.localPosition = p;
                    t = go.transform;
                }
                anchors[idx] = t;
            }

            if (anchorField != null) anchorField.SetValue(cloth, anchors);
        }
    }

    GameObject CreateAnchorGO(string name)
    {
        GameObject go;
        if (anchorPrefab)
        {
            go = Instantiate(anchorPrefab);
            go.name = name;
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.localScale = UnityEngine.Vector3.one * anchorVisualScale;
            var col = go.GetComponent<Collider>();
            if (col) col.isTrigger = false;
        }
        if (!go.TryGetComponent<Rigidbody>(out var rb)) rb = go.AddComponent<Rigidbody>();
        rb.useGravity = false;
        return go;
    }

    void WireCBN()
    {
        var clothType = cloth.GetType();
        var anchorField = clothType.GetField("anchorPoints");
        Transform[] anchors = anchorField != null ? (anchorField.GetValue(cloth) as Transform[]) : null;
        if (anchors == null || anchors.Length != 9) return;

        foreach (var t in anchors)
        {
            if (!t) continue;

            // SharedObject (ID-based SGB entity)
            var so = t.GetComponent<SharedObject>() ?? t.gameObject.AddComponent<SharedObject>();

            // Solver & Handler
            var solver = t.GetComponent<ConsensusBasedSolver>() ?? t.gameObject.AddComponent<ConsensusBasedSolver>();
            var handler = t.GetComponent<ConsensusBasedConstraintsHandler>() ?? t.gameObject.AddComponent<ConsensusBasedConstraintsHandler>();

            // Dynamic distance-weighted Influence publisher
            var dist = t.GetComponent<DistanceWeightedInfluence>() ?? t.gameObject.AddComponent<DistanceWeightedInfluence>();
            dist.baseInfluence = baseRemoteInfluence;

            // Hard/soft controller
            var ctrl = t.GetComponent<AnchorSyncController>() ?? t.gameObject.AddComponent<AnchorSyncController>();
            ctrl.SetTwoWayWhenSoft(twoWayInSoft);
        }
    }

    void ConfigureCloth()
    {

        var clothType = cloth.GetType();
        var useChildAnchorsField = clothType.GetField("useChildAnchors");
        if (useChildAnchorsField != null) useChildAnchorsField.SetValue(cloth, true);

        // 默认 TwoWay（更真实）；抓取时由 AnchorSyncController 把被抓锚点切 kinematic
        var anchorModeField = clothType.GetField("anchorMode");
        if (anchorModeField != null)
        {
            var enumType = anchorModeField.FieldType;
            foreach (var val in System.Enum.GetValues(enumType))
                if (val.ToString() == "TwoWaySoft") { anchorModeField.SetValue(cloth, val); break; }
        }
    }

    // XR/交互回调
    public void OnAnchorGrabbed(Transform anchor) => anchor?.GetComponent<AnchorSyncController>()?.SetHardLocal(true);
    public void OnAnchorReleased(Transform anchor) => anchor?.GetComponent<AnchorSyncController>()?.SetHardLocal(false);
}