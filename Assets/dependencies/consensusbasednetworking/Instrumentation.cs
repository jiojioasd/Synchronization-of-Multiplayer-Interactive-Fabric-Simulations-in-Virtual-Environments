using UnityEngine;

namespace Casms.ConsensusBasedNetworking
{

    /// <summary>
    /// This class is used to hold callbacks to instrumentation points in the CBN code.
    /// To use this, implement the delegates and set them as the references in this class.
    /// </summary>
    public static class Instrumentation
    {
        public delegate void OnSolveDelegate(int nodeid, int instanceid, long time, Vector3 solvedposition, Quaternion solvedrotation, Vector3 solvevelocity);
        public static OnSolveDelegate OnSolve;

        public delegate void OnConstraintEvaluationDelegate(int nodeid, int instanceid, long generatedtime, long receivedtime, long evaluationtime, Vector3 position, Quaternion rotation, Vector3 velocity);
        public static OnConstraintEvaluationDelegate OnConstraintEvaluation;
    }
}
