namespace Casms.ConsensusBasedNetworking
{
    using System.Collections.Generic;
    using UnityEngine;

    public class AverageSolverStrategy : ISolverStrategy
    {
        public void Solve(
            ref Vector3 pos, ref Quaternion rot,
            ref Vector3 vel, ref Vector3 angVel,
            List<StateConstraint> constraints,
            float dt, ConsensusBasedSettings settings)
        {
            // —— 1. 更新每个约束（预测/衰减已在 Evaluate 里完成）——
            float W = 0f;
            Vector3 p = Vector3.zero, v = Vector3.zero, w = Vector3.zero;
            Quaternion avgRot = rot;

            foreach (var C in constraints)
            {
                W += C.influence;
                p += C.position * C.influence;
                v += C.velocity * C.influence;
                w += C.angularVelocity * C.influence;
            }
            if (W < 1e-5f) return;   // 没约束

            // 2. 线性平均
            pos = p / W;
            vel = v / W;
            angVel = w / W;

            // 3. 旋转平均 (最简：直接第一约束，或保留原 EVD/Geometric)
            avgRot = constraints[0].rotation;
            rot = avgRot;
        }
    }
}