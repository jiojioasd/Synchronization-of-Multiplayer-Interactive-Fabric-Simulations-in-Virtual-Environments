using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

namespace Casms.ConsensusBasedNetworking
{
    /// <summary>
    /// Computes an estimate of the objects state each frame based on current active constraints
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ConsensusBasedSolver : MonoBehaviour
    {
        private ConsensusBasedSettings settings;
        private TimeManager time;

        public float localInfluence = 1f; // the weighting/influence of the current state

        private int node_id = 0;
        private float startingInfluence;

        public event Action<ConsensusBasedSolver> OnPreSolve;
        public event Action<ConsensusBasedSolver> OnPostDynamicsUpdate;

        void Awake()
        {
            world = GetComponentInParent<Casms.Scenegraphbus.SceneGraphBusNode>().transform;
            rigidbody = GetComponent<Rigidbody>();
            constraints = new List<StateConstraint>();
            settings = GetComponentInParent<ConsensusBasedSettings>();
            time = GetComponentInParent<TimeManager>();
            startingInfluence = localInfluence;
        }

        private void Start()
        {
            node_id = GetComponentInParent<Casms.Scenegraphbus.SceneGraphBusNode>().Id;
            localstate = new StateConstraint(); // the localstate constraint describes the current position with a very weak influence. if no other constraints are present then this one is assumed
            constraints.Add(localstate);
        }

        private new Rigidbody rigidbody;
        private Transform world;

        public List<StateConstraint> constraints;
        public StateConstraint localstate;

        private Vector3 solvedposition;
        private Quaternion solvedrotation;

        public struct DynamicState
        {
            public Vector3 localposition;
            public Vector3 localvelocity;
            public Quaternion localrotation;
            public Vector3 angularvelocity;
            public long time;
        }

        public DynamicState dynamicstate;

        public void UpdateDynamics(Transform transform)
        {
            dynamicstate.localposition = world.InverseTransformPoint(transform.position);
            dynamicstate.localrotation = Quaternion.Inverse(world.rotation) * transform.rotation;
            dynamicstate.localvelocity = world.InverseTransformVector(rigidbody.linearVelocity);
            dynamicstate.angularvelocity = rigidbody.angularVelocity;
            dynamicstate.time = time.physicsTime;
        }

        public void UpdateDynamics()
        {
            UpdateDynamics(transform);
            if (OnPostDynamicsUpdate != null) OnPostDynamicsUpdate(this);
        }

        public void Update()
        {
            CorrectVelocity();  // Update may not be called every time fixed update is called and vice versa, so always try and correct velocity before using rigidbody state
            UpdateDynamics();   // // Dynamics should be updated after the physics engine steps to minimise latency. This is a cheap operation (the update isn't *sent* here) so we can call it in Update().
        }

        private void FixedUpdate()
        {
            CorrectVelocity();
            Solve();
        }

        private Vector3? dV = null;
        private Vector3 previousVelocity;
        private Vector3 impulse;

        private void CorrectVelocity()
        {
            if (dV.HasValue)
            {
                if (impulse.magnitude > 0)
                {
                    // if there has been a collision, then depending on the elasticity, some of the corrective impulse energy will have been dissipated, while
                    // some may have been redirected.

                    // Estimate the velocity that would have occured without a corrective impulse, or collisions.
                    var acceleration = Physics.gravity;
                    var expectedVelocity = previousVelocity + (acceleration * Time.fixedDeltaTime);
                    var actualVelocity = rigidbody.linearVelocity;

                    // Approximates a completely elastic collision
                    rigidbody.linearVelocity = actualVelocity.normalized * Mathf.Clamp(actualVelocity.magnitude, 0f, expectedVelocity.magnitude);

                    // todo: if another body hits this, it can add energy, so we must detect this in the collision responses (using the relative velocity term)
                }
                else
                {
                    // if there has been no collision, then all the corrective impulse energy will remain in the system, so remove it
                    rigidbody.linearVelocity -= dV.Value;
                }

                dV = null;
            }
        }

        internal void ResetInfluence()
        {
            localInfluence = startingInfluence;
        }

        private void MovePosition(Vector3 position)
        {
            var expectedPosition = rigidbody.position + (rigidbody.linearVelocity * Time.fixedDeltaTime); // expected position after the integration
            var positionDifference = position - expectedPosition;
            var correctiveImpulse = positionDifference / Time.fixedDeltaTime;
            rigidbody.linearVelocity += correctiveImpulse;
            dV = correctiveImpulse;
        }

        private void Solve()
        {
            Profiler.BeginSample("Position Based Networking Solver");

            if (OnPreSolve != null) OnPreSolve(this);

            // get the current state estimate
            // (always relative to the scenegraphbus node, which defines the world space of the networked scene)

            var position = world.InverseTransformPoint(rigidbody.position); //assume all items are parented directly to the scenegraphbusnode
            var rotation = Quaternion.Inverse(world.transform.rotation) * rigidbody.rotation;
            var velocity = world.InverseTransformVector(rigidbody.linearVelocity);
            var angularvelocity = rigidbody.angularVelocity;

            localstate.timestamp = time.physicsTime;
            localstate.position = position;
            localstate.rotation = rotation;
            localstate.velocity = velocity;
            localstate.angularVelocity = angularvelocity;
            localstate.influence = localInfluence;

            // update constraints
            foreach (var C in constraints)
            {
                C.Evaluate(time.physicsTime, settings.UsePrediction, true);
            }

            foreach (var C in constraints)
            {
                Instrumentation.OnConstraintEvaluation?.Invoke(node_id, gameObject.GetInstanceID(), C.generatedTimestamp, C.receivedTimestamp, time.gameTime, C.position, C.rotation, C.velocity);
            }

            // get the influences

            float W = 0f;    //total weight

            foreach (var C in constraints)
            {
                W += C.influence;
            }

            // compute a new state estimate based on the current state and constraints

            solvedrotation = rotation;

            switch (settings.rotationAveraging)
            {
                case RotationAveraging.EVD:
                    {
                        // use EVD to compute a weighted average of the rotations

                        var M = new MathNet.Numerics.LinearAlgebra.Single.DenseMatrix(4); // matrix for computing the average rotation

                        foreach (var C in constraints)
                        {
                            var c = C.rotation;
                            var w = C.influence;
                            var q = new MathNet.Numerics.LinearAlgebra.Single.DenseVector(4);
                            q[0] = c.x;
                            q[1] = c.y;
                            q[2] = c.z;
                            q[3] = c.w;
                            M = (MathNet.Numerics.LinearAlgebra.Single.DenseMatrix)M.Add(MathNet.Numerics.LinearAlgebra.Single.Vector.OuterProduct(q, q) * w);
                        }

                        var evd = M.Evd(MathNet.Numerics.LinearAlgebra.Symmetricity.Unknown);
                        var eigenVector = evd.EigenVectors.Column(evd.EigenValues.AbsoluteMaximumIndex());   // in math.net each column is an eigenvector (https://discuss.mathdotnet.com/t/evd-eigenvalues-ascending-eigenvectors-descending/52)
                        var mq = new Quaternion(
                                    eigenVector[0],
                                    eigenVector[1],
                                    eigenVector[2],
                                    eigenVector[3]);
                        mq.Normalize();

                        solvedrotation = mq;
                        solvedrotation.Normalize(); // force solvedrotation to become valid
                    }
                    break;
                case RotationAveraging.Geometric:
                    {
                        var Q = new Quaternion(0, 0, 0, 0);

                        foreach (var C in constraints)
                        {
                            var q = C.rotation;
                            var w = C.influence;

                            if (Vector3.Dot(new Vector3(q.x, q.y, q.z).normalized, new Vector3(rotation.x, rotation.y, rotation.z).normalized) < 0)
                            {
                                q = q.Negate();
                            }

                            Q = Q.Add(Q.Multiply(w));
                        }

                        Q = Q.Multiply(1/W);
                        solvedrotation = Q.normalized;
                    }
                    break;

            };

            // for the positions as basic per-element weighted average

            Vector3 p = Vector3.zero;
            Vector3 v = Vector3.zero;
            Vector3 theta = Vector3.zero;

            foreach (var C in constraints)
            {
                p += C.position * C.influence;
                v += C.velocity * C.influence;
                theta += C.angularVelocity * C.influence;
            }

            p /= W;
            v /= W;
            theta /= W;

            // apply the solvers results to the rigid body in a way that is consistent with the rest of the simulation (i.e. with torques and forces)

            solvedposition = p;

            if (settings.setVelocity)
            {
                if ((velocity - v).magnitude > settings.velocitySleep)
                {
                    rigidbody.linearVelocity = world.TransformVector(v) * (1f - settings.velocityDamping); // because we update the velocity each frame, we must add the drag
                }

                rigidbody.angularVelocity = theta * (1f - settings.velocityDamping);
            }

            previousVelocity = rigidbody.linearVelocity;

            if ((solvedposition - position).magnitude > settings.positionSleep)
            {
                switch (settings.updateMethod)
                {
                    case PhysXUpdateMethod.MovePosition:
                        if (rigidbody.isKinematic)  // if the rigidbody is kinematic then MovePosition will support continous collision detection along the corrective path.
                        {
                            rigidbody.MovePosition(world.TransformPoint(solvedposition));
                        }
                        else
                        {
                            transform.position = (world.TransformPoint(solvedposition)); // update the *transform* not rigidbody, so we render the solved position. Unity will sync the transforms before the next physics update.
                        }
                        break;
                    case PhysXUpdateMethod.Impulse:
                        MovePosition(world.TransformPoint(solvedposition));
                        break;
                }
            }

            if (Quaternions.Distance(solvedrotation, rotation) > (Mathf.Deg2Rad * settings.rotationSleep))
            {
                transform.rotation = world.rotation * solvedrotation; // as above render the solved position. Unity will sync the transforms before the next physics update.
            }

            impulse = Vector3.zero;

            Instrumentation.OnSolve?.Invoke(node_id, gameObject.GetInstanceID(), time.gameTime, solvedposition, solvedrotation, v);

            Profiler.EndSample();
        }

        private void OnCollisionEnter(Collision collision)
        {
            impulse += collision.impulse;
        }

        private void OnCollisionStay(Collision collision)
        {
            impulse += collision.impulse;
        }

        private void OnCollisionExit(Collision collision)
        {
            impulse += collision.impulse;
        }

        private void OnDrawGizmos()
        {
            var settings = GetComponentInParent<ConsensusBasedSettings>();

            if (settings == null)
            {
                return;
            }

            if ((int)settings.DrawGizmos < 0)
            {
                return;
            }

            var world = GetComponentInParent<Casms.Scenegraphbus.SceneGraphBusNode>().transform;

            if ((settings.DrawGizmos & DrawGizmos.Constraints) > 0)
            {
                if (constraints != null)
                {
                    foreach (var C in constraints)
                    {
                        if (C != null && C.influence > 0f)
                        {
                            Gizmos.color = Color.cyan;

                            foreach (var filter in GetComponentsInChildren<MeshFilter>())
                            {
                                Gizmos.DrawWireMesh(filter.sharedMesh,
                                            world.transform.TransformPoint(C.position),
                                world.rotation * C.rotation,
                                transform.lossyScale
                                );
                            }
                        }
                    }
                }
            }

            if ((settings.DrawGizmos & DrawGizmos.Solved) > 0)
            {
                Gizmos.color = Color.green;

                foreach (var filter in GetComponentsInChildren<MeshFilter>())
                {
                    Gizmos.DrawWireMesh(filter.sharedMesh,
                        world.transform.TransformPoint(solvedposition),
                        world.rotation * solvedrotation,
                        transform.lossyScale
                    );
                }
            }
        }
    }

}