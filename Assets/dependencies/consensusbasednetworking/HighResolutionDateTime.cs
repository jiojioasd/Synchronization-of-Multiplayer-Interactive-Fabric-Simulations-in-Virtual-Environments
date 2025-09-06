using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

/// <summary>
/// 提供跨平台的高精度 UTC 时间。  
/// Windows 8+ 优先调用 GetSystemTimePreciseAsFileTime；  
/// 其它平台退回 Stopwatch 或 DateTime.UtcNow。
/// </summary>
public static class HighResolutionDateTime
{
    public static DateTime UtcNow
    {
        get
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (_hasPreciseClock)
            {
                long ft;
                GetSystemTimePreciseAsFileTime(out ft);
                return DateTime.FromFileTimeUtc(ft);
            }
#endif
            if (Stopwatch.IsHighResolution)
            {
                long ticks = (long)(Stopwatch.GetTimestamp() * _tickFreq);
                return new DateTime(ticks, DateTimeKind.Utc);
            }

            return DateTime.UtcNow; // 最低保障
        }
    }

    public static bool IsHighResolution => _hasPreciseClock || Stopwatch.IsHighResolution;

    // ---- 扩展方法：DateTime ↔ 秒/微秒 ----
    public static double ToSeconds(this DateTime t)      => t.Ticks / 1e7; // 1 s = 10 000 000 ticks
    public static long   ToMicroseconds(this DateTime t) => t.Ticks / 10;  // 1 tick = 100 ns

    // ---------- 私有实现 ----------
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [DllImport("Kernel32.dll", CallingConvention = CallingConvention.Winapi)]
    private static extern void GetSystemTimePreciseAsFileTime(out long fileTime);

    private static readonly bool _hasPreciseClock = ProbePreciseClock();
    private static bool ProbePreciseClock()
    {
        try
        {
            long _;
            GetSystemTimePreciseAsFileTime(out _);
            return true;
        }
        catch (EntryPointNotFoundException)
        {
            // 旧版 Windows / Wine 等
            return false;
        }
    }
#else
    private const bool _hasPreciseClock = false;
#endif

    private static readonly double _tickFreq =
        (double)TimeSpan.TicksPerSecond / Stopwatch.Frequency;
}