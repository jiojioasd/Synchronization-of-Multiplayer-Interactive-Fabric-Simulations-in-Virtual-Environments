using System;
using UnityEngine;

/// <summary>
/// 以微秒（µs）为单位维护游戏时钟、物理时钟，并可切换到系统实时时间。
/// </summary>
public class TimeManager : MonoBehaviour
{
    // 约定：long 类型时间戳均为 Windows Epoch 起的微秒数。
    public long gameTime;     // 逻辑帧/游戏时间
    public long physicsTime;  // 物理模拟时间

    private long processTime; // 局部进程计时

    [Tooltip("是否由 TimeManager 主动驱动物理模拟")]
    public bool controlPhysics = true;

    public enum TimeMode { LocalTime, SystemTime }
    public TimeMode mode = TimeMode.LocalTime;

    private void Awake()
    {
        if (controlPhysics)
        {
            Physics.autoSimulation      = false;
            Physics.autoSyncTransforms  = false;
        }
    }

    private void Start()
    {
        processTime = 0;
        UpdateGameTime();
        if (controlPhysics) physicsTime = gameTime;
    }

    private void FixedUpdate()
    {
        // 本地计时推进一个 fixedDeltaTime
        processTime += fixedDeltaTime;

        if (!controlPhysics)
            physicsTime += fixedDeltaTime;

        UpdateGameTime();

        // 由我们手动推进物理世界
        if (controlPhysics)
        {
            Physics.SyncTransforms();

            // PhysX 单次步进不能过大或过小
            while ((physicsTime - gameTime) < fixedDeltaTime)
            {
                float timestep = ToSeconds(gameTime - physicsTime);
                timestep = Mathf.Clamp(timestep, Time.fixedDeltaTime, Time.maximumDeltaTime);
                Physics.Simulate(timestep);
                physicsTime += FromSeconds(timestep);
            }
        }
    }

    private void Update() => UpdateGameTime();

    private void UpdateGameTime()
    {
        gameTime = mode switch
        {
            TimeMode.LocalTime  => processTime,
            TimeMode.SystemTime => RealTime,
            _                   => gameTime
        };
    }

    // -------- 辅助换算 --------
    public long fixedDeltaTime                 => (long)(Time.fixedDeltaTime * 1e6f);
    public static long  FromSeconds(float s)   => (long)(s * 1e6f);
    public static float ToSeconds(long micros) => (float)micros / 1e6f;
    public static long  RealTime               => HighResolutionDateTime.UtcNow.ToMicroseconds();
}