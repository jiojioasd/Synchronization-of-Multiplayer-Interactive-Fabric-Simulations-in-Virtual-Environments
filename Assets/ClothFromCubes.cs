using UnityEngine;
using System.Collections.Generic;

public class CubeClothSimulation : MonoBehaviour
{
    [Header("布料网格设置")]
    public int clothWidth = 10;  // 布料网格宽度（顶点数）
    public int clothHeight = 10; // 布料网格高度（顶点数）
    public float clothSize = 3f;  // 布料实际大小
    
    [Header("物理参数")]
    public float springStiffness = 50f;
    public float dampingFactor = 5f;
    public Vector3 gravity = new Vector3(0, -9.81f, 0);
    public float mass = 0.1f;
    
    [Header("立方体影响")]
    public float influenceRadius = 0.5f;  // 立方体对布料点的影响半径
    public float influenceStrength = 10f; // 影响强度
    
    private GameObject clothObject;
    private Mesh clothMesh;
    private Vector3[] vertices;
    private Vector3[] velocities;
    private int[] triangles;
    private List<Spring> springs;
    private GameObject[] cubes;
    private Vector3[] lastCubePositions;
    
    private class Spring
    {
        public int pointA;
        public int pointB;
        public float restLength;
        
        public Spring(int a, int b, float length)
        {
            pointA = a;
            pointB = b;
            restLength = length;
        }
    }
    
    void Start()
    {
        // 获取所有立方体（不修改它们）
        CollectCubes();
        
        // 创建布料网格
        CreateClothMesh();
        
        // 创建弹簧系统
        CreateSprings();
    }
    
    void CollectCubes()
    {
        // 收集所有立方体
        cubes = new GameObject[transform.childCount];
        lastCubePositions = new Vector3[transform.childCount];
        
        for (int i = 0; i < transform.childCount; i++)
        {
            cubes[i] = transform.GetChild(i).gameObject;
            lastCubePositions[i] = cubes[i].transform.position;
        }
    }
    
    void CreateClothMesh()
    {
        // 创建布料游戏对象
        clothObject = new GameObject("ClothMesh");
        clothObject.transform.parent = transform;
        clothObject.transform.localPosition = new Vector3(0, 0.5f, 0); // 稍微在立方体上方
        
        // 添加网格组件
        MeshFilter meshFilter = clothObject.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = clothObject.AddComponent<MeshRenderer>();
        
        // 创建材质
        Material clothMaterial = new Material(Shader.Find("Standard"));
        clothMaterial.color = new Color(0.8f, 0.8f, 1f, 0.7f); // 半透明蓝色
        clothMaterial.SetFloat("_Mode", 3); // 设置为透明模式
        clothMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        clothMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        clothMaterial.EnableKeyword("_ALPHABLEND_ON");
        clothMaterial.renderQueue = 3000;
        meshRenderer.material = clothMaterial;
        
        // 创建网格
        clothMesh = new Mesh();
        meshFilter.mesh = clothMesh;
        
        // 生成顶点
        vertices = new Vector3[clothWidth * clothHeight];
        velocities = new Vector3[clothWidth * clothHeight];
        Vector2[] uvs = new Vector2[vertices.Length];
        
        float stepX = clothSize / (clothWidth - 1);
        float stepZ = clothSize / (clothHeight - 1);
        
        for (int y = 0; y < clothHeight; y++)
        {
            for (int x = 0; x < clothWidth; x++)
            {
                int index = y * clothWidth + x;
                vertices[index] = new Vector3(
                    x * stepX - clothSize / 2,
                    0,
                    y * stepZ - clothSize / 2
                );
                uvs[index] = new Vector2((float)x / (clothWidth - 1), (float)y / (clothHeight - 1));
                velocities[index] = Vector3.zero;
            }
        }
        
        // 生成三角形
        triangles = new int[(clothWidth - 1) * (clothHeight - 1) * 6];
        int triIndex = 0;
        
        for (int y = 0; y < clothHeight - 1; y++)
        {
            for (int x = 0; x < clothWidth - 1; x++)
            {
                int topLeft = y * clothWidth + x;
                int topRight = topLeft + 1;
                int bottomLeft = topLeft + clothWidth;
                int bottomRight = bottomLeft + 1;
                
                // 第一个三角形
                triangles[triIndex++] = topLeft;
                triangles[triIndex++] = bottomLeft;
                triangles[triIndex++] = topRight;
                
                // 第二个三角形
                triangles[triIndex++] = topRight;
                triangles[triIndex++] = bottomLeft;
                triangles[triIndex++] = bottomRight;
            }
        }
        
        // 应用到网格
        clothMesh.vertices = vertices;
        clothMesh.triangles = triangles;
        clothMesh.uv = uvs;
        clothMesh.RecalculateNormals();
    }
    
