using Casms.Scenegraphbus;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

namespace Casms.ConsensusBasedNetworking
{
    /// <summary>
    /// Counterpart of PositionBasedSolver that exchanges the actual state estimate messages between the nodes.
    /// This is separate from the solver to allow different types of estimate to be exchanged: for example,
    /// estimates with different predictors.
    /// </summary>
    public class ConsensusBasedConstraintsHandler : MonoBehaviour, IUpdateMessageHandler
    {
        private SharedObject node;
        private ConsensusBasedSolver solver;
        private Transform world;
        private TimeManager time;
        private ConsensusBasedSettings settings;

        public float remoteInfluence = 1f; // the influence this constraint has on remote/other nodes
        public float falloff = 0f;

        public bool active = true; // enables networked constraints

        // Filter options

        public double timeThreshold = 0f;

        /// <summary>
        /// Holds the constraints created by any remote nodes.
        /// </summary>
        public Dictionary<long, StateConstraint> constraints;

        private float startingInfluence;

        public void ResetInfluence()
        {
            remoteInfluence = startingInfluence;
        }

        void Awake()
        {
            solver = GetComponent<ConsensusBasedSolver>();
            node = GetComponent<Casms.Scenegraphbus.SharedObject>();
            world = GetComponentInParent<SceneGraphBusNode>().transform;
            time = GetComponentInParent<TimeManager>();
            settings = GetComponentInParent<ConsensusBasedSettings>();
            startingInfluence = remoteInfluence;
        }

        private void Start()
        {
            constraints = new Dictionary<long, StateConstraint>();
        }

        private float previousFrameTime;

        private void Update()
        {
            if(!active)
            {
                foreach (var constraint in constraints.Values)
                {
                    constraint.influence = 0;
                }
            }

            if((Time.time - previousFrameTime) >= settings.transmissionPeriod)   // send updates at 60 Hz, or the graphics frame rate, whichever is lower
            {
                previousFrameTime = Time.time;
                SendState();  
            }
        }

        /// <summary>
        /// Clamps to zero the influence of any constraints (now or future) with a generated timestamp older than timesthreshold.
        /// </summary>
        public void FilterConstraints(double time)
        {
            this.timeThreshold = time;
            foreach (var constraint in constraints.Values)
            {
                if(constraint.generatedTimestamp < time)
                {
                    constraint.influence = 0f;
                }
            }
        }

        public void ProcessMessage(UpdateEntity msg, long from, long msg_id)
        {
            //Debug.Log($"[CBN-RECV1]");
            if (msg.KineState != null)
            {
                // Debug.Log($"[CBN-RECV] from={from} to={node.ID} influence={msg.KineState.Influence} pos={Conversions.SceneGraphBus2Unity(msg.KineState.Position)} t={Time.frameCount}");

                if (!constraints.ContainsKey(from))
                {
                    var c = new StateConstraint();
                    solver.constraints.Add(c);
                    constraints[from] = c;
                }

                var constraint = constraints[from];
                constraint.targetPosition = Conversions.SceneGraphBus2Unity(msg.KineState.Position);
                constraint.position = Conversions.SceneGraphBus2Unity(msg.KineState.Position);
                constraint.rotation = Conversions.SceneGraphBus2Unity(msg.KineState.Orientation);
                constraint.velocity = Conversions.SceneGraphBus2Unity(msg.KineState.Velocity);
                constraint.angularVelocity = Conversions.SceneGraphBus2Unity(msg.KineState.AngleRates);
                constraint.influence = msg.KineState.Influence;
                constraint.timestamp = msg.KineState.Timestamp.TimeUs;
                constraint.generatedTimestamp = constraint.timestamp;
                constraint.receivedTimestamp = time.gameTime;
                constraint.falloff = msg.KineState.InfluenceFalloff;

                if (!active) // if the whole component is disabled
                {
                    constraint.influence = 0f;
                }

                if (constraint.generatedTimestamp < timeThreshold) // if the constraint fails the timefilter
                {
                    constraint.influence = 0f;
                }
            }
        }

        public void SendState()
        {

            Profiler.BeginSample("Send Constraints");

            Casms.Scenegraphbus.Message msg = CreateKinematicMessage();
            long id = msg.MsgUpdateEntity.Id.Value;
            int bytes = msg.CalculateSize();
             if (solver == null || node == null || node.m_sgb_node == null)
                {
                    Debug.LogError($"[CBN-SEND] missing refs solver={solver} node={node} sgb={(node?node.m_sgb_node:null)}");
                    return;
                }
            //Debug.Log($"[CBN-2_SENDSTATE] id={id} bytes={bytes}");
            msg.MsgId.Value = node.m_sgb_node.GetNewMsgId();
            node.m_sgb_node.Send(msg);

            Profiler.EndSample();
        }

        private Casms.Scenegraphbus.Message CreateKinematicMessage()
        {
           
            Casms.Scenegraphbus.Message msg = new Casms.Scenegraphbus.Message();
            msg.ValidAt = new Timestamp();
            msg.ValidAt.TimeUs = SGBTimeStamp.GenerateTimestamp();
            msg.MsgId = new Casms.Scenegraphbus.Identifier();
            msg.MsgId.Value = 0;  // FIXME: Add global counter somehow

            msg.Type = Casms.Scenegraphbus.Message.Types.MESSAGETYPE.UpdateEntity;           
            msg.MsgUpdateEntity = new Casms.Scenegraphbus.UpdateEntity();
            msg.MsgUpdateEntity.Id = new Casms.Scenegraphbus.Identifier();
            msg.MsgUpdateEntity.Id.Value = node.ID;
            msg.MsgUpdateEntity.KineState = new Casms.Scenegraphbus.Kinematic();
            msg.MsgUpdateEntity.KineState.Position = Casms.Scenegraphbus.Conversions.Unity2SceneGraphBus(solver.dynamicstate.localposition);
            msg.MsgUpdateEntity.KineState.Orientation = Casms.Scenegraphbus.Conversions.Unity2SceneGraphBus(solver.dynamicstate.localrotation);
            msg.MsgUpdateEntity.KineState.Velocity = Casms.Scenegraphbus.Conversions.Unity2SceneGraphBus(solver.dynamicstate.localvelocity);
            msg.MsgUpdateEntity.KineState.AngleRates = Casms.Scenegraphbus.Conversions.Unity2SceneGraphBus(solver.dynamicstate.angularvelocity);
            msg.MsgUpdateEntity.KineState.Influence = remoteInfluence;
            msg.MsgUpdateEntity.KineState.InfluenceFalloff = falloff;
            msg.MsgUpdateEntity.KineState.Timestamp = new Casms.Scenegraphbus.Timestamp();
            msg.MsgUpdateEntity.KineState.Timestamp.TimeUs = solver.dynamicstate.time;

            return msg;
        }
    }
}