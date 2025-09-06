using System.Collections.Generic;
using UnityEngine;

public class fabrics : MonoBehaviour
{
    // ... (所有公开参数和大部分私有变量保持不变) ...

    // --------------------- 布网格与可视 ---------------------
    [Header("Cloth Properties")]
    public int width = 3;
    public int height = 3;
    public float nodeDistance = 0.3f;

    [Header("Node Visualization")]
    public bool showNodes = false;
    public GameObject nodePrefab;
    public Color nodeColor = Color.white;

    [Header("References")]
    public Material clothMaterial;

    // ----------------------- 物理参数 -----------------------
    [Header("Physics Settings")]
    public float mass = 0.2f;
    public float gravity = 9.8f;
    [Tooltip("轻阻尼 0.01~0.05；越大收敛越快但更黯。")]
    public float damping = 0.02f;
    public bool simulatePhysics = true;

    [Header("Wind Settings")]
    public bool enableWind = false;
    public Vector3 windDirection = Vector3.right;
    public float windStrength = 2.0f;
    public float windTurbulence = 0.1f;
    public float windFrequency = 1.0f;

    // ----------------------- XPBD 参数 -----------------------
    [Header("XPBD Settings")]
    [Tooltip("PBD 迭代次数（每个子步内）")]
    [Range(1, 50)] public int solverIterations = 12;

    [Tooltip("时间步分割，提升稳定性（1~4）")]
    [Range(1, 8)] public int substeps = 2;

    [Tooltip("距离约束合规（柔顺）值，0=刚性；推荐 0~1e-6")]
    public float distanceCompliance = 0f;

    [Tooltip("弯曲约束合规（柔顺）值，推荐 1e-6 ~ 1e-4")]
    public float bendingCompliance = 5e-6f;

    [Header("Constraint Weights")]
    [Tooltip("距离（结构+剪切）权重")]
    public float distanceWeight = 1.0f;

    [Tooltip("弯曲（跨两点距离简化）权重")]
    public float bendingWeight = 0.2f;

    [Header("Stability Settings")]
    public float minConstraintLength = 1e-6f;
    public float maxVelocity = 8f;
    public float sleepThreshold = 0.01f;

    [Header("Startup Pins")]
    public bool pinTopCornersOnStart = true;

    // ----------------------- 3x3 锚点 -----------------------
    [Header("External Anchor Drive (3x3)")]
    public bool showAnchors = true;
    [Tooltip("行主序 (0,0) 左下 → (2,2) 右上")]
    public Transform[] anchorPoints = new Transform[9];
    private bool[] isAnchorGrabbed = new bool[9];
    
    // ----------------------- 运行时缓存 -----------------------
    private GameObject clothObject;
    private Mesh clothMesh;
    private Vector3[] vertices;
    private Vector3[] projectedPositions;
    private int[] triangles;
    private Vector2[] uvs;
    private bool[] fixedNodes;
    private float[] invMasses;
    private Vector3[] velocities;
    private Vector3[] forces;
    private bool[] isSleeping;
    private float baseInvMass;
    private int[] anchorVertexIndex = new int[9];
    private GameObject[,] visualNodes;
    
    // [新增] 锚点预测所需的缓存
    private Vector3[] _anchorPrevPositions;
    private Vector3[] _anchorVelocities;

    // ... (约束和网络缓存部分保持不变) ...
    // ------------------- 约束 & XPBD 乘子缓存 -------------------
    private class Constraint
    {
        public int i1, i2;
        public float restLength, weight;
        public Constraint(int a, int b, float rl, float w) { i1 = a; i2 = b; restLength = rl; weight = w; }
    }
    private readonly List<Constraint> distanceConstraints = new();
    private readonly List<Constraint> bendingConstraints = new();
    private float[] _lambdaDist;
    private float[] _lambdaBend;
    
    // ----------------------- 网络缓存 -----------------------
    public class NetworkConstraint
    {
        public Vector3 targetPosition; 
        public Vector3 targetVelocity;
        public float influence;
        public float lastUpdateTime;
    }
    private readonly Dictionary<int, Dictionary<int, NetworkConstraint>> networkConstraints = new();
    private readonly List<KeyValuePair<int, int>> _keysToRemove = new();


