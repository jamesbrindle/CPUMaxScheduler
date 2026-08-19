using System;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using System.Threading;
using System.Timers;

namespace CPUMaxScheduler
{
    public partial class Service : ServiceBase
    {
        private System.Timers.Timer timer = new System.Timers.Timer();

        public Service()
        {
            InitializeComponent();
        }

        public void Test()
        {
            OnStart(new string[] { "test" });
            while (true)
                Thread.Sleep(100);
        }

        protected override void OnStart(string[] args)
        {
            timer.Elapsed += new ElapsedEventHandler(OnTimedEvent);

            if (args != null && args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]) && args[0] == "test")
            {
                timer.Interval = 10000; // 10 seconds
                timer.AutoReset = false;
            }
            else
            {
                timer.Interval = Program.IntervalMinutes * 60 * 1000;
                timer.AutoReset = true;
            }

            timer.Enabled = true;
            timer.Start();
        }

        private static void OnTimedEvent(object source, ElapsedEventArgs e)
        {
            CheckAndSetCpuMax();
        }

        private static void CheckAndSetCpuMax()
        {
            try
            {
                var now = DateTime.Now.TimeOfDay;
                var capTime = Program.CapTimes.CapTime;
                var uncapTime = Program.CapTimes.UncapTime;

                bool shouldBeCapped = (capTime < uncapTime)
                    ? (now >= capTime && now < uncapTime)
                    : (now >= capTime || now < uncapTime);

                int targetPercentage = shouldBeCapped ? Program.CappedCpuPercentage : 100;

                // Check current state first to prevent spamming
                int currentState = GetCurrentMaxCpuState();
                if (currentState != targetPercentage)
                {
                    SetMaxCpuState(targetPercentage);
                }
            }
            catch (Exception ex)
            {
                var _ = ex;
            }
        }

        private static int GetCurrentMaxCpuState()
        {
            try
            {
                // Query the active power setting for Maximum Processor State
                // Note: WMI power queries can vary slightly depending on Windows version, 
                // but reading via powercfg query is often more direct.
                var startInfo = new ProcessStartInfo
                {
                    FileName = "powercfg.exe",
                    Arguments = "-q SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true
                };

                using (var process = Process.Start(startInfo))
                {
                    string output = process?.StandardOutput.ReadToEnd() ?? string.Empty;
                    process?.WaitForExit();

                    // Parse the hex value from powercfg output (e.g., "Current AC Power Setting Index: 0x55" -> 85%)
                    foreach (var line in output.Split('\n'))
                    {
                        if (line.Contains("Current AC Power Setting Index:"))
                        {
                            var hexValue = line.Split(':').Last().Trim();
                            return Convert.ToInt32(hexValue, 16);
                        }
                    }
                }
            }
            catch
            {
                // Fallback: if check fails, assume we need to apply it
            }

            return -1;
        }

        private static void SetMaxCpuState(int percentage)
        {
            try
            {
                ExecutePowerCfg($"-setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX {percentage}");
                ExecutePowerCfg($"-setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX {percentage}");
                ExecutePowerCfg("-setactive SCHEME_CURRENT");
            }
            catch (Exception ex)
            {
                var _ = ex;
            }
        }

        private static void ExecutePowerCfg(string arguments)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = arguments,
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using (var process = Process.Start(startInfo))
                process?.WaitForExit();
        }

        protected override void OnStop()
        {
            try
            {
                timer.Stop();
            }
            catch { }

            try
            {
                timer.Enabled = false;
            }
            catch { }
        }
    }
}
