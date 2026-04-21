using System;
using System.Diagnostics;

namespace R3E
{
    public class Utilities
    {
        public static Single RpsToRpm(Single rps)
        {
            return rps * (60 / (2 * (Single)Math.PI));
        }

        public static Single MpsToKph(Single mps)
        {
            return mps * 3.6f;
        }

        public static bool IsRrreRunning()
        {
            return Process.GetProcessesByName("RRRE").Length > 0 || Process.GetProcessesByName("RRRE64").Length > 0;
        }
    }
    public static class TelemetryConverter
    {
        public static string GetTireCompoundName(int type, int subType)
        {
           string name = subType switch
           {
               2 => "Soft",
               3 => "Medium",
               4 => "Hard",
               1 => "Alternative(Soft)",
               0 => "Primary(Hard)",
               _ => ""
           };
           if (string.IsNullOrEmpty(name))
           {
               name = type switch
               {
                  0 => "Option",
                  1 => "Prime",
                    _ => "Unknown"
               };
           }
           return name;
        }
    }
}