    // ----------------------- 生命周期 -----------------------
    void Awake()
    {
        GenerateCloth();
        InitializeAnchorData();
        InitializeAnchorPrediction(); // [新增] 初始化锚点预测

        if (pinTopCornersOnStart)
        {
            SetFixedNode(0, height - 1, true);
            SetFixedNode(width - 1, height - 1, true);
        }
    }

    void FixedUpdate()
    {
        if (simulatePhysics)
            UpdatePhysics(Time.fixedDeltaTime);
    }

    void Update()
    {
        UpdateAnchorVelocities(Time.deltaTime); // [新增] 在Update中计算锚点速度
        ToggleAnchorVisibility(showAnchors);
        UpdateMesh();
        UpdateNodeVisuals();
    }

    // [新增] 初始化锚点预测所需的缓存
    void InitializeAnchorPrediction()
    {
        _anchorPrevPositions = new Vector3[9];
        _anchorVelocities = new Vector3[9];
        for (int i = 0; i < 9; i++)
        {
            if (anchorPoints[i] != null)
            {
                _anchorPrevPositions[i] = anchorPoints[i].position;
            }
            _anchorVelocities[i] = Vector3.zero;
        }
    }

    // [新增] 在Update中计算并更新锚点的实时速度
    void UpdateAnchorVelocities(float dt)
    {
        if (dt <= 1e-6f) return;
        for (int i = 0; i < 9; i++)
        {
            if (anchorPoints[i] != null && isAnchorGrabbed[i])
            {
                Vector3 currentPos = anchorPoints[i].position;
                _anchorVelocities[i] = (currentPos - _anchorPrevPositions[i]) / dt;
                _anchorPrevPositions[i] = currentPos;
            }
            else
            {
                // 如果没有被抓取，速度清零
                _anchorVelocities[i] = Vector3.zero;
            }
        }
    }
    
    // ... (ClearTimedOutNetworkConstraints 保持不变) ...
    void ClearTimedOutNetworkConstraints()
    {
        _keysToRemove.Clear();
        foreach (var pair in networkConstraints)
        {
            int vertexIndex = pair.Key;
            var sources = pair.Value;
            foreach (var sourcePair in sources)
            {
                int sourceId = sourcePair.Key;
                if (Time.time - sourcePair.Value.lastUpdateTime > 0.5f)
                {
                    _keysToRemove.Add(new KeyValuePair<int, int>(vertexIndex, sourceId));
                }
            }
        }
        foreach (var keyPair in _keysToRemove)
        {
            int vertexIndex = keyPair.Key;
            int sourceId = keyPair.Value;
            if (networkConstraints.TryGetValue(vertexIndex, out var sources))
            {
                sources.Remove(sourceId);
                if (sources.Count == 0)
                {
                    networkConstraints.Remove(vertexIndex);
                }
            }
        }
    }


    // ------------------- 主循环-------------------
    void UpdatePhysics(float dt)
    {
        int sub = Mathf.Max(1, substeps);
        float h = dt / sub;

        for (int s = 0; s < sub; s++)
        {
            ApplyNetworkVelocities();
            CalculateForces(Time.time);
            PredictPositions(h);
            
            // [修改] 传入子步时间 h 用于预测
            ApplyAnchorKinematic(h);

            for (int iter = 0; iter < solverIterations; iter++)
            {
                for (int i = 0; i < distanceConstraints.Count; i++)
                    SolveConstraintXPBD(distanceConstraints[i], ref _lambdaDist[i], distanceCompliance, h);
                for (int i = 0; i < bendingConstraints.Count; i++)
                    SolveConstraintXPBD(bendingConstraints[i], ref _lambdaBend[i], bendingCompliance, h);

                SolveNetworkPositionConstraints();
            }

            UpdateVelocitiesAndPositions(h);
        }

        UpdateSleepState();
        ClearTimedOutNetworkConstraints();
    }

