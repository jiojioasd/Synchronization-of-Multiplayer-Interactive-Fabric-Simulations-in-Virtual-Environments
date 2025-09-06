using UnityEngine;
using Casms.ConsensusBasedNetworking;   // CBN 组件

/// <summary>
/// 随机位移 + 受力运动（世界坐标约束）；可临时覆盖 CBN 影响力。
/// </summary>
public class localCBN : MonoBehaviour
{
    // ───── 世界坐标边界 ──────────────────────
    [Header("World-Space Bounds")]
    [SerializeField] private float minX = -1f, maxX = 1f;
    [SerializeField] private float minY = -1f, maxY = 1f;
    [SerializeField] private float minZ = -1f, maxZ = 1f;

    // ───── 受力参数 ──────────────────────────
    [Header("Random Force")]
    [SerializeField] private float minForceX = -2f, maxForceX = 2f;
    [SerializeField] private float minForceY = -2f, maxForceY = 2f;
    [SerializeField] private float minForceZ = -2f, maxForceZ = 2f;
    [SerializeField] private float forceSpeed = 1f;

    // ───── Influence 覆盖 ───────────────────
    [Header("Influence Override (CBN)")]
    public bool  overrideInfluence = false;
    [DrawIf("overrideInfluence", true, ShowType.DontDraw)]
    public float remoteInfluence  = 1f;
    [DrawIf("overrideInfluence", true, ShowType.DontDraw)]
    public float localInfluence   = 1f;
    // ────────────────────────────────────────

    private Vector3 currentForce;
    private bool    isMoving;

    // 缓存组件
    private ConsensusBasedConstraintsHandler constraintsHandler;
    private ConsensusBasedSolver            solver;

    private void Awake()
    {
        constraintsHandler = GetComponent<ConsensusBasedConstraintsHandler>();
        solver             = GetComponent<ConsensusBasedSolver>();
    }

    private void Update()
    {
        // 鼠标左键触发一次随机位移 + 随机力
        if (Input.GetMouseButtonDown(0))
        {
            RandomizeWorldPosition();
            GenerateRandomForce();
            ApplyInfluenceOverride();
            isMoving = true;
        }

        if (isMoving)
        {
            ApplyForceMovement();
        }
    }

    // ——————————————————— 位移 / 受力逻辑 ———————————————————
    private void RandomizeWorldPosition()
    {
        Vector3 cur = transform.position;      // 世界坐标
        float x = Mathf.Clamp(cur.x + Random.Range(minX, maxX), minX, maxX);
        float y = Mathf.Clamp(cur.y + Random.Range(minY, maxY), minY, maxY);
        float z = Mathf.Clamp(cur.z + Random.Range(minZ, maxZ), minZ, maxZ);
        transform.position = new Vector3(x, y, z);
    }

    private void GenerateRandomForce()
    {
        currentForce = new Vector3(
            Random.Range(minForceX, maxForceX),
            Random.Range(minForceY, maxForceY),
            Random.Range(minForceZ, maxForceZ)
        );
    }

    private void ApplyForceMovement()
    {
        Vector3 movement = currentForce * forceSpeed * Time.deltaTime;
        Vector3 nextPos  = transform.position + movement;   // 世界坐标推进

        // 世界边界限制
        nextPos.x = Mathf.Clamp(nextPos.x, minX, maxX);
        nextPos.y = Mathf.Clamp(nextPos.y, minY, maxY);
        nextPos.z = Mathf.Clamp(nextPos.z, minZ, maxZ);

        // 碰边就消减该方向力
        if (Mathf.Approximately(nextPos.x, minX) || Mathf.Approximately(nextPos.x, maxX)) currentForce.x = 0;
        if (Mathf.Approximately(nextPos.y, minY) || Mathf.Approximately(nextPos.y, maxY)) currentForce.y = 0;
        if (Mathf.Approximately(nextPos.z, minZ) || Mathf.Approximately(nextPos.z, maxZ)) currentForce.z = 0;

        transform.position = nextPos;

        // 力耗尽 → 复位 influence
        if (currentForce.sqrMagnitude < 1e-4f)
        {
            ResetInfluenceOverride();
            isMoving = false;
        }
    }
    // ————————————————————————————————————————————————

    // ————————— Influence 覆盖 / 复位 —————————
    private void ApplyInfluenceOverride()
    {
        if (!overrideInfluence) return;

        if (constraintsHandler) constraintsHandler.remoteInfluence = remoteInfluence;
        if (solver)             solver.localInfluence   = localInfluence;
    }

    private void ResetInfluenceOverride()
    {
        if (!overrideInfluence) return;

        if (constraintsHandler) constraintsHandler.ResetInfluence();
        if (solver)             solver.ResetInfluence();
    }
    
}