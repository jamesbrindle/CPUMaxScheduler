using CPUMaxScheduler.Models;
using System;
using System.Configuration;
using System.ServiceProcess;

namespace CPUMaxScheduler
{
    static class Program
    {
        public static void Main()
        {
#if DEBUG
            new Service().Test();
#endif
            ServiceBase[] ServicesToRun;
            ServicesToRun = new ServiceBase[]
            {
                new Service()
            };
            ServiceBase.Run(ServicesToRun);
        }

        public static bool IsDebug
        {
            get
            {
#if DEBUG
                return true;
#else
                return false;
#endif
            }
        }

        public static CapTimes CapTimes
        {
            get
            {
                try
                {
                    var capTimes = ConfigurationManager.AppSettings["CapTimes"];

                    string[] capTimesParts = capTimes.Split('-');

                    return new CapTimes
                    {
                        CapTime = new TimeSpan(Convert.ToInt32(capTimesParts[0].Split(':')[0]), Convert.ToInt32(capTimesParts[0].Split(':')[1]), 0),
                        UncapTime = new TimeSpan(Convert.ToInt32(capTimesParts[1].Split(':')[0]), Convert.ToInt32(capTimesParts[1].Split(':')[1]), 0)
                    };
                }
                catch(Exception e)
                {
                    var _ = e;

                    return new CapTimes
                    {
                        CapTime = new TimeSpan(5, 55, 0),
                        UncapTime = new TimeSpan(12, 5, 0),
                    };
                }
            }
        }

        public static int IntervalMinutes
        {
            get
            {
                try
                {
                    return Convert.ToInt32(ConfigurationManager.AppSettings["IntervalMinutes"]);
                }
                catch (Exception e)
                {
                    var _ = e;
                    return 5;
                }
            }
        }

        public static int CappedCpuPercentage
        {
            get
            {
                try
                {
                    return Convert.ToInt32(ConfigurationManager.AppSettings["CappedCpuPercentage"]);
                }
                catch (Exception e)
                {
                    var _ = e;
                    return 95;
                }
            }
        }
    }
}
