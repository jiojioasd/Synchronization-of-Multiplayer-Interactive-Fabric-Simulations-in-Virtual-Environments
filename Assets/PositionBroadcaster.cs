using Casms.Scenegraphbus;
using UnityEngine;

namespace Casms.ConsensusBasedNetworking
{
    /// <summary>
    /// 仅负责周期性将当前物体的位姿广播到 SceneGraphBus。
    /// 不接收其它节点数据，也不参与约束求解。
    /// </summary>
    [RequireComponent(typeof(SharedObject))]
    public class PositionBroadcaster : MonoBehaviour
    {
        // === 广播参数 ===
        [Tooltip("发送频率（秒/次）。若场景中存在 ConsensusBasedSettings，则以其中的 transmissionPeriod 为准。")]
        public float transmissionPeriod = 0.0167f;     // ≈60 Hz
        public float remoteInfluence = 1f;              // 影响权重
        public float falloff = 0f;                      // 影响衰减

        // === 依赖组件 ===
        private SharedObject node;
        private Transform world;        // SceneGraphBusNode 的 transform
        private TimeManager time;

        // === 内部状态 ===
        private float lastSendTime;

        void Awake()
        {
            node  = GetComponent<SharedObject>();
            world = GetComponentInParent<SceneGraphBusNode>().transform;
            time  = GetComponentInParent<TimeManager>();

            // 如果同层级有 ConsensusBasedSettings，则沿用其中的发送周期
            var settings = GetComponentInParent<ConsensusBasedSettings>();
            if (settings != null) transmissionPeriod = settings.transmissionPeriod;
        }

        void Update()
        {
            if (Time.time - lastSendTime >= transmissionPeriod)
            {
                lastSendTime = Time.time;
                BroadcastPose();
            }
        }

        /// <summary>
        /// 采样当前位姿并通过 SceneGraphBus 发送 UpdateEntity 消息
        /// </summary>
        private void BroadcastPose()
        {
            // 1. 采样本地坐标系下的位姿
            UnityEngine.Vector3    localPos  = world.InverseTransformPoint(transform.position);
            Quaternion localRot  = Quaternion.Inverse(world.rotation) * transform.rotation;

            // 2. 构造 Kinematic 消息体
            var kine = new Kinematic
            {
                Position         = Conversions.Unity2SceneGraphBus(localPos),
                Orientation      = Conversions.Unity2SceneGraphBus(localRot),
                Velocity         = Conversions.Unity2SceneGraphBus(UnityEngine.Vector3.zero),   // 可按需计算速度
                AngleRates       = Conversions.Unity2SceneGraphBus(UnityEngine.Vector3.zero),
                Influence        = remoteInfluence,
                InfluenceFalloff = falloff,
                Timestamp        = new Timestamp { TimeUs = time != null ? time.gameTime : SGBTimeStamp.GenerateTimestamp() }
            };

            // 3. 打包 UpdateEntity 消息
            var msg = new Message
            {
                ValidAt = new Timestamp { TimeUs = SGBTimeStamp.GenerateTimestamp() },
                MsgId   = new Identifier { Value = node.m_sgb_node.GetNewMsgId() },
                Type    = Message.Types.MESSAGETYPE.UpdateEntity,
                MsgUpdateEntity = new UpdateEntity
                {
                    Id        = new Identifier { Value = node.ID },
                    KineState = kine
                }
            };

            // 4. 发送
            node.m_sgb_node.Send(msg);
        }
    }
}