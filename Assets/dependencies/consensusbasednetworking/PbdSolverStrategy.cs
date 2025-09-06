using System.Collections.Generic;
using UnityEngine;

namespace Casms.ConsensusBasedNetworking
{
    /// <summary>XPBD 单粒子位姿约束（位置 + 速度阻尼）。</summary>
    public class PbdSolverStrategy : ISolverStrategy
    {
        public int   iterations   = 8;    // 迭代次数
        public float damping      = 0.2f; // 0=无阻尼, 0.2≈临界
        private Vector3 prevPred;         // 上一次预测位置
        private bool firstFrame = true;

        public void Solve(
            ref Vector3 pos, ref Quaternion rot,
            ref Vector3 vel, ref Vector3 angVel,
            List<StateConstraint> constraints,
            float dt, ConsensusBasedSettings _)
        {
            // 1. XPBD 预测
            Vector3 pPred = pos + vel * dt;

            // 2. 约束迭代
            for (int it = 0; it < iterations; it++)
            {
                foreach (var C in constraints)
                {
                    if (C.influence <= 0f)         continue;   // 无效
                    
                    Vector3 n  = pPred - C.targetPosition;
                    float   Cval = n.magnitude;
                    if (Cval < 1e-6f)              continue;

                    n /= Cval;                                  // ∇C
                    float w = 1.0f;                             // 质量=1
                    float α = C.compliance / (dt * dt);         // XPBD α = compliance/Δt²

                    // Δλ = -(C + α λ) / (w + α)
                    float deltaLambda = (-(Cval + α * C.lambdaPos)) / (w + α);
                    C.lambdaPos += deltaLambda;                 // 累积 λ

                    // 位置校正
                    pPred += w * deltaLambda * n;
                }
            }

            // 3. 更新速度（XPBD 推荐临界阻尼）
            Vector3 vNew;
            if (firstFrame)
            {
                vNew       = Vector3.zero;
                firstFrame = false;
            }
            else
            {
                vNew = (pPred - prevPred) / dt;
            }
            prevPred = pPred;

            // 阻尼（BaseGameDev 2020: v ← (1-β) v + β v\*)
            vNew = Vector3.Lerp(vNew, Vector3.zero, damping);

            // 4. 写回（旋转保持原解算，必要可做同样 XPBD 约束）
            pos = pPred;
            vel = vNew;
        }
    }
}