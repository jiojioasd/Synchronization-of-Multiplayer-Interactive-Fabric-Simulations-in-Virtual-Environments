using UnityEngine;
using Ubiq.Messaging;

public class Local : MonoBehaviour
{
    [SerializeField] private float minX, maxX;
    [SerializeField] private float minY, maxY;
    [SerializeField] private float minZ, maxZ;
    
    [Header("Force Settings")]
    [SerializeField] private float minForceX = -2f, maxForceX = 2f;
    [SerializeField] private float minForceY = -2f, maxForceY = 2f;
    [SerializeField] private float minForceZ = -2f, maxForceZ = 2f;
    [SerializeField] private float forceSpeed = 1f; // 力的速度倍数
    public PIDLocation follower;  
    public PID_force follower_force;
    
    private Vector3 currentForce = Vector3.zero;
    private bool isMoving = false; 

    private struct Message
    {
        public Vector3 position;
        public Message(Vector3 p) { position = p; }
    }

    private void Start()
    {
        follower.ReceiveLocalPosition(transform.localPosition);
        follower_force.ReceiveLocalPosition(transform.localPosition, currentForce, isMoving, Time.time);
    }

    private void Update()
    {
        // 处理鼠标点击
        if (Input.GetMouseButtonDown(0))
        {
            // 随机新位置（保持原有逻辑）
            var cur = transform.localPosition;
            float x = Mathf.Clamp(cur.x + Random.Range(minX, maxX), minX, maxX);
            float y = Mathf.Clamp(cur.y + Random.Range(minY, maxY), minY, maxY);
            float z = Mathf.Clamp(cur.z + Random.Range(minZ, maxZ), minZ, maxZ);
            var nxt = new Vector3(x, y, z);

            transform.localPosition = nxt;

            // 生成随机力
            GenerateRandomForce();
            isMoving = true;
            follower.ReceiveLocalPosition(nxt);
            follower_force.ReceiveLocalPosition(nxt, currentForce, isMoving, Time.time);
        }

        // 如果正在运动，应用当前力
        if (isMoving)
        {
            ApplyForceMovement();
        }
    }

    private void GenerateRandomForce()
    {
        // 生成随机力向量
        float forceX = Random.Range(minForceX, maxForceX);
        float forceY = Random.Range(minForceY, maxForceY);
        float forceZ = Random.Range(minForceZ, maxForceZ);
        
        currentForce = new Vector3(forceX, forceY, forceZ);

        follower_force.ReceiveLocalPosition(transform.localPosition, currentForce, isMoving, Time.time);
        
        Debug.Log($"Generated random force: {currentForce}");
    }

    private void ApplyForceMovement()
    {
        Vector3 movement = currentForce * forceSpeed * Time.deltaTime;
        Vector3 newPosition = transform.localPosition + movement;

        // 检查边界限制
        newPosition.x = Mathf.Clamp(newPosition.x, minX, maxX);
        newPosition.y = Mathf.Clamp(newPosition.y, minY, maxY);
        newPosition.z = Mathf.Clamp(newPosition.z, minZ, maxZ);

        // 如果碰到边界，停止在该方向的运动
        if (newPosition.x <= minX || newPosition.x >= maxX)
        {
            currentForce.x = 0;

        }
        if (newPosition.y <= minY || newPosition.y >= maxY)
        {
            currentForce.y = 0;

        }
        if (newPosition.z <= minZ || newPosition.z >= maxZ)
        {
            currentForce.z = 0;

        }

        // 应用新位置
        transform.localPosition = newPosition;


        if (currentForce.magnitude < 0.01f)
        {
            isMoving = false;
        }
        follower.ReceiveLocalPosition(newPosition);
        follower_force.ReceiveLocalPosition(newPosition, currentForce, isMoving, Time.time);
        
    }

    public void ProcessMessage(ReferenceCountedSceneGraphMessage message)
    {
        // 本地对象不需要处理接收到的消息
    }
}