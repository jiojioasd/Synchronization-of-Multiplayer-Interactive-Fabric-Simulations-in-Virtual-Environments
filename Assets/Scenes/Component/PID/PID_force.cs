using System;
using UnityEngine;
using Ubiq.Networking;
using Ubiq.Messaging;

public class PID_force : MonoBehaviour
{
    [HideInInspector] public Vector3 syncedPosition;
    [HideInInspector] public Vector3 syncedForce;
    
    [Header("PID Parameters")]
    [SerializeField] private float kp = 10.0f;
    [SerializeField] private float ki = 0.5f;
    [SerializeField] private float kd = 1.0f;
    
    [Header("Anti-Windup Settings")]
    [SerializeField] private bool enableAntiWindup = true;
    [SerializeField] private float integralClamp = 10.0f;
    [SerializeField] private float errorThreshold = 0.1f;
    
    [Header("Force Application")]
    [SerializeField] private float forceMultiplier = 1.0f;
    [SerializeField] private float maxForce = 50.0f;
    
    private Vector3 integral = Vector3.zero;
    private Vector3 lastError = Vector3.zero;
    private Vector3 currentError;
    private Vector3 integralTerm;
    private Vector3 derivativeTerm;
    private Vector3 pidOutput;
    private float deltaTime;
    private float timeSinceLastBroadcast;
    private float lastReceiveTimestamp;    // ← 新增：上一次接收的时间戳
    private bool isMoving = false; 

    // Simulation of receiving information, now with timestamp
    public void ReceiveLocalPosition(Vector3 p, Vector3 f, bool m, float timestamp)
    {
        // 记录网络同步信息
        syncedPosition = p;
        syncedForce    = f;  
        isMoving       = m;
        
        // 计算两次接收之间的时间差
        if (lastReceiveTimestamp > 0f)
        {
            timeSinceLastBroadcast = timestamp - lastReceiveTimestamp;
        }
        else
        {
            timeSinceLastBroadcast = Time.deltaTime;
        }
        lastReceiveTimestamp = timestamp;
        
        //Debug.Log($"[PID_force] Received @ {timestamp:F3}s, Δt = {timeSinceLastBroadcast:F3}s");
    }
    
    private void Start()
    {
        transform.localPosition = syncedPosition;
        lastError              = syncedPosition - transform.localPosition;
        deltaTime              = Time.deltaTime;
        timeSinceLastBroadcast = 0f;
        lastReceiveTimestamp   = 0f;
    }
    
    private void Update()
    {
        // 如果你想用接收间隔作为 PID 计算的 deltaTime，可改成：
        // deltaTime = Mathf.Max(timeSinceLastBroadcast, 0.0001f);
        deltaTime = Time.deltaTime;
        if (deltaTime <= 0f) return;
        
        ApplyPIDControl(syncedPosition);
        ApplyForceMovement();
    }
    
    private void ApplyPIDControl(Vector3 targetPosition)
    {
        Vector3 currentPosition = transform.localPosition;
        currentError = targetPosition - currentPosition;
        
        // P
        var proportionalTerm = kp * currentError;
        
        // I
        var ki_current = Ki;
        for (int i = 0; i < 3; i++)
        {
            if (ki_current[i] > 0f)
            {
                integral[i] += currentError[i] * deltaTime;
            }
            else
            {
                integral[i] *= 0.9f;
            }
        }
        if (enableAntiWindup)
        {
            integral = Vector3.ClampMagnitude(integral, integralClamp);
        }
        integralTerm = Vector3.Scale(ki_current, integral);
        
        // D
        var derivative = (currentError - lastError) / deltaTime;
        derivative = kd != 0 ? derivativeTerm / kd : Vector3.zero;
        lastError      = currentError;
        
        // 合成输出
        pidOutput = proportionalTerm + integralTerm + derivativeTerm;
        pidOutput = Vector3.ClampMagnitude(pidOutput, maxForce);
        
        // 应用
        transform.localPosition += pidOutput * deltaTime;
    }
    
    private void ApplyForceMovement()
    {
        if (syncedForce.magnitude > 0.01f)
        {
            Vector3 forceMovement = syncedForce * forceMultiplier * deltaTime;
            transform.localPosition += forceMovement;
        }
    }
    
    private Vector3 Ki
    {
        get
        {
            Vector3 ki_vector = Vector3.zero;
            for (int i = 0; i < 3; i++)
            {
                var e = (i == 0 ? currentError.x : i == 1 ? currentError.y : currentError.z);
                ki_vector[i] = Mathf.Abs(e) <= errorThreshold ? ki : 0f;
            }
            return ki_vector;
        }
    }
    
    private void OnDisable() => ResetPID();
    private void OnEnable()  => ResetPID();
    
    public void ResetPID()
    {
        integral       = Vector3.zero;
        lastError      = Vector3.zero;
        currentError   = Vector3.zero;
        integralTerm   = Vector3.zero;
        derivativeTerm = Vector3.zero;
        pidOutput      = Vector3.zero;
    }
    
    public void SetPIDParameters(float newKp, float newKi, float newKd)
    {
        kp = newKp; ki = newKi; kd = newKd;
    }
    
    public void SetErrorThreshold(float threshold) => errorThreshold = threshold;
    
    public void SetForceParameters(float multiplier, float maxForceValue)
    {
        forceMultiplier = multiplier;
        maxForce        = maxForceValue;
    }
    
    public Vector3 GetCurrentError()  => currentError;
    public Vector3 GetPIDOutput()     => pidOutput;
    public Vector3 GetCurrentForce()  => syncedForce;
}