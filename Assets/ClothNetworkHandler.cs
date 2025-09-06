using Casms.Scenegraphbus;
using System.Collections.Generic;
using UnityEngine;


using SGB = Casms.Scenegraphbus;
using UVec3 = UnityEngine.Vector3;

[RequireComponent(typeof(fabrics), typeof(Casms.Scenegraphbus.SharedObject))]
public class ClothNetworkHandler : MonoBehaviour, IClothMessageHandler
{
    private fabrics _cloth;
    private SGB.SharedObject _node;
    private SGB.SceneGraphBusNode _sgbNode;

    [Header("Network Settings")]
    [Tooltip("网络消息的发送频率 (Hz)")]
    public float transmissionRate = 20f;
    private float _transmissionPeriod;
    private float _lastTransmissionTime;

    // 被抓取的中心顶点/位置（世界坐标，发送前转为相对坐标）
    private int _localGrabbedVertexIndex = -1;
    private UVec3 _localGrabbedWorldPos;

    // 作为相对坐标参考系的“最近父级 SceneGraphBusNode”的 Transform
    private Transform _referenceFrame;

    // 复用的邻接缓存
    private readonly List<int> _neighborsL1 = new();
    private readonly List<int> _neighborsL2 = new();

    void Awake()
    {
        _cloth  = GetComponent<fabrics>();
        _node   = GetComponent<SGB.SharedObject>();
        _sgbNode = GetComponent<SGB.SceneGraphBusNode>();

        _referenceFrame = FindParentSgbFrame();

        _transmissionPeriod = 1f / Mathf.Max(1e-3f, transmissionRate);
        _lastTransmissionTime = -_transmissionPeriod;
    }

    void Update()
    {
        if (_localGrabbedVertexIndex != -1 && Time.time >= _lastTransmissionTime + _transmissionPeriod)
        {
            _lastTransmissionTime = Time.time;
            SendInfluenceField();
        }
    }

    // === 供 Anchor 调用 ===
    public void ReportLocalGrabState(int vertexIndex, UVec3 worldPosition)
    {
        _localGrabbedVertexIndex = vertexIndex;
        _localGrabbedWorldPos = worldPosition;
    }

    public void ClearLocalGrabState()
    {
        _localGrabbedVertexIndex = -1;
    }

    // === 发送 ===
    private void SendInfluenceField()
    {
        if (_localGrabbedVertexIndex == -1 || _node.m_sgb_node == null) return;

        var msg = CreateInfluenceFieldMessage();
        msg.MsgId.Value = _node.m_sgb_node.GetNewMsgId();
        _node.m_sgb_node.Send(msg);
    }

    private SGB.Message CreateInfluenceFieldMessage()
    {
        var msg = new SGB.Message
        {
            Type = SGB.Message.Types.MESSAGETYPE.UpdateCloth,
            MsgId = new SGB.Identifier { Value = _node.m_sgb_node.GetNewMsgId() },
        };

        var clothUpdate = new SGB.ClothStateUpdate
        {
            Id = new SGB.Identifier { Value = _node.ID },
            Timestamp = new SGB.Timestamp { TimeUs = Time.frameCount }
        };

        // a) 中心点（相对坐标）
        UVec3 centerRel = ToRelative(_localGrabbedWorldPos);
        clothUpdate.PointUpdates.Add(new SGB.KinematicPointUpdate
        {
            VertexIndex = (uint)_localGrabbedVertexIndex,
            Position = SGB.Conversions.Unity2SceneGraphBus(centerRel),
            Influence = 1.0f
        });

        // b) 一级邻居
        _neighborsL1.Clear();
        _cloth.GetVertexNeighbors(_localGrabbedVertexIndex, 1, _neighborsL1);
        foreach (int index in _neighborsL1)
        {
            if (index == _localGrabbedVertexIndex) continue;
            UVec3 rel = ToRelative(_cloth.GetVertexPosition(index));
            clothUpdate.PointUpdates.Add(new SGB.KinematicPointUpdate
            {
                VertexIndex = (uint)index,
                Position = SGB.Conversions.Unity2SceneGraphBus(rel),
                Influence = 0.7f
            });
        }

        // c) 二级邻居
        _neighborsL2.Clear();
        _cloth.GetVertexNeighbors(_localGrabbedVertexIndex, 2, _neighborsL2);
        foreach (int index in _neighborsL2)
        {
            if (_neighborsL1.Contains(index)) continue;
            UVec3 rel = ToRelative(_cloth.GetVertexPosition(index));
            clothUpdate.PointUpdates.Add(new SGB.KinematicPointUpdate
            {
                VertexIndex = (uint)index,
                Position = SGB.Conversions.Unity2SceneGraphBus(rel),
                Influence = 0.3f
            });
        }

        msg.MsgClothUpdate = clothUpdate;
        return msg;
    }

    // === 接收 ===
    public void ProcessMessage(SGB.ClothStateUpdate msg, long from, long msg_id)
    {
        if (msg == null || msg.PointUpdates.Count == 0) return;

        foreach (var update in msg.PointUpdates)
        {
            // 先把 SGB 坐标转 Unity（仍是“相对坐标”）
            UVec3 rel = SGB.Conversions.SceneGraphBus2Unity(update.Position);
            // 再转回世界坐标
            UVec3 worldPos = ToWorld(rel);

            UVec3 worldVel = UVec3.zero;
            if (update.Velocity != null)
            {
                UVec3 relVel = SGB.Conversions.SceneGraphBus2Unity(update.Velocity);
                worldVel = ToWorldVector(relVel);
            }

            _cloth.UpdateNetworkConstraint(
                (int)update.VertexIndex,
                (int)from,
                worldPos,
                worldVel,
                update.Influence
            );
        }
    }

    // === 参考系查找 ===
    private Transform FindParentSgbFrame()
    {
        Transform t = transform.parent;
        while (t != null)
        {
            if (t.GetComponent<SGB.SceneGraphBusNode>() != null)
                return t;
            t = t.parent;
        }
        return null; // 没有就用世界坐标
    }

    // === 坐标工具（全部使用 UVec3，避免歧义） ===
    private UVec3 ToRelative(UVec3 worldPos)
    {
        return _referenceFrame ? _referenceFrame.InverseTransformPoint(worldPos) : worldPos;
    }
    private UVec3 ToWorld(UVec3 relativePos)
    {
        return _referenceFrame ? _referenceFrame.TransformPoint(relativePos) : relativePos;
    }
    private UVec3 ToWorldVector(UVec3 relativeVec)
    {
        return _referenceFrame ? _referenceFrame.TransformVector(relativeVec) : relativeVec;
    }
}