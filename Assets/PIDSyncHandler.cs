using Casms.Scenegraphbus;
using System.Collections.Generic;
using UnityEngine;

namespace Casms.ConsensusBasedNetworking
{
    /// <summary>
    /// 用于节点间通过 PID 控制进行位置状态同步的处理器。
    /// 模拟真实控制系统中对目标状态的跟踪。
    /// </summary>
    public class PIDBasedConstraintsHandler : MonoBehaviour, IUpdateMessageHandler
    {
        private SharedObject node;
        private Transform world;
        private TimeManager time;

        public float Kp = 1.0f;
        public float Ki = 0.0f;
        public float Kd = 0.1f;

        private UnityEngine.Vector3 integral;
        private UnityEngine.Vector3 previousError;
        private UnityEngine.Vector3 currentVelocity;

        private UnityEngine.Vector3 targetPositionLocal;  // 本地坐标系下的目标位置
        private bool hasTarget = false;

        void Awake()
        {
            node = GetComponent<SharedObject>();
            world = GetComponentInParent<SceneGraphBusNode>().transform;
            time = GetComponentInParent<TimeManager>();
        }

        private void Update()
        {
            if (!hasTarget)
                return;

            float dt = Time.deltaTime;

            // 当前本地坐标（与目标在同一空间）
            UnityEngine.Vector3 currentPositionLocal = world.InverseTransformPoint(transform.position);

            // 1. 计算误差
            UnityEngine.Vector3 error = targetPositionLocal - currentPositionLocal;

            // 2. PID 三项
            integral += error * dt;
            UnityEngine.Vector3 derivative = (error - previousError) / dt;
            previousError = error;

            // 3. PID 输出控制量
            UnityEngine.Vector3 control = Kp * error + Ki * integral + Kd * derivative;
            currentVelocity = control;

            // 4. 应用控制量并转换为世界空间位置
            UnityEngine.Vector3 newPositionLocal = currentPositionLocal + control * dt;
            transform.position = world.TransformPoint(newPositionLocal);
        }

        public void ProcessMessage(UpdateEntity msg, long from, long msg_id)
        {
            if (msg.KineState != null)
            {
                // 设置目标位置（仍然是 local 坐标系）
                targetPositionLocal = Conversions.SceneGraphBus2Unity(msg.KineState.Position);
                hasTarget = true;
            }
        }

        public void SendState()
        {
            var msg = new Casms.Scenegraphbus.Message
            {
                ValidAt = new Timestamp { TimeUs = SGBTimeStamp.GenerateTimestamp() },
                MsgId = new Identifier { Value = node.m_sgb_node.GetNewMsgId() },
                Type = Message.Types.MESSAGETYPE.UpdateEntity,
                MsgUpdateEntity = new UpdateEntity
                {
                    Id = new Identifier { Value = node.ID },
                    KineState = new Kinematic
                    {
                        Position = Conversions.Unity2SceneGraphBus(world.InverseTransformPoint(transform.position)),
                        Velocity = Conversions.Unity2SceneGraphBus(currentVelocity),
                        Orientation = Conversions.Unity2SceneGraphBus(transform.localRotation), // 你也可以用 world.InverseTransformRotation() 自定义
                        Timestamp = new Timestamp { TimeUs = time.gameTime },
                        Influence = 1f,
                        InfluenceFalloff = 0f
                    }
                }
            };

            node.m_sgb_node.Send(msg);
        }
    }
}