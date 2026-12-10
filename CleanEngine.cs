using System.Diagnostics;
using System.Runtime.InteropServices;

namespace FreeRam2
{
    public record MemorySnapshot(uint LoadPercent, ulong TotalBytes, ulong AvailBytes)
    {
        public ulong UsedBytes => TotalBytes >= AvailBytes ? TotalBytes - AvailBytes : 0;
    }

    public record CleanResult(int Trimmed, int Skipped, long FreedBytes, DateTime At);

    public class CleanEngine
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;

            public MEMORYSTATUSEX()
            {
                dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool SetProcessWorkingSetSizeEx(
            IntPtr hProcess, long dwMinimumWorkingSetSize, long dwMaximumWorkingSetSize, uint Flags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        // Tells the OS it can trim below the minimum - soft trim, no forced pageout
        private const uint QUOTA_LIMITS_HARDWS_MIN_DISABLE = 0x00000002;

        private const long TRIM_MIN = -1;
        private const long TRIM_MAX = -1;

        private static readonly HashSet<string> ProtectedProcesses = new(StringComparer.OrdinalIgnoreCase)
        {
            "csrss", "smss", "lsass", "services", "wininit", "winlogon",
            "dwm", "svchost", "system", "registry", "memcompression"
        };

        private const long MinWorkingSetBytes = 50 * 1024 * 1024;

        private bool _isWaitingForRamToDrop;
        private DateTime _lastCleanTime = DateTime.MinValue;

        public bool IsCleaning { get; private set; }
        public CleanResult? LastResult { get; private set; }

        public MemorySnapshot GetMemory()
        {
            var status = new MEMORYSTATUSEX();
            if (!GlobalMemoryStatusEx(status))
                return new MemorySnapshot(0, 0, 0);

            return new MemorySnapshot(status.dwMemoryLoad, status.ullTotalPhys, status.ullAvailPhys);
        }

        /// <summary>Called after a manual clean so auto-clean waits for memory to drop first.</summary>
        public void MarkWaitingForDrop() => _isWaitingForRamToDrop = true;

        public async Task<CleanResult> CleanAsync()
        {
            if (IsCleaning)
                return LastResult ?? new CleanResult(0, 0, 0, DateTime.Now);

            IsCleaning = true;

            try
            {
                ulong before = GetMemory().AvailBytes;

                GetWindowThreadProcessId(GetForegroundWindow(), out uint foregroundPid);
                int myPid = Environment.ProcessId;

                var (trimmed, skipped) = await Task.Run(() =>
                {
                    int t = 0, s = 0;

                    foreach (Process proc in Process.GetProcesses())
                    {
                        try
                        {
                            if (proc.Id == myPid || proc.Id == (int)foregroundPid || proc.Id == 0)
                            {
                                s++;
                                continue;
                            }

                            if (ProtectedProcesses.Contains(proc.ProcessName))
                            {
                                s++;
                                continue;
                            }

                            if (proc.WorkingSet64 < MinWorkingSetBytes)
                            {
                                s++;
                                continue;
                            }

                            SetProcessWorkingSetSizeEx(
                                proc.Handle, TRIM_MIN, TRIM_MAX, QUOTA_LIMITS_HARDWS_MIN_DISABLE);
                            t++;
                        }
                        catch
                        {
                            s++;
                        }
                        finally
                        {
                            proc.Dispose();
                        }
                    }

                    return (t, s);
                });

                await Task.Delay(800);

                ulong after = GetMemory().AvailBytes;
                long freed = after > before ? (long)(after - before) : 0;

                _lastCleanTime = DateTime.Now;
                LastResult = new CleanResult(trimmed, skipped, freed, _lastCleanTime);
                return LastResult;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Clean error: {ex.Message}");
                return new CleanResult(0, 0, 0, DateTime.Now);
            }
            finally
            {
                IsCleaning = false;
            }
        }

        public async Task<CleanResult?> TickAsync(Settings s)
        {
            if (!s.AutoClean)
                return null;

            uint load = GetMemory().LoadPercent;

            if (_isWaitingForRamToDrop)
            {
                if (load <= s.Recovery)
                    _isWaitingForRamToDrop = false;
                return null;
            }

            if (IsCleaning)
                return null;

            if (load >= s.Threshold)
            {
                TimeSpan cooldown = TimeSpan.FromMinutes(s.CooldownMinutes);

                if (DateTime.Now - _lastCleanTime >= cooldown)
                {
                    var result = await CleanAsync();
                    _isWaitingForRamToDrop = true;
                    return result;
                }
            }

            return null;
        }

        public static string FormatSize(long bytes)
        {
            const double gb = 1024.0 * 1024 * 1024;
            if (bytes >= gb)
                return $"{bytes / gb:0.0} GB";

            return $"{bytes / (1024 * 1024)} MB";
        }
    }
}
