using UnityEngine;

public class ScriptedAnchorMover : MonoBehaviour
{
    [Header("Setup")]
    [Tooltip("【新】直接将您想控制的那个锚点Cube上的 ClothAnchor 组件拖拽到这里")]
    public ClothAnchor anchorToControl; 

    [Header("Movement Settings")]
    [Tooltip("相对于锚点初始位置的移动起点")]
    public Vector3 startOffset = new Vector3(0, 0, -0.5f);

    [Tooltip("相对于锚点初始位置的移动终点")]
    public Vector3 endOffset = new Vector3(0, 0, 0.5f);

    [Tooltip("单程移动所需的时间（秒）")]
    public float moveDuration = 2.0f;

    [Tooltip("按下此按键来启动或停止移动")]
    public KeyCode activationKey = KeyCode.Space;
    
    // --- 运行时状态 ---
    private bool _isMoving = false;
    private float _timer = 0f;
    private Vector3 _startPosWorld;
    private Vector3 _endPosWorld;
    private bool _movingForward = true;

    void Start()
    {
        if (anchorToControl == null)
        {
            Debug.LogError("请在 ScriptedAnchorMover 上拖拽一个要控制的 ClothAnchor 组件！", this);
            enabled = false;
            return;
        }

        // 记录初始位置，并计算出移动的绝对世界坐标起点和终点
        Vector3 initialPosition = anchorToControl.transform.position;
        _startPosWorld = initialPosition + startOffset;
        _endPosWorld = initialPosition + endOffset;
    }

    void Update()
    {
        // 按下激活键时，切换移动状态
        if (Input.GetKeyDown(activationKey))
        {
            _isMoving = !_isMoving;

            if (_isMoving)
            {
                // --- 开始移动 ---
                Debug.Log($"开始通过脚本移动锚点 {anchorToControl.name}...", this);
                _timer = 0f;
                // [修改] 调用 ClothAnchor 的公共 API 来开始模拟抓取
                anchorToControl.ExternalGrabBegin(_startPosWorld);
            }
            else
            {
                // --- 停止移动 ---
                Debug.Log($"停止通过脚本移动锚点 {anchorToControl.name}，物理模拟将接管。", this);
                // [修改] 调用 ClothAnchor 的公共 API 来结束模拟抓取
                anchorToControl.ExternalGrabEnd();
            }
        }

        // 如果处于移动状态，则更新锚点位置
        if (_isMoving)
        {
            _timer += Time.deltaTime;

            Vector3 source = _movingForward ? _startPosWorld : _endPosWorld;
            Vector3 destination = _movingForward ? _endPosWorld : _startPosWorld;

            // 使用 Lerp 进行平滑插值
            float t = Mathf.Clamp01(_timer / moveDuration);
            Vector3 newPosition = Vector3.Lerp(source, destination, t);
            
            // [修改] 调用 ClothAnchor 的公共 API 来移动锚点
            anchorToControl.ExternalGrabMove(newPosition);

            // 到达终点后，重置计时器并反转方向
            if (_timer >= moveDuration)
            {
                _timer = 0f;
                _movingForward = !_movingForward;
            }
        }
    }
}