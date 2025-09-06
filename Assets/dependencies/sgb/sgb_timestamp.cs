using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Casms.Scenegraphbus
{
    /// <summary>
    /// 生成 100 ns 基准（FILETIME）时间戳，并提供 µs 精度的 long 值。
    /// · Win 8 及更高：优先调用 GetSystemTimePreciseAsFileTime（100 ns）
    /// · 若无上 API：尝试 QueryInterruptTimePrecise（100 ns）
    /// · 其它平台或全部失败：回退到 HighResolutionDateTime.UtcNow（µs~ms）
    /// </summary>
    public class SGBTimeStamp
    {
        // -------- 构造 --------
        public SGBTimeStamp()       => time_us = 0;
        public SGBTimeStamp(long v) => time_us = v;

        public long time_us;

        #region ─── Windows-specific P/Invoke ─────────────────────────────────────
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential)]
        private struct FILE_TIME
        {
            public uint dwLowDateTime;
            public uint dwHighDateTime;
        }

        [DllImport("Kernel32.dll", EntryPoint = "GetSystemTimePreciseAsFileTime",
                   CallingConvention = CallingConvention.Winapi)]
        private static extern void GetSystemTimePreciseAsFileTime(out FILE_TIME ft);

        [DllImport("Kernel32.dll", EntryPoint = "QueryInterruptTimePrecise",
                   CallingConvention = CallingConvention.Winapi)]
        private static extern void QueryInterruptTimePrecise(out ulong interruptTime);

        // ---- 运行时探测：防止老 Windows / Wine 抛 EntryPointNotFoundException
        private static readonly bool _hasPreciseFileTime = ProbePreciseFileTime();
        private static readonly bool _hasInterruptClock  = ProbeInterruptClock();

        private static bool ProbePreciseFileTime()
        {
            try { FILE_TIME tmp; GetSystemTimePreciseAsFileTime(out tmp); return true; }
            catch (EntryPointNotFoundException) { return false; }
        }

        private static bool ProbeInterruptClock()
        {
            try { ulong tmp; QueryInterruptTimePrecise(out tmp); return true; }
            catch (EntryPointNotFoundException) { return false; }
        }
#else
        private const bool _hasPreciseFileTime = false;
        private const bool _hasInterruptClock  = false;
#endif
        #endregion ────────────────────────────────────────────────────────────────

        // -----------------------------------------------------------------------
        // PUBLIC API
        // -----------------------------------------------------------------------
        /// <summary>返回当前时间戳（µs，自 1601-01-01 UTC 起）</summary>
        public static long GenerateTimestamp()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            // ① Win8+ 且支持 GetSystemTimePreciseAsFileTime
            if (_hasPreciseFileTime)
            {
                FILE_TIME ft;
                GetSystemTimePreciseAsFileTime(out ft);
                ulong ftTicks = ((ulong)ft.dwHighDateTime << 32) | ft.dwLowDateTime;
                return (long)(ftTicks / 10);           // 100 ns → µs
            }

            // ② 退回 QueryInterruptTimePrecise
            if (_hasInterruptClock)
            {
                ulong t100ns;
                QueryInterruptTimePrecise(out t100ns);  // 已是 100 ns
                return (long)(t100ns / 10);             // 100 ns → µs
            }
#endif
            // ③ 其它平台／全部探测失败：借用先前写好的高分辨率类
            return HighResolutionDateTime.UtcNow.ToMicroseconds();
        }

        /// <summary>生成并返回一个封装好的时间戳对象。</summary>
        public static SGBTimeStamp GenerateTimestampObj()
            => new SGBTimeStamp(GenerateTimestamp());
    }
}