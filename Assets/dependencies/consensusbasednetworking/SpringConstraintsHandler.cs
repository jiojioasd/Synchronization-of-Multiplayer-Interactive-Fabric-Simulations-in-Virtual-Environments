using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Casms.Scenegraphbus;

namespace Casms.ConsensusBasedNetworking
{
    /// <summary>
    /// Creates and Updates SpringJoints to implement SGB Spring Constraints. This node transmits local SpringJoint 
    /// properties as SpringConstraint messages, according to the PositionBasedSettings update rate. It also 
    /// creates local SpringJoint instances to implement received SpringConstraint messages. 
    /// Unlike PositionConstraints, this Component does not use a seperate solver component; constraints are 
    /// evaluated locally. The Component must however still be placed below a SceneGraphBusNode.
    /// </summary>
    public class SpringConstraintsHandler : MonoBehaviour, IUpdateMessageHandler
    {
        /// <summary>
        /// If true, remote springs are created between the connected body and the world origin, instead of between
        /// the connected body and this SharedObject's counterpart.
        /// If true, this component does not need to be attached to a SharedObject, but it does still require an
        /// SGB node above it in the hierarchy.
        /// </summary>
        public bool worldConstraint;

        private Dictionary<long, SpringConstraint> constraints;
        private Dictionary<long, SpringJoint> constraintsprings;
        private List<SpringJoint> remotesprings;

        [DrawIfNotInHierarchy(typeof(SceneGraphBusNode))]
        public SceneGraphBusNode node;

        private new Rigidbody rigidbody;
        private SharedObject sharedobject;
        private ConsensusBasedSettings settings;

        private void Awake()
        {
            rigidbody = GetComponent<Rigidbody>();
            var parentnode = GetComponentInParent<SceneGraphBusNode>();
            if(parentnode != null)
            {
                node = parentnode;
            }
            sharedobject = GetComponent<Casms.Scenegraphbus.SharedObject>();
            if(sharedobject == null)
            {
                worldConstraint = true;
            }
            constraints = new Dictionary<long, SpringConstraint>();
            constraintsprings = new Dictionary<long, SpringJoint>();
            remotesprings = new List<SpringJoint>();
            settings = node.GetComponentInParent<ConsensusBasedSettings>();
        }

        public void ProcessMessage(UpdateEntity msg, long from, long msg_id)
        {
            if(msg.SpringConstraint != null)
            {
                if (!constraints.ContainsKey(msg.SpringConstraint.ConstraintId.Value))
                {
                    constraints.Add(msg.SpringConstraint.ConstraintId.Value,
                        new SpringConstraint()
                        {
                            constraintid = msg.SpringConstraint.ConstraintId.Value
                        });
                }

                var constraint = constraints[msg.SpringConstraint.ConstraintId.Value];

                constraint.anchor = Conversions.SceneGraphBus2Unity(msg.SpringConstraint.Anchor);
                constraint.connectedBody = msg.SpringConstraint.ConnectedId.Value;
                constraint.connectedAnchor = Conversions.SceneGraphBus2Unity(msg.SpringConstraint.ConnectedAnchor);
                constraint.spring = (float)msg.SpringConstraint.Spring;
                constraint.damper = (float)msg.SpringConstraint.Damper;
            }
        }

        private void FixedUpdate()
        {
            // this function evaluates the constraints
            if (rigidbody == null)
            {
                rigidbody = gameObject.AddComponent<Rigidbody>();
                rigidbody.isKinematic = true; // if we didnt have a rb before, then its definitely not meant to be pulling this gameobject around!
            }

            foreach (var constraint in constraints.Values)
            {
                if (!constraintsprings.ContainsKey(constraint.constraintid))
                {
                    var component = gameObject.AddComponent<SpringJoint>();
                    constraintsprings.Add(constraint.constraintid, component);
                    remotesprings.Add(component);
                }

                var spring = constraintsprings[constraint.constraintid];

                spring.autoConfigureConnectedAnchor = false;
                spring.anchor = constraint.anchor;
                spring.connectedAnchor = constraint.connectedAnchor;
                var connected = node.FindEntity(constraint.connectedBody);
                if (connected != null)
                {
                    spring.connectedBody = connected.GetComponent<Rigidbody>();
                }
                else
                {
                    spring.connectedBody = null;
                }
                spring.spring = constraint.spring;
                spring.damper = constraint.damper;
            }
        }