    void CreateSprings()
    {
        springs = new List<Spring>();
        
        // 结构弹簧（相邻顶点）
        for (int y = 0; y < clothHeight; y++)
        {
            for (int x = 0; x < clothWidth; x++)
            {
                int current = y * clothWidth + x;
                
                // 右边
                if (x < clothWidth - 1)
                {
                    int right = current + 1;
                    float dist = Vector3.Distance(vertices[current], vertices[right]);
                    springs.Add(new Spring(current, right, dist));
                }
                
                // 下边
                if (y < clothHeight - 1)
                {
                    int down = current + clothWidth;
                    float dist = Vector3.Distance(vertices[current], vertices[down]);
                    springs.Add(new Spring(current, down, dist));
                }
            }
        }
        
        // 剪切弹簧（对角线）
        for (int y = 0; y < clothHeight - 1; y++)
        {
            for (int x = 0; x < clothWidth - 1; x++)
            {
                int current = y * clothWidth + x;
                
                // 右下
                int rightDown = current + clothWidth + 1;
                float dist1 = Vector3.Distance(vertices[current], vertices[rightDown]);
                springs.Add(new Spring(current, rightDown, dist1));
                
                // 左下
                if (x > 0)
                {
                    int leftDown = current + clothWidth - 1;
                    float dist2 = Vector3.Distance(vertices[current + 1], vertices[leftDown]);
                    springs.Add(new Spring(current + 1, leftDown, dist2));
                }
            }
        }
    }
    
    void FixedUpdate()
    {
        // 获取立方体的速度
        Vector3[] cubeVelocities = new Vector3[cubes.Length];
        for (int i = 0; i < cubes.Length; i++)
        {
            cubeVelocities[i] = (cubes[i].transform.position - lastCubePositions[i]) / Time.fixedDeltaTime;
            lastCubePositions[i] = cubes[i].transform.position;
        }
        
        // 重置力
        Vector3[] forces = new Vector3[vertices.Length];
        
        // 应用重力
        for (int i = 0; i < vertices.Length; i++)
        {
            forces[i] = gravity * mass;
        }
        
        // 计算弹簧力
        foreach (var spring in springs)
        {
            Vector3 posA = clothObject.transform.TransformPoint(vertices[spring.pointA]);
            Vector3 posB = clothObject.transform.TransformPoint(vertices[spring.pointB]);
            
            Vector3 delta = posB - posA;
            float currentLength = delta.magnitude;
            
            if (currentLength > 0)
            {
                Vector3 direction = delta.normalized;
                
                // 胡克定律
                float forceMagnitude = springStiffness * (currentLength - spring.restLength);
                
                // 阻尼
                Vector3 relativeVelocity = velocities[spring.pointB] - velocities[spring.pointA];
                float dampingForce = dampingFactor * Vector3.Dot(relativeVelocity, direction);
                
                Vector3 springForce = direction * (forceMagnitude + dampingForce);
                
                forces[spring.pointA] += springForce;
                forces[spring.pointB] -= springForce;
            }
        }
        
        // 立方体对布料的影响
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 worldPos = clothObject.transform.TransformPoint(vertices[i]);
            
            for (int j = 0; j < cubes.Length; j++)
            {
                Vector3 cubePos = cubes[j].transform.position;
                float distance = Vector3.Distance(worldPos, cubePos);
                
                if (distance < influenceRadius)
                {
                    // 推开布料顶点
                    Vector3 pushDirection = (worldPos - cubePos).normalized;
                    float pushForce = influenceStrength * (1f - distance / influenceRadius);
                    forces[i] += pushDirection * pushForce;
                    
                    // 传递立方体的速度
                    velocities[i] += cubeVelocities[j] * 0.1f * (1f - distance / influenceRadius);
                }
            }
        }
        
        // 更新顶点位置
        for (int i = 0; i < vertices.Length; i++)
        {
            // 欧拉积分
            velocities[i] += forces[i] / mass * Time.fixedDeltaTime;
            velocities[i] *= 0.98f; // 速度衰减
            
            Vector3 worldPos = clothObject.transform.TransformPoint(vertices[i]);
            worldPos += velocities[i] * Time.fixedDeltaTime;
            vertices[i] = clothObject.transform.InverseTransformPoint(worldPos);
        }
        
        // 更新网格
        clothMesh.vertices = vertices;
        clothMesh.RecalculateNormals();
        clothMesh.RecalculateBounds();
    }
    
    void OnDrawGizmosSelected()
    {
        if (cubes == null) return;
        
        // 显示立方体的影响范围
        Gizmos.color = new Color(1, 1, 0, 0.3f);
        foreach (var cube in cubes)
        {
            if (cube != null)
            {
                Gizmos.DrawWireSphere(cube.transform.position, influenceRadius);
            }
        }
    }
}