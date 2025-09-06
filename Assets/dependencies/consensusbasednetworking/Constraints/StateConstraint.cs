using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Casms.ConsensusBasedNetworking
{
    /// <summary>
    /// Describes the state as expressed by PositionBasedSolver. This may be subclassed, e.g. to implement prediction schemes. 
    /// Evaluate is always called before the estimate is used.
    /// </summary>
    public class StateConstraint
    {
        /// <summary>
        /// The position at the current wall-clock time. This may be updated by calling Evaluate.
        /// </summary>
        public Vector3 position;

        public Vector3 velocity;
       public Vector3 targetPosition;   // 来自远端节点的位置
        public float   compliance  = 0f; // XPBD: 0=刚性；>0 越软
        internal float lambdaPos   = 0f; // XPBD 累积 λ


        /// <summary>
        /// The orientation at the current wall-clock time. This may be updated by calling Evaluate.
        /// </summary>
        public Quaternion rotation;

        public Vector3 angularVelocity;

        /// <summary>
        /// Approximates the information that this estimate holds, relative to an unperturned simulation.
        /// </summary>
        public float influence;

        /// <summary>
        /// Influence decrease velocity (with respect to time in seconds)
        /// </summary>
        public float falloff;

        /// <summary>
        /// The Time in seconds at which this constraint was last updated.
        /// </summary>
        public long timestamp;

        /// <summary>
        /// The Time in seconds at which this constraint was last received.
        /// </summary>
        public long receivedTimestamp;

        /// <summary>
        /// The Time in seconds at which this constraint was generated.
        /// </summary>
        public long generatedTimestamp;

        /// <summary>
        /// Update the current estimate to predict the state at time
        /// </summary>
        public void Evaluate(long time, bool flagPosition, bool flagInfluence)
        {
            var dt_us = time - timestamp;
            if(dt_us == 0)
            {
                return;
            }
            var dt = dt_us / 1e6f;
            if (flagPosition)
            {
                position = position + velocity * dt;
            }
            if(flagInfluence)
            {
                influence = Mathf.Max(0f, influence - falloff * dt);
            }
            timestamp = time;
        }
    }
}