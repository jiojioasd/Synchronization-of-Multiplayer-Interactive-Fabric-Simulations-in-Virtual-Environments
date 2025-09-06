using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class fabricsPBD : MonoBehaviour
{
    // ---------- Grid ----------
    [Header("Cloth Grid")]
    [Min(2)] public int width = 20;
    [Min(2)] public int height = 20;
    [Min(0.001f)] public float nodeDistance = 0.2f;

    // ---------- Rendering ----------
    [Header("Rendering")]
    [Tooltip("Leave empty to auto-create a reasonable material (URP/Lit -> Standard -> Sprites/Default).")]
    public Material material;

    // ---------- PBD ----------
    [Header("PBD Physics")]
    [Min(1e-6f)] public float massPerNode = 0.02f;
    public float gravity = 9.81f;
    [Range(0, 1)] public float damping = 0.02f;
    [Range(1, 80)] public int solverIterations = 12;

    [Header("Stiffness")]
    [Range(0, 1)] public float structuralStiffness = 1.0f; // edges + shear
    [Range(0, 1)] public float bendingStiffness = 0.3f;    // 2-step neighbor

    [Header("Startup Pins")]
    public bool pinTopCornersOnStart = true;

    [Header("External Pins (hard constraints)")]
    public bool useExternalPins = true;
    public Transform[] externalPinTargets; // world targets
    public int[] externalPinIndices;       // y*width + x

    // ---------- Runtime ----------
    Mesh mesh;
    Transform meshRoot; // child with MF/MR
    Vector3[] x;        // local positions
    Vector3[] xPrev;    // previous local
    Vector3[] xPred;    // predicted local
    Vector3[] v;        // local velocity
    Vector3[] f;        // local force
    bool[] fixedNode;   // programmatic pins
    Vector2[] uvs;
    int[] tris;

    struct DistC { public int a,b; public float rest, w; }
    struct BendC { public int a,b; public float rest, w; }
    List<DistC> dlist = new();
    List<BendC> blist = new();

    // ---------- Unity ----------
    void Reset() { EnsureRenderer(true); }
    void OnEnable() { Build(true); UpdateMesh(); }
    void OnValidate()
    {
        width = Mathf.Max(2, width);
        height = Mathf.Max(2, height);
        nodeDistance = Mathf.Max(1e-4f, nodeDistance);
        Build(false);
        UpdateMesh();
    }

    void Start()
    {
        if (pinTopCornersOnStart)
        {
            SetFixedNode(0, height - 1, true);
            SetFixedNode(width - 1, height - 1, true);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || x == null) return;

        Backup();
        AccumulateForces();
        Predict(dt);

        for (int it = 0; it < solverIterations; it++)
        {
            SolveDistances();
            SolveBending();
            if (useExternalPins) ApplyExternalPins();
        }

        Integrate(dt);
        UpdateMesh();
    }

    // ---------- Public API ----------
    public void SetFixedNode(int xIdx, int yIdx, bool on)
    {
        int i = Idx(xIdx, yIdx);
        if (!Valid(i)) return;
        fixedNode[i] = on;
        if (on) { v[i] = Vector3.zero; xPred[i] = x[i]; }
    }
    public void ClearAllFixedNodes()
    {
        if (fixedNode == null) return;
        for (int i = 0; i < fixedNode.Length; i++) fixedNode[i] = false;
    }
    public void SetNodeWorldPositionHard(int xIdx, int yIdx, Vector3 worldPos)
    {
        int i = Idx(xIdx, yIdx);
        if (!Valid(i)) return;
        var local = SafeWorldToLocal(worldPos);
        if (!IsFinite(local)) return;
        x[i] = xPrev[i] = xPred[i] = local;
        v[i] = Vector3.zero;
    }
    public void SetManyNodeWorldPositionsHard(IList<int> indices, IList<Vector3> worldPos)
    {
        int n = Mathf.Min(indices?.Count ?? 0, worldPos?.Count ?? 0);
        for (int k = 0; k < n; k++)
        {
            int i = indices[k];
            if (!Valid(i)) continue;
            var local = SafeWorldToLocal(worldPos[k]);
            if (!IsFinite(local)) continue;
            x[i] = xPrev[i] = xPred[i] = local;
            v[i] = Vector3.zero;
        }
    }
    public Vector3[] GetAllWorldPositions()
    {
        var r = new Vector3[x.Length];
        var l2w = transform.localToWorldMatrix;
        for (int i = 0; i < x.Length; i++) r[i] = l2w.MultiplyPoint3x4(x[i]);
        return r;
    }
    public void SetExternalPins(Transform[] targets, int[] indices)
    {
        externalPinTargets = targets;
        externalPinIndices = indices;
    }

    // ---------- Build ----------
    void EnsureRenderer(bool forceNewMat = false)
    {
        // child container
        var mf = GetComponentInChildren<MeshFilter>();
        var mr = GetComponentInChildren<MeshRenderer>();
        if (!mf || !mr)
        {
            var child = new GameObject("ClothMesh");
            child.transform.SetParent(transform, false);
            meshRoot = child.transform;
            mf = child.AddComponent<MeshFilter>();
            mr = child.AddComponent<MeshRenderer>();
        }
        else meshRoot = mf.transform;

        // material: field -> existing -> auto
        if (forceNewMat || mr.sharedMaterial == null)
        {
            mr.sharedMaterial = material != null ? material : CreateDefaultMaterial();
        }
        // keep reference so Inspector能看到
        if (material == null) material = mr.sharedMaterial;

        if (mesh == null)
        {
            mesh = new Mesh { name = "ClothPBD" };
            mesh.MarkDynamic();
            mf.sharedMesh = mesh;
        }
        else mf.sharedMesh = mesh;
    }

    Material CreateDefaultMaterial()
    {
        Shader s =
            Shader.Find("Universal Render Pipeline/Lit") ??
            Shader.Find("Standard") ??
            Shader.Find("Sprites/Default");
        var m = new Material(s) { name = "Cloth_AutoMat" };
        return m;
    }

    void Build(bool initPositions)
    {
        EnsureRenderer();

        int n = width * height;
        bool alloc = x == null || x.Length != n;

        if (alloc)
        {
            x     = new Vector3[n];
            xPrev = new Vector3[n];
            xPred = new Vector3[n];
            v     = new Vector3[n];
            f     = new Vector3[n];
            fixedNode = new bool[n];
            uvs = new Vector2[n];
            tris = new int[(width - 1) * (height - 1) * 6];
        }

        if (initPositions || alloc)
        {
            for (int y = 0; y < height; y++)
            for (int xg = 0; xg < width; xg++)
            {
                int i = Idx(xg, y);
                Vector3 p = new Vector3(xg * nodeDistance, -y * nodeDistance, 0f); // local
                x[i] = xPrev[i] = xPred[i] = p;
                v[i] = f[i] = Vector3.zero;
                fixedNode[i] = false;
                uvs[i] = new Vector2((float)xg / (width - 1), (float)y / (height - 1));
            }

            int t = 0;
            for (int y = 0; y < height - 1; y++)
            for (int xg = 0; xg < width - 1; xg++)
            {
                int i = Idx(xg, y);
                int iR = Idx(xg + 1, y);
                int iU = Idx(xg, y + 1);
                int iUR = Idx(xg + 1, y + 1);

                tris[t++] = i;   tris[t++] = iUR; tris[t++] = iU;
                tris[t++] = i;   tris[t++] = iR;  tris[t++] = iUR;
            }

            BuildConstraints();
        }
    }

    void BuildConstraints()
    {
        dlist.Clear(); blist.Clear();
        // structural + shear
        for (int y = 0; y < height; y++)
        for (int xg = 0; xg < width; xg++)
        {
            int i = Idx(xg, y);
            if (xg + 1 < width)  AddDist(i, Idx(xg + 1, y), nodeDistance, structuralStiffness);
            if (y + 1 < height)  AddDist(i, Idx(xg, y + 1), nodeDistance, structuralStiffness);

            if (xg + 1 < width && y + 1 < height)
                AddDist(i, Idx(xg + 1, y + 1), nodeDistance * Mathf.Sqrt(2f), structuralStiffness);
            if (xg - 1 >= 0 && y + 1 < height)
                AddDist(i, Idx(xg - 1, y + 1), nodeDistance * Mathf.Sqrt(2f), structuralStiffness);
        }
        // bending
        for (int y = 0; y < height; y++)
        for (int xg = 0; xg < width; xg++)
        {
            int i = Idx(xg, y);
            if (xg + 2 < width)  AddBend(i, Idx(xg + 2, y), nodeDistance * 2f, bendingStiffness);
            if (y + 2 < height)  AddBend(i, Idx(xg, y + 2), nodeDistance * 2f, bendingStiffness);
        }
    }
    void AddDist(int a,int b,float rest,float w) => dlist.Add(new DistC{a=a,b=b,rest=rest,w=Mathf.Clamp01(w)});
    void AddBend(int a,int b,float rest,float w)=> blist.Add(new BendC{a=a,b=b,rest=rest,w=Mathf.Clamp01(w)});

    // ---------- PBD Steps ----------
    void Backup() { System.Array.Copy(x, xPrev, x.Length); }

    void AccumulateForces()
    {
        Vector3 g = new Vector3(0, -gravity, 0) * massPerNode;
        for (int i = 0; i < x.Length; i++)
        {
            f[i] = Vector3.zero;
            if (!fixedNode[i]) f[i] += g;
        }
    }

    void Predict(float dt)
    {
        float damp = Mathf.Clamp01(damping);
        for (int i = 0; i < x.Length; i++)
        {
            if (fixedNode[i]) { xPred[i] = x[i]; continue; }
            Vector3 a = f[i] / Mathf.Max(1e-8f, massPerNode);
            v[i] = (v[i] + a * dt) * (1f - damp);
            xPred[i] = x[i] + v[i] * dt;
        }
    }

    void SolveDistances()
    {
        foreach (var c in dlist)
        {
            int i1 = c.a, i2 = c.b;
            Vector3 p1 = xPred[i1], p2 = xPred[i2];
            Vector3 n = p2 - p1; float len = n.magnitude;
            if (len < 1e-7f) continue;
            float w1 = fixedNode[i1] ? 0f : 1f, w2 = fixedNode[i2] ? 0f : 1f, wsum = w1 + w2;
            if (wsum <= 0f) continue;
            float diff = (len - c.rest) / len;
            Vector3 corr = n * diff * c.w;
            xPred[i1] += corr * (-w1 / wsum);
            xPred[i2] += corr * ( +w2 / wsum);
        }
    }

    void SolveBending()
    {
        foreach (var b in blist)
        {
            int i1 = b.a, i2 = b.b;
            Vector3 p1 = xPred[i1], p2 = xPred[i2];
            Vector3 n = p2 - p1; float len = n.magnitude;
            if (len < 1e-7f) continue;
            float w1 = fixedNode[i1] ? 0f : 1f, w2 = fixedNode[i2] ? 0f : 1f, wsum = w1 + w2;
            if (wsum <= 0f) continue;
            float diff = (len - b.rest) / len;
            Vector3 corr = n * diff * b.w;
            xPred[i1] += corr * (-w1 / wsum);
            xPred[i2] += corr * ( +w2 / wsum);
        }
    }

    void ApplyExternalPins()
    {
        if (externalPinTargets == null || externalPinIndices == null) return;
        int n = Mathf.Min(externalPinTargets.Length, externalPinIndices.Length);
        for (int k = 0; k < n; k++)
        {
            var t = externalPinTargets[k];
            int idx = externalPinIndices[k];
            if (!t || !Valid(idx)) continue;

            var pLocal = SafeWorldToLocal(t.position);
            if (!IsFinite(pLocal))
            {
                // 只警告一次，避免刷屏
                Debug.LogWarning($"[fabrics] External pin target has non-finite position: {t.name}");
                continue;
            }
            xPred[idx] = pLocal; // 硬约束（local）
        }
    }

    void Integrate(float dt)
    {
        float invDt = dt > 1e-6f ? (1f/dt) : 0f;
        for (int i = 0; i < x.Length; i++)
        {
            if (fixedNode[i]) { v[i] = Vector3.zero; x[i] = xPred[i]; }
            else
            {
                Vector3 vel = (xPred[i] - xPrev[i]) * invDt;
                v[i] = vel;
                x[i] = xPred[i];
            }
        }
    }

    // ---------- Mesh ----------
    static bool IsFinite(Vector3 v) =>
        !(float.IsNaN(v.x) || float.IsInfinity(v.x) ||
          float.IsNaN(v.y) || float.IsInfinity(v.y) ||
          float.IsNaN(v.z) || float.IsInfinity(v.z));

    void UpdateMesh()
    {
        if (mesh == null || x == null || x.Length != width * height) return;

        // 直接用本地坐标
        var verts = new Vector3[x.Length];
        for (int i = 0; i < x.Length; i++)
            verts[i] = IsFinite(x[i]) ? x[i] : Vector3.zero;

        mesh.Clear();
        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.uv = uvs;

        // 兜底 bounds：以网格尺寸估一个合理盒子，避免 AABB 被 NaN 拉爆
        var size = Mathf.Max(0.001f, nodeDistance * Mathf.Max(width, height));
        mesh.bounds = new Bounds(new Vector3((width-1)*nodeDistance*0.5f, -(height-1)*nodeDistance*0.5f, 0), Vector3.one * size * 2f);

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    // ---------- Helpers ----------
    int Idx(int xg,int y)=> y*width + xg;
    bool Valid(int i)=> i>=0 && i<width*height;

    Vector3 SafeWorldToLocal(Vector3 w)
    {
        // 使用矩阵变换，比 InverseTransformPoint 更容易统一兜底
        var w2l = transform.worldToLocalMatrix;
        var p = w2l.MultiplyPoint3x4(w);
        // 极端情况下父层奇异会造成非有限，直接返回 zero 让上层跳过
        return p;
    }
}