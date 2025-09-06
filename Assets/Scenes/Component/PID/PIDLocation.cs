using UnityEngine;

/// <summary>
/// 位置跟随 PID —— 精简/修正版
/// </summary>
public class PIDLocation : MonoBehaviour
{
    [HideInInspector] public Vector3 syncedPosition;

    /* ─── PID 参量 ─── */
    [Header("PID")]
    [SerializeField] private float kp = 8f;
    [SerializeField] private float ki = 2f;
    [SerializeField] private float kd = 0.6f;

    /* ─── 抗积分饱和 & 输出限制 ─── */
    [Header("Clamp / Anti-Wind-up")]
    [SerializeField] private float integralClamp = 5f;   // 限制 ∫项，防止发散
    [SerializeField] private float maxOutput     = 25f;  // 限制 PID 输出

    /* ─── 运行时变量 ─── */
    private Vector3 integral   = Vector3.zero;
    private Vector3 lastError  = Vector3.zero;

    public void ReceiveLocalPosition(Vector3 targetPos) => syncedPosition = targetPos;

    private void Start()
    {
        transform.localPosition = syncedPosition;
        integral   = Vector3.zero;
        lastError  = Vector3.zero;
    }

    private void FixedUpdate()          // ⬅ 放到 FixedUpdate，dt 稳定
    {
        float dt = Time.fixedDeltaTime; // 固定步进
        if (dt <= 0f) return;

        ApplyPID(syncedPosition, dt);
    }

    /* ─── PID 实现 ─── */
    private void ApplyPID(Vector3 target, float dt)
    {
        Vector3 error      = target - transform.localPosition;

        // 1. 积分
        integral += error * dt;
        integral  = Vector3.ClampMagnitude(integral, integralClamp);

        // 2. 微分
        Vector3 derivative = (error - lastError) / dt;
        lastError = error;

        // 3. PID 输出并限幅
        Vector3 output = kp * error + ki * integral + kd * derivative;
        output = Vector3.ClampMagnitude(output, maxOutput);

        // 4. 应用到位置（把输出当作速度）
        transform.localPosition += output * dt;
    }

    /* ─── 调参接口（可选）─── */
    public void SetPID(float newKp,float newKi,float newKd){kp=newKp;ki=newKi;kd=newKd;}
    public void ResetPID()
    {
        integral  = Vector3.zero;
        lastError = Vector3.zero;
    }
}