    // [修改] 增加参数 h，并应用锚点位置预测
    void ApplyAnchorKinematic(float h)
    {
        // 1) 设置动态点的质量 (这部分逻辑不变)
        for (int i = 0; i < vertices.Length; i++)
        {
            if (fixedNodes[i] || IsNetworkHardPinned(i))
                invMasses[i] = 0f;
            else
                invMasses[i] = baseInvMass;
        }

        // 2) [修改] 本地 XR 抓取，应用速度预测
        for (int a = 0; a < 9; a++)
        {
            if (!isAnchorGrabbed[a]) continue;
            var t = anchorPoints[a];
            if (!t) continue;

            int v = anchorVertexIndex[a];
            invMasses[v] = 0f;

            // --- 对操控点进行速度预测 ---
            // 1. 获取当前世界位置和在Update中算出的速度
            Vector3 currentWorldPos = t.position;
            Vector3 worldVel = _anchorVelocities[a];

            // 2. 预测下一个子步的世界位置
            Vector3 predictedWorldPos = currentWorldPos + worldVel * h;

            // 3. 转换为本地坐标并应用到预测位置上
            Vector3 predictedLocalPos = transform.InverseTransformPoint(predictedWorldPos);
            projectedPositions[v] = predictedLocalPos;
        }

        // 3) 网络硬钉点（这部分逻辑不变）
        foreach(var pair in networkConstraints)
        {
            int vertexIndex = pair.Key;
            if (IsNetworkHardPinned(vertexIndex))
            {
                var sources = pair.Value;
                float totalInfluence = 0f;
                Vector3 fusedTargetPosition = Vector3.zero;

                foreach (var sourcePair in sources)
                {
                    var c = sourcePair.Value;
                    if (Time.time - c.lastUpdateTime <= 0.5f)
                    {
                        totalInfluence += c.influence;
                        fusedTargetPosition += c.targetPosition * c.influence;
                    }
                }
                if (totalInfluence > 1e-6f)
                {
                    projectedPositions[vertexIndex] = fusedTargetPosition / totalInfluence;
                }
            }
        }
    }

    // ... (从 GenerateCloth() 到脚本末尾的所有其他函数都保持不变) ...
    public void GenerateCloth()
    {
        if (clothObject != null) Destroy(clothObject);

        clothObject = new GameObject("ClothMesh");
        clothObject.transform.SetParent(transform, worldPositionStays: false);
        clothObject.transform.localPosition = Vector3.zero;

        var mf = clothObject.AddComponent<MeshFilter>();
        var mr = clothObject.AddComponent<MeshRenderer>();
        clothMesh = new Mesh();
        mf.sharedMesh = clothMesh;
        mr.sharedMaterial = clothMaterial;

        CreateVertices();
        CreateTriangles();
        CreateUVs();
        CreateConstraints();
        InitializePhysics();

        if (showNodes) CreateVisualNodes();

        UpdateMesh();
        AddColliderToCloth();
    }

