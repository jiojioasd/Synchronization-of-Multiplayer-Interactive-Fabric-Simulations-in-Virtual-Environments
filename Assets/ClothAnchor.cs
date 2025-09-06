// 文件名: ClothAnchor.cs (精简优化版)
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DisallowMultipleComponent]
[RequireComponent(typeof(XRGrabInteractable))]
public class ClothAnchor : MonoBehaviour
{
    [Header("Setup")]
    [Tooltip("将场景中包含 ClothNetworkHandler 的对象（即 FabricsObject）拖到这里")]
    public ClothNetworkHandler networkHandler;

    [Tooltip("布仿真脚本（fabrics）。若为空，会在 Start 时从 networkHandler 上获取")]
    public fabrics clothSimulation;

    [Tooltip("这个锚点在 fabrics 脚本的 anchorPoints 数组中的索引 (0-8)")]
    public int anchorIndex;
    
    // --- 运行时引用 ---
    private XRGrabInteractable _grab;
    private Transform _tr;
    private int _vertexIndexToTrack = -1;
    private bool _wasGrabbed = false;

    // --- 外部控制状态 ---
    private bool _externalGrab = false;
    private Vector3 _externalTargetPos;

    private void Awake()
    {
        _grab = GetComponent<XRGrabInteractable>();
        _tr = transform;
    }

    private void Start()
    {
        if (!clothSimulation && networkHandler)
            clothSimulation = networkHandler.GetComponent<fabrics>();

        if (!clothSimulation) { /* 错误处理 */ enabled = false; return; }

        _vertexIndexToTrack = clothSimulation.GetAnchorVertexIndex(anchorIndex);
        if (_vertexIndexToTrack < 0) { /* 错误处理 */ enabled = false; return; }
    }

    private void Update()
    {
        if (!enabled) return;

        bool xrGrabbed = _grab.isSelected;
        bool isCurrentlyGrabbed = xrGrabbed || _externalGrab;
        if (isCurrentlyGrabbed != _wasGrabbed)
        {
            clothSimulation.SetAnchorGrabState(anchorIndex, isCurrentlyGrabbed);

        }
        // 当处于任何抓取状态时，上报网络
        if (isCurrentlyGrabbed)
        {
            networkHandler?.ReportLocalGrabState(_vertexIndexToTrack, CurrentControlPosition());
        }
        // 松手时的 ClearLocalGrabState 逻辑
        else if (_wasGrabbed)
        {
            _wasGrabbed = false;

            Debug.Log("clear");
            networkHandler?.ClearLocalGrabState();
        }

        // 当被外部抓取时，强制更新自身位置
        if (_externalGrab)
        {
            _tr.position = _externalTargetPos;
        }
        _wasGrabbed = isCurrentlyGrabbed;
    }

    private void LateUpdate()
    {
        if (!clothSimulation || _vertexIndexToTrack < 0) return;

        if (!_wasGrabbed)
        {
            _tr.position = clothSimulation.GetVertexPosition(_vertexIndexToTrack);
        }
    }
    
    // --- 公共和生命周期方法（与您的版本几乎相同） ---
    public void ExternalGrabBegin(Vector3 worldPos)
    {
        _externalGrab = true;
        _externalTargetPos = worldPos;
        _tr.position = _externalTargetPos;
    }
    public void ExternalGrabMove(Vector3 worldPos)
    {
        if (!_externalGrab) return;
        _externalTargetPos = worldPos;
    }
    public void ExternalGrabEnd()
    {
        _externalGrab = false;
    }
    private Vector3 CurrentControlPosition()
    {
        return _externalGrab ? _externalTargetPos : _tr.position;
    }
    private void OnDisable()
    {
        if (_wasGrabbed)
        {
            networkHandler?.ClearLocalGrabState();
            clothSimulation?.SetAnchorGrabState(anchorIndex, false);
            _wasGrabbed = false;
            _externalGrab = false;
        }
    }
}