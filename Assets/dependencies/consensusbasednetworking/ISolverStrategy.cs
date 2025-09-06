namespace Casms.ConsensusBasedNetworking
{
    using System.Collections.Generic;
    using UnityEngine;

    public interface ISolverStrategy
    {
        /// <param name="pos">local 位置(输入/输出)</param>
        /// <param name="rot">local 旋转(输入/输出)</param>
        /// <param name="vel">local 线速度(输入/输出)</param>
        /// <param name="angVel">角速度(输入/输出)</param>
        /// <param name="constraints">约束列表</param>
        /// <param name="dt">固定步长</param>
        /// <param name="settings">全局设置</param>
        void Solve(
            ref Vector3 pos, ref Quaternion rot,
            ref Vector3 vel, ref Vector3 angVel,
            List<StateConstraint> constraints,
            float dt, ConsensusBasedSettings settings);
    }
}