        private float previousFrameTime;

        void Update()
        {
            if ((Time.time - previousFrameTime) >= settings.transmissionPeriod)   // send updates at 60 Hz, or the graphics frame rate, whichever is lower
            {
                previousFrameTime = Time.time;
                SendState();
            }
        }

        public void SendState()
        {
            foreach (var spring in GetComponents<SpringJoint>())
            {
                // check if this spring was created as part of a remote constraint. if so, we can ignore it.
                if (remotesprings.Contains(spring))
                {
                    continue;
                }

                var msg = CreateSpringMessage(spring);

                if(msg != null) //not all springs are valid shared constraints
                {
                    // spring is attached to a shared object and so counts as a constraint to be transmitted
                    msg.MsgId.Value = node.GetNewMsgId();   
                    node.Send(msg);
                }
            }
        }

        private Casms.Scenegraphbus.Message CreateSpringMessage(SpringJoint joint)
        {
            Casms.Scenegraphbus.Message msg = new Casms.Scenegraphbus.Message();
            msg.ValidAt = new Timestamp();
            msg.ValidAt.TimeUs = SGBTimeStamp.GenerateTimestamp();
            msg.MsgId = new Casms.Scenegraphbus.Identifier();
            msg.MsgId.Value = 0;  // FIXME: Add global counter somehow

            msg.Type = Casms.Scenegraphbus.Message.Types.MESSAGETYPE.UpdateEntity;
            msg.MsgUpdateEntity = new Casms.Scenegraphbus.UpdateEntity();
            msg.MsgUpdateEntity.Id = new Casms.Scenegraphbus.Identifier();
            if (worldConstraint)
            {
                msg.MsgUpdateEntity.Id.Value = 0; // 0 means the root of the world (the sgb node), by convention. (Note it must still have a SharedObject and appropriate handlers attached to do anything.)
            }
            else
            {
                msg.MsgUpdateEntity.Id.Value = sharedobject.ID;
            }
            msg.MsgUpdateEntity.SpringConstraint = new Casms.Scenegraphbus.SpringConstraint();
            msg.MsgUpdateEntity.SpringConstraint.ConstraintId = new Identifier();
            msg.MsgUpdateEntity.SpringConstraint.ConstraintId.Value = joint.GetInstanceID();
            if (worldConstraint)
            {
                msg.MsgUpdateEntity.SpringConstraint.Anchor = Conversions.Unity2SceneGraphBus(node.transform.InverseTransformPoint(rigidbody.transform.TransformPoint(joint.anchor)));
            }
            else
            {
                msg.MsgUpdateEntity.SpringConstraint.Anchor = Conversions.Unity2SceneGraphBus(joint.anchor);
            }
            msg.MsgUpdateEntity.SpringConstraint.ConnectedAnchor = Conversions.Unity2SceneGraphBus(joint.connectedAnchor);
            msg.MsgUpdateEntity.SpringConstraint.ConnectedId = new Identifier();
            msg.MsgUpdateEntity.SpringConstraint.ConnectedId.Value = -1;
            if (joint.connectedBody != null)
            {
                var connectedObject = joint.connectedBody.GetComponent<SharedObject>();
                if (connectedObject != null)
                {
                    msg.MsgUpdateEntity.SpringConstraint.ConnectedId.Value = connectedObject.ID;
                }
            }            
            msg.MsgUpdateEntity.SpringConstraint.Spring = joint.spring;
            msg.MsgUpdateEntity.SpringConstraint.Damper = joint.damper;

            return msg;
        }
    }
}