    void CreateVertices()
    {
        vertices = new Vector3[width * height];
        fixedNodes = new bool[width * height];
        invMasses = new float[width * height];

        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int idx = y * width + x;
                vertices[idx] = new Vector3(x * nodeDistance, y * nodeDistance, 0f);
                fixedNodes[idx] = false;
                invMasses[idx] = 1f / Mathf.Max(1e-6f, mass);
            }
    }

    void CreateTriangles()
    {
        triangles = new int[(width - 1) * (height - 1) * 6];
        int t = 0;
        for (int y = 0; y < height - 1; y++)
            for (int x = 0; x < width - 1; x++)
            {
                int v = y * width + x;
                triangles[t++] = v;
                triangles[t++] = v + width;
                triangles[t++] = v + 1;
                triangles[t++] = v + 1;
                triangles[t++] = v + width;
                triangles[t++] = v + width + 1;
            }
    }

    void CreateUVs()
    {
        uvs = new Vector2[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                uvs[y * width + x] = new Vector2((float)x / (width - 1), (float)y / (height - 1));
    }

    void CreateConstraints()
    {
        distanceConstraints.Clear();
        bendingConstraints.Clear();

        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;
                if (x < width - 1)
                    distanceConstraints.Add(new Constraint(i, i + 1, nodeDistance, distanceWeight));
                if (y < height - 1)
                    distanceConstraints.Add(new Constraint(i, i + width, nodeDistance, distanceWeight));
                if (x < width - 1 && y < height - 1)
                {
                    float diag = nodeDistance * Mathf.Sqrt(2f);
                    distanceConstraints.Add(new Constraint(i, i + width + 1, diag, distanceWeight * 0.7f));
                    distanceConstraints.Add(new Constraint(i + 1, i + width, diag, distanceWeight * 0.7f));
                }
                if (x < width - 2)
                    bendingConstraints.Add(new Constraint(i, i + 2, 2f * nodeDistance, bendingWeight));
                if (y < height - 2)
                    bendingConstraints.Add(new Constraint(i, i + 2 * width, 2f * nodeDistance, bendingWeight));
            }

        _lambdaDist = new float[distanceConstraints.Count];
        _lambdaBend = new float[bendingConstraints.Count];
    }

    void InitializePhysics()
    {
        projectedPositions = new Vector3[vertices.Length];
        System.Array.Copy(vertices, projectedPositions, vertices.Length);
        velocities = new Vector3[vertices.Length];
        forces = new Vector3[vertices.Length];
        isSleeping = new bool[vertices.Length];
        baseInvMass = 1f / Mathf.Max(1e-6f, mass);
    }

    void CreateVisualNodes()
    {
        visualNodes = new GameObject[width, height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int idx = y * width + x;
                GameObject node = nodePrefab ? Instantiate(nodePrefab, clothObject.transform) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
                node.transform.localPosition = vertices[idx];
                node.transform.localScale = Vector3.one * 0.08f;
                node.name = $"NodeVis_{x}_{y}";
                var rend = node.GetComponent<Renderer>();
                if (rend) rend.material.color = fixedNodes[idx] ? Color.red : nodeColor;
                visualNodes[x, y] = node;
            }
    }

    void UpdateNodeVisuals()
    {
        if (!showNodes || visualNodes == null) return;
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var n = visualNodes[x, y];
                if (n) n.transform.localPosition = vertices[y * width + x];
            }
    }

    void UpdateMesh()
    {
        if (!clothMesh) return;
        clothMesh.Clear();
        clothMesh.vertices = vertices;
        clothMesh.triangles = triangles;
        clothMesh.uv = uvs;
        clothMesh.RecalculateNormals();
        clothMesh.RecalculateBounds();
        if (clothObject)
        {
            var mc = clothObject.GetComponent<MeshCollider>();
            if (mc) { mc.sharedMesh = null; mc.sharedMesh = clothMesh; }
        }
    }

    void SolveNetworkPositionConstraints()
    {
        foreach (var pair in networkConstraints)
        {
            int index = pair.Key;
            
            if (invMasses[index] == 0f) continue;

            var sources = pair.Value;
            float totalInfluence = 0f;
            Vector3 fusedTargetPosition = Vector3.zero;

            foreach (var sourcePair in sources)
            {
                var constraint = sourcePair.Value;
                if (Time.time - constraint.lastUpdateTime <= 0.5f)
                {
                    totalInfluence += constraint.influence;
                    fusedTargetPosition += constraint.targetPosition * constraint.influence;
                }
            }

            if (totalInfluence > 1e-6f)
            {
                fusedTargetPosition /= totalInfluence;

                Vector3 correction = (fusedTargetPosition - projectedPositions[index]) * Mathf.Clamp01(totalInfluence);
                projectedPositions[index] += correction;
            }
        }
    }

    public void AddColliderToCloth()
    {
        if (!clothObject) return;
        var mc = clothObject.GetComponent<MeshCollider>();
        if (!mc) mc = clothObject.AddComponent<MeshCollider>();
        mc.sharedMesh = clothMesh;
    }

    void InitializeAnchorData()
    {
        for (int ay = 0; ay < 3; ay++)
            for (int ax = 0; ax < 3; ax++)
            {
                int a = ay * 3 + ax;
                anchorVertexIndex[a] = AnchorToVertexIndex(ax, ay);
            }
    }

    public void ToggleAnchorVisibility(bool visible)
    {
        if (anchorPoints == null) return;
        foreach (var t in anchorPoints)
        {
            if (!t) continue;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        }
    }

    int AnchorToVertexIndex(int ax, int ay)
    {
        int vx = Mathf.RoundToInt(ax * (width - 1) / 2f);
        int vy = Mathf.RoundToInt(ay * (height - 1) / 2f);
        return vy * width + vx;
    }

    public void SetAnchorGrabState(int anchorIndex, bool isGrabbed)
    {
        if ((uint)anchorIndex < 9) isAnchorGrabbed[anchorIndex] = isGrabbed;
    }

    public int GetAnchorVertexIndex(int anchorIndex)
    {
        return ((uint)anchorIndex < 9) ? anchorVertexIndex[anchorIndex] : -1;
    }

    void CalculateForces(float time)
    {
        Vector3 localGravity = transform.InverseTransformDirection(Vector3.down * gravity);
        for (int i = 0; i < vertices.Length; i++)
        {
            forces[i] = Vector3.zero;
            if (invMasses[i] == 0f) continue;
            forces[i] += localGravity;
            if (enableWind)
            {
                Vector3 localWindDir = transform.InverseTransformDirection(windDirection);
                forces[i] += CalculateWindForce(i, time, localWindDir);
            }
        }
    }

    Vector3 CalculateWindForce(int idx, float time, Vector3 localWindDir)
    {
        float noise = (Mathf.PerlinNoise(time * windFrequency, idx * 0.1f) - 0.5f) * 2f;
        Vector3 turb = new Vector3(
            Mathf.PerlinNoise(idx * 0.5f, time * windFrequency + 10f) - 0.5f,
            Mathf.PerlinNoise(idx * 0.5f, time * windFrequency + 20f) - 0.5f,
            Mathf.PerlinNoise(idx * 0.5f, time * windFrequency + 30f) - 0.5f
        ).normalized * windTurbulence;
        return (localWindDir.normalized + turb) * (windStrength + noise);
    }

    void PredictPositions(float dt)
    {
        float dampMul = Mathf.Clamp01(1f - damping);
        float vmax2 = maxVelocity * maxVelocity;
        for (int i = 0; i < vertices.Length; i++)
        {
            if (invMasses[i] == 0f)
            {
                projectedPositions[i] = vertices[i];
                continue;
            }
            velocities[i] = velocities[i] * dampMul + forces[i] * dt;
            if (velocities[i].sqrMagnitude > vmax2) velocities[i] *= (maxVelocity / Mathf.Sqrt(velocities[i].sqrMagnitude));
            projectedPositions[i] = vertices[i] + velocities[i] * dt;
        }
    }

    void SolveConstraintXPBD(Constraint c, ref float lambda, float compliance, float h)
    {
        int i1 = c.i1, i2 = c.i2;
        float w1 = invMasses[i1];
        float w2 = invMasses[i2];
        if (w1 + w2 <= 0f) return;

        Vector3 p1 = projectedPositions[i1];
        Vector3 p2 = projectedPositions[i2];
        Vector3 n = p2 - p1;
        float len = n.magnitude;
        if (len < minConstraintLength) return;

        float C = len - c.restLength;
        float alpha = compliance / (h * h);
        float dlambda = -(C + alpha * lambda) / (w1 + w2 + alpha);

        Vector3 corr = (n / len) * dlambda * c.weight;
        if (w1 > 0f) projectedPositions[i1] -= w1 * corr;
        if (w2 > 0f) projectedPositions[i2] += w2 * corr;

        lambda += dlambda;
    }

    void UpdateVelocitiesAndPositions(float dt)
    {
        if (dt <= 0f) return;
        float invDt = 1f / dt;
        float vmax2 = maxVelocity * maxVelocity;
        for (int i = 0; i < vertices.Length; i++)
        {
            if (invMasses[i] == 0f)
            {
                vertices[i] = projectedPositions[i];
                velocities[i] = Vector3.zero;
                continue;
            }
            Vector3 v = (projectedPositions[i] - vertices[i]) * invDt;
            if (v.sqrMagnitude > vmax2) v *= (maxVelocity / Mathf.Sqrt(v.sqrMagnitude));
            velocities[i] = v;
            vertices[i] = projectedPositions[i];
        }
    }

    void UpdateSleepState()
    {
        float v2th = sleepThreshold * sleepThreshold;
        for (int i = 0; i < vertices.Length; i++)
        {
            if (invMasses[i] == 0f) { isSleeping[i] = true; continue; }
            if (velocities[i].sqrMagnitude < v2th && forces[i].sqrMagnitude < v2th)
            {
                isSleeping[i] = true;
                velocities[i] = Vector3.zero;
            }
            else isSleeping[i] = false;
        }
    }

    public Vector3 GetVertexPosition(int index)
    {
        if ((uint)index < vertices.Length)
            return transform.TransformPoint(vertices[index]);
        return transform.position;
    }

    public int FindClosestVertexIndex(Vector3 worldPos)
    {
        Vector3 localPos = transform.InverseTransformPoint(worldPos);
        int closest = -1;
        float min2 = float.MaxValue;
        for (int i = 0; i < vertices.Length; i++)
        {
            float d2 = (vertices[i] - localPos).sqrMagnitude;
            if (d2 < min2) { min2 = d2; closest = i; }
        }
        return closest;
    }

    public GameObject GetClothObject() => clothObject;

    public void SetFixedNode(int x, int y, bool isFixed)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return;
        int idx = y * width + x;
        fixedNodes[idx] = isFixed;
        invMasses[idx] = isFixed ? 0f : baseInvMass;
        if (isFixed) velocities[idx] = Vector3.zero;
    }
    
    bool IsNetworkHardPinned(int i)
    {
        if (networkConstraints.TryGetValue(i, out var sources))
        {
            float totalInfluence = 0;
            foreach (var sourcePair in sources)
            {
                if (Time.time - sourcePair.Value.lastUpdateTime <= 0.5f)
                {
                    totalInfluence += sourcePair.Value.influence;
                }
            }
            return totalInfluence >= 0.999f;
        }
        return false;
    }

    public void GetVertexNeighbors(int centerIndex, int distance, List<int> result)
    {
        result.Clear();
        if ((uint)centerIndex >= vertices.Length || distance < 1) return;
        int centerX = centerIndex % width;
        int centerY = centerIndex / width;
        for (int y = centerY - distance; y <= centerY + distance; y++)
        {
            for (int x = centerX - distance; x <= centerX + distance; x++)
            {
                if (x >= 0 && x < width && y >= 0 && y < height)
                {
                    result.Add(y * width + x);
                }
            }
        }
    }
    
    public void UpdateNetworkConstraint(int vertexIndex, int sourceId, Vector3 worldPosition, Vector3 worldVelocity, float influence)
    {
        if ((uint)vertexIndex >= vertices.Length) return;

        if (!networkConstraints.ContainsKey(vertexIndex))
        {
            networkConstraints[vertexIndex] = new Dictionary<int, NetworkConstraint>();
        }

        if (!networkConstraints[vertexIndex].ContainsKey(sourceId))
        {
            networkConstraints[vertexIndex][sourceId] = new NetworkConstraint();
        }

        var constraint = networkConstraints[vertexIndex][sourceId];
        constraint.targetPosition = transform.InverseTransformPoint(worldPosition);
        constraint.targetVelocity = transform.InverseTransformDirection(worldVelocity);
        constraint.influence = influence;
        constraint.lastUpdateTime = Time.time;
    }

    public Vector3 GetVertexVelocity(int index)
    {
        if ((uint)index < velocities.Length)
        {
            return transform.TransformDirection(velocities[index]);
        }
        return Vector3.zero;
    }
    
    void ApplyNetworkVelocities()
    {
        foreach (var pair in networkConstraints)
        {
            int index = pair.Key;
            
            if (invMasses[index] == 0f) continue;
            
            var sources = pair.Value;
            float totalInfluence = 0f;
            Vector3 fusedTargetVelocity = Vector3.zero;

            foreach (var sourcePair in sources)
            {
                var constraint = sourcePair.Value;
                if (Time.time - constraint.lastUpdateTime <= 0.5f)
                {
                    totalInfluence += constraint.influence;
                    fusedTargetVelocity += constraint.targetVelocity * constraint.influence;
                }
            }

            if (totalInfluence > 1e-6f)
            {
                fusedTargetVelocity /= totalInfluence;
                
                velocities[index] = Vector3.Lerp(
                    velocities[index],
                    fusedTargetVelocity,
                    Mathf.Clamp01(totalInfluence)
                );
            }
        }
    }
}