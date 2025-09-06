using System.Collections.Generic;
using UnityEngine;

namespace Casms.ConsensusBasedNetworking
{
    [RequireComponent(typeof(Rigidbody), typeof(ConsensusBasedSolver))]
    public class SolverContext : MonoBehaviour
    {
        public enum Mode { Average, PBD }
        [Header("Switch Solver")]
        public Mode solverMode = Mode.Average;

        // 若用 PBD，可在 Inspector 微调
        [Header("PBD Params")]
        public int   pbdIterations = 8;
        public float pbdDamping    = 0.2f;   // ← 原 pbdRelaxation 改名

        private ISolverStrategy strategy;
        private ConsensusBasedSolver baseSolver;
        private Rigidbody rb;
        private Transform world;

        void Awake()
        {
            rb         = GetComponent<Rigidbody>();
            baseSolver = GetComponent<ConsensusBasedSolver>();   // 仅用它的 constraints & UpdateDynamics
            world      = GetComponentInParent<Casms.Scenegraphbus.SceneGraphBusNode>().transform;
        }

        void Start()
        {
            strategy = (solverMode == Mode.PBD)
           ? new PbdSolverStrategy(){ iterations = pbdIterations,
                                      damping    = pbdDamping }
           : new AverageSolverStrategy() as ISolverStrategy;
        }

        void FixedUpdate()
        {

            // —— 采样 local 状态 ——
            Vector3  p  = world.InverseTransformPoint(rb.position);
            Quaternion q= Quaternion.Inverse(world.rotation) * rb.rotation;
            Vector3  v  = world.InverseTransformVector(rb.linearVelocity);
            Vector3  w  = rb.angularVelocity;

            // —— 求解 ——
            var workList = new List<StateConstraint>(baseSolver.constraints);
            workList.Remove(baseSolver.localstate);          // ★ 跳过自约束
            strategy.Solve(ref p, ref q, ref v, ref w,
                        workList,
                        Time.fixedDeltaTime,
                        GetComponentInParent<ConsensusBasedSettings>());
            // —— 回写刚体 ——
            rb.MovePosition(world.TransformPoint(p));
            rb.MoveRotation(world.rotation * q);
            rb.linearVelocity        = world.TransformVector(v);
            rb.angularVelocity = w;

            // —— 更新 dynamicstate 给网络发包 ——
            baseSolver.dynamicstate.localposition   = p;
            baseSolver.dynamicstate.localrotation   = q;
            baseSolver.dynamicstate.localvelocity   = v;
            baseSolver.dynamicstate.angularvelocity = w;
        }
    }
}