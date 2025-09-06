using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Casms.ConsensusBasedNetworking
{
    public class SpringConstraint
    {
        /// <summary>
        /// This is the id of the constraint itself within the parent body. Individual bodies may have
        /// multiple springs attached.
        /// </summary>
        public long constraintid;

        /// <summary>
        /// The source attachment point. This is the local position of the anchor on the anchor body. 
        /// This may be the root of the world (in which case this is effectively the world position).
        /// </summary>
        public Vector3 anchor;

        /// <summary>
        /// The shared ID of the connected body.
        /// </summary>
        public long connectedBody;

        /// <summary>
        /// The destination attachment point. This is the local position of the anchor on the connected.
        /// </summary>
        public Vector3 connectedAnchor;

        /// <summary>
        /// Spring stiffness coefficient
        /// </summary>
        public float spring;

        /// <summary>
        /// Spring damper property
        /// </summary>
        public float damper;
    }
}