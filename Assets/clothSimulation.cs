using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 简易 Verlet 布料模拟（仅点云可视化）。
/// 移除了所有 LineRenderer 相关逻辑，
/// 通过 Gizmos 绘制点来观察布料形变。
/// </summary>
public class ClothSimulation : MonoBehaviour
{
    #region Public Parameters
    [Header("布料参数")]
    [Tooltip("布料在 X 方向的点数 (列数)")]
    public int clothWidth = 20;

    [Tooltip("布料在 Y 方向的点数 (行数)")]
    public int clothHeight = 15;

    [Tooltip("相邻点之间的自然长度 (米)")]
    public float restLength = 1f;

    [Tooltip("弹簧强度 (越大越硬)" )]
    public float springStrength = 50f;

    [Tooltip("速度衰减 (0~1)")]
    [Range(0f,1f)]
    public float damping = 0.99f;

    [Tooltip("重力加速度 (负值向下)")]
    public float gravity = -9.81f;

    [Tooltip("每个点的质量 (kg)")]
    public float pointMass = 1f;

    [Header("施力参数")]
    [Tooltip("按下按键时给中心点一个向上的力 (N)")]
    public float upwardForce = 100f;

    [Tooltip("施力按键")]
    public KeyCode forceKey = KeyCode.Space;

    [Header("固定点设置")]
    [Tooltip("固定顶边所有点")]
    public bool pinTopEdge = false;

    [Tooltip("仅固定顶边两角")]
    public bool pinTopCorners = true;

    [Header("可视化设置")]
    public bool showPoints = true;
    public Color pointColor = Color.white;
    public Color pinnedPointColor = Color.red;
    [Tooltip("Gizmos 球体半径 (米)")]
    public float gizmoRadius = 0.05f;
    #endregion

    #region Private Fields
    private ClothPoint[,] clothPoints;
    private List<ClothConstraint> constraints;
    // 用于施力到中心点
    private int centerX, centerY;
    #endregion

    #region Unity Callbacks
    private void Start()
    {
        InitializeCloth();
        CreateConstraints();
    }

    private void Update()
    {
        // 触发向上力
        if (Input.GetKeyDown(forceKey))
        {
            ApplyUpwardForce();
        }

        // 更新物理
        UpdatePhysics(Time.deltaTime);
    }

    private void OnDrawGizmos()
    {
        if (!showPoints || clothPoints == null) return;

        for (int x = 0; x < clothWidth; x++)
        {
            for (int y = 0; y < clothHeight; y++)
            {
                ClothPoint p = clothPoints[x, y];
                Gizmos.color = p.pinned ? pinnedPointColor : pointColor;
                Gizmos.DrawSphere(p.position, gizmoRadius);
            }
        }
    }
    #endregion

    #region Cloth Setup
    private void InitializeCloth()
    {
        clothPoints = new ClothPoint[clothWidth, clothHeight];
        centerX = clothWidth / 2;
        centerY = clothHeight / 2;

        Vector3 origin = transform.position;

        for (int x = 0; x < clothWidth; x++)
        {
            for (int y = 0; y < clothHeight; y++)
            {
                Vector3 localPos = new Vector3(
                    (x - clothWidth / 2f) * restLength,
                    (y - clothHeight / 2f) * restLength,
                    0f);

                bool pin = ShouldPinPoint(x, y);
                clothPoints[x, y] = new ClothPoint(origin + localPos, pin, pointMass);
            }
        }
    }

    private bool ShouldPinPoint(int x, int y)
    {
        if (pinTopEdge && y == clothHeight - 1) return true;
        if (pinTopCorners && y == clothHeight - 1 && (x == 0 || x == clothWidth - 1)) return true;
        return false;
    }

    private void CreateConstraints()
    {
        constraints = new List<ClothConstraint>();

        for (int x = 0; x < clothWidth; x++)
        {
            for (int y = 0; y < clothHeight; y++)
            {
                ClothPoint current = clothPoints[x, y];

                // 水平
                if (x < clothWidth - 1)
                {
                    ClothPoint right = clothPoints[x + 1, y];
                    constraints.Add(new ClothConstraint(current, right, restLength, springStrength));
                }

                // 垂直
                if (y < clothHeight - 1)
                {
                    ClothPoint up = clothPoints[x, y + 1];
                    constraints.Add(new ClothConstraint(current, up, restLength, springStrength));
                }

                // 对角 (左上 - 右下)
                if (x < clothWidth - 1 && y < clothHeight - 1)
                {
                    ClothPoint diag = clothPoints[x + 1, y + 1];
                    float diagLen = restLength * Mathf.Sqrt(2f);
                    constraints.Add(new ClothConstraint(current, diag, diagLen, springStrength * 0.5f));
                }

                // 对角 (右上 - 左下)
                if (x > 0 && y < clothHeight - 1)
                {
                    ClothPoint diag = clothPoints[x - 1, y + 1];
                    float diagLen = restLength * Mathf.Sqrt(2f);
                    constraints.Add(new ClothConstraint(current, diag, diagLen, springStrength * 0.5f));
                }
            }
        }
    }
    #endregion

    #region Simulation Core
    private void UpdatePhysics(float dt)
    {
        // 约束迭代（可视情况增加次数提高稳定性）
        foreach (var c in constraints)
            c.Satisfy();

        // 移动点
        for (int x = 0; x < clothWidth; x++)
        {
            for (int y = 0; y < clothHeight; y++)
            {
                clothPoints[x, y].Update(gravity, damping, dt);
            }
        }
    }

    private void ApplyUpwardForce()
    {
        ClothPoint center = clothPoints[centerX, centerY];
        if (!center.pinned)
        {
            center.AddForce(Vector3.up * upwardForce);
        }
        Debug.Log($"Apply upward force {upwardForce}N to center point ({centerX},{centerY})");
    }

    public void ResetCloth()
    {
        InitializeCloth();
    }
    #endregion
}

#region ClothPoint & Constraint Structs
[System.Serializable]
public class ClothPoint
{
    public Vector3 position;
    private Vector3 previousPosition;
    private Vector3 acceleration;
    public bool pinned;
    private readonly float mass;

    public ClothPoint(Vector3 pos, bool pinned, float mass)
    {
        this.position = pos;
        this.previousPosition = pos;
        this.acceleration = Vector3.zero;
        this.pinned = pinned;
        this.mass = Mathf.Max(mass, 0.0001f);
    }

    /// <summary>
    /// Verlet 积分更新位置。
    /// </summary>
    public void Update(float gravity, float damping, float dt)
    {
        if (pinned) return;

        // 计算速度
        Vector3 velocity = (position - previousPosition) * damping;
        previousPosition = position;

        // 加速度：重力 + 其它外力(已累加)
        acceleration.y += gravity;

        // Verlet 位移公式
        position += velocity + acceleration * dt * dt;

        // 清空外力
        acceleration = Vector3.zero;
    }

    public void AddForce(Vector3 force)
    {
        if (!pinned)
        {
            acceleration += force / mass;
        }
    }
}

[System.Serializable]
public class ClothConstraint
{
    private readonly ClothPoint a;
    private readonly ClothPoint b;
    private readonly float restLength;
    private readonly float strength;

    public ClothConstraint(ClothPoint a, ClothPoint b, float restLength, float strength)
    {
        this.a = a;
        this.b = b;
        this.restLength = restLength;
        this.strength = strength;
    }

    public void Satisfy()
    {
        Vector3 delta = b.position - a.position;
        float dist = delta.magnitude;
        if (dist <= 0f) return;

        float diff = (restLength - dist) / dist;
        Vector3 correction = delta * diff * 0.5f * strength * Time.deltaTime;

        if (!a.pinned) a.position -= correction;
        if (!b.pinned) b.position += correction;
    }
}
#endregion
