using System;
using UnityEngine;
using Casms.Scenegraphbus;

/// <summary>
/// Per-anchor hard/soft sync controller (no proto change).
/// - Local "hard" when grabbed: we are authoritative; keep RB kinematic and drive transform locally.
/// - Remote "hard follow": detect high-frequency UpdateEntity stream from a single sender and snap to it.
/// - Otherwise: do nothing; let existing CBN components (solver/handler) run as usual.
/// </summary>
[DisallowMultipleComponent]
public class AnchorSyncController : MonoBehaviour, IUpdateMessageHandler
{
    [Header("Hard/Soft State (runtime)")]
    [Tooltip("True if this client is locally grabbing this anchor and is authoritative.")]
    public bool localOwnerHard = false;

    [Tooltip("True if we are following a remote authoritative stream.")]
    public bool remoteHardFollow = false;

    [Header("Detection (no-proto)")]
    [Tooltip("Min consecutive packets within window to treat as hard stream.")]
    public int minConsecutiveFastPackets = 5;

    [Tooltip("Treat packets faster than this interval (seconds) as FAST.")]
    public float fastIntervalSeconds = 0.05f; // ~20 Hz+

    [Tooltip("Drop hard-follow if we haven't seen a remote packet in this time (seconds).")]
    public float hardTimeoutSeconds = 0.25f;

    [Header("Physics Linking")]
    [Tooltip("If true, anchors can be pushed by cloth (Rigidbody non-kinematic) in SOFT mode.")]
    public bool twoWayWhenSoft = true;

    // deps
    private Rigidbody rb;
    private SceneGraphBusNode sgbNode;

    // remote stream tracking
    private long lastRemoteFrom = 0;
    private double lastPacketTime = -1;
    private int consecutiveFast = 0;

    // cached authoritative pose (remote)
    private UnityEngine.Vector3 cachedLocalPos;
    private Quaternion cachedLocalRot;

    private Transform world; // the SceneGraphBus world transform (parent node)

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        sgbNode = GetComponentInParent<SceneGraphBusNode>();
        world = (sgbNode != null) ? sgbNode.transform : transform.parent;
    }

    void Start() => ApplySoftPhysicsState();

    public void SetTwoWayWhenSoft(bool twoWay)
    {
        twoWayWhenSoft = twoWay;
        if (!localOwnerHard && !remoteHardFollow) ApplySoftPhysicsState();
    }

    /// <summary>Call when local user starts/stops grabbing this anchor.</summary>
    public void SetHardLocal(bool on)
    {
        localOwnerHard = on;
        if (on)
        {
            remoteHardFollow = false; // local overrides any remote
            if (rb) rb.isKinematic = true;
        }
        else
        {
            if (!remoteHardFollow) ApplySoftPhysicsState();
        }
    }

    void ApplySoftPhysicsState()
    {
        if (rb) rb.isKinematic = !twoWayWhenSoft;
    }

    // IUpdateMessageHandler: receive UpdateEntity from SGB
    public void ProcessMessage(UpdateEntity msg, long from, long msg_id)
    {
        // If we are local owner (hard), ignore remote packets entirely.
        if (localOwnerHard) return;

        // Extract pose from message (assumed local to SGB node)
        if (!TryDecodeLocalPose(msg, out var localPos, out var localRot)) return;

        double now = Time.realtimeSinceStartupAsDouble;

        // Track high-frequency stream from a single remote sender
        if (from == lastRemoteFrom && lastPacketTime > 0 && (now - lastPacketTime) <= fastIntervalSeconds)
            consecutiveFast++;
        else
        {
            consecutiveFast = 1;
            lastRemoteFrom = from;
        }
        lastPacketTime = now;

        // Decide hard-follow on threshold
        if (!remoteHardFollow && consecutiveFast >= minConsecutiveFastPackets)
        {
            remoteHardFollow = true;
            if (rb) rb.isKinematic = true; // prevent cloth pushing back
        }

        // always cache latest authoritative pose
        cachedLocalPos = localPos;
        cachedLocalRot = localRot;
    }

    bool TryDecodeLocalPose(UpdateEntity msg, out UnityEngine.Vector3 localPos, out Quaternion localRot)
    {
        try
        {
            var p = msg.KineState.Position; // Casms.Scenegraphbus.Vector3
            var q = msg.KineState.Orientation; // Casms.Scenegraphbus.Vector4
            localPos = Conversions.SceneGraphBus2Unity(p);
            localRot = Conversions.SceneGraphBus2Unity(q);
            return true;
        }
        catch
        {
            localPos = default;
            localRot = default;
            return false;
        }
    }

    void LateUpdate()
    {
        // timeout remote hard-follow if stream stops
        if (remoteHardFollow && (Time.realtimeSinceStartupAsDouble - lastPacketTime) > hardTimeoutSeconds)
        {
            remoteHardFollow = false;
            if (!localOwnerHard) ApplySoftPhysicsState();
        }

        if (remoteHardFollow && !localOwnerHard)
        {
            // Apply cached local (SGB-space) pose to Unity world
            UnityEngine.Vector3 worldPos = cachedLocalPos;
            Quaternion worldRot = cachedLocalRot;

            if (world != null)
            {
                worldPos = world.TransformPoint(cachedLocalPos);
                worldRot = world.rotation * cachedLocalRot;
            }

            if (rb)
            {
                rb.position = worldPos;
                rb.rotation = worldRot;
                rb.linearVelocity = UnityEngine.Vector3.zero;
                rb.angularVelocity = UnityEngine.Vector3.zero;
            }
            else
            {
                transform.SetPositionAndRotation(worldPos, worldRot);
            }
        }
    }
}