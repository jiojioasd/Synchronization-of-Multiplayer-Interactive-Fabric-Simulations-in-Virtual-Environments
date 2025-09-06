
using UnityEngine; 
using Ubiq.Messaging;   

public class LocalMover : MonoBehaviour 
{     
    [SerializeField] private float minX, maxX;     
    [SerializeField] private float minY, maxY;     
    [SerializeField] private float minZ, maxZ;      
    
    public PIDLocation follower;   
    
    private struct Message     
    {         
        public Vector3 position;         
        public Message(Vector3 p) { position = p; }     
    }
    private void Start()
    {
        follower.ReceiveLocalPosition(transform.localPosition);
     }
    
    private void Update()     
    {
        if (Input.GetMouseButtonDown(0))
        {
            var cur = transform.localPosition;
            float x = Mathf.Clamp(cur.x + Random.Range(minX, maxX), minX, maxX);
            float y = Mathf.Clamp(cur.y + Random.Range(minY, maxY), minY, maxY);
            float z = Mathf.Clamp(cur.z + Random.Range(minZ, maxZ), minZ, maxZ);
            var nxt = new Vector3(x, y, z);

            transform.localPosition = nxt;
            //context.SendJson(new Message(nxt));   
            follower.ReceiveLocalPosition(nxt);
      
        }     
    }      
    
    public void ProcessMessage(ReferenceCountedSceneGraphMessage message)     
    {     
        // 本地对象不需要处理接收到的消息
    }
}