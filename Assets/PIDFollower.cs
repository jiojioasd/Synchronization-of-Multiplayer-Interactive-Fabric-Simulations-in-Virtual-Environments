using UnityEngine;

namespace Casms.PIDNetworking
{
    [RequireComponent(typeof(Rigidbody))]
    public class PIDFollower : MonoBehaviour
    {
        private Transform world;
        private Rigidbody rigidbody;
        private TimeManager time;

        public Vector3 targetPosition;
        private Vector3 integral;
        private Vector3 lastError;

        public float kp = 10f;
        public float ki = 0.0f;
        public float kd = 0.5f;

        private void Awake()
        {
            rigidbody = GetComponent<Rigidbody>();
            world = GetComponentInParent<Casms.Scenegraphbus.SceneGraphBusNode>().transform;
            time = GetComponentInParent<TimeManager>();
        }

        void FixedUpdate()
        {
            Vector3 current = transform.position;
            Vector3 error = targetPosition - current;
            integral += error * Time.fixedDeltaTime;
            Vector3 derivative = (error - lastError) / Time.fixedDeltaTime;
            lastError = error;

            Vector3 control = kp * error + ki * integral + kd * derivative;

            // 用 transform.position 或者刚体控制（根据是否是 kinematic）
            if (rigidbody.isKinematic)
            {
                rigidbody.MovePosition(current + control * Time.fixedDeltaTime);
            }
            else
            {
                rigidbody.linearVelocity = control; // 让它自然跟随目标
            }
        }

        public void SetTarget(Vector3 worldPosition)
        {
            targetPosition = worldPosition;
        }
    }
}