using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Xml.Linq;

namespace FreeRam2
{
    public static class StartupTask
    {
        private const string TaskName = "FreeRam";

        public static bool IsEnabled()
        {
            try
            {
                string? exe = Environment.ProcessPath;
                if (string.IsNullOrEmpty(exe))
                    return false;

                var (code, output) = RunSchtasks($"/query /tn {TaskName} /xml");
                return code == 0 && output.Contains(exe, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        public static bool Enable()
        {
            string? tmp = null;
            try
            {
                string? exe = Environment.ProcessPath;
                if (string.IsNullOrEmpty(exe))
                    return false;

                string user = WindowsIdentity.GetCurrent().Name;
                string dir = Path.GetDirectoryName(exe) ?? "";

                tmp = Path.Combine(Path.GetTempPath(), "FreeRam-task.xml");
                File.WriteAllText(tmp, BuildXml(exe, dir, user), Encoding.Unicode);

                var (code, _) = RunSchtasks($"/create /tn {TaskName} /xml \"{tmp}\" /f");
                return code == 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                try { if (tmp != null) File.Delete(tmp); } catch { }
            }
        }

        public static bool Disable() => RunSchtasks($"/delete /tn {TaskName} /f").code == 0;

        private static string BuildXml(string exe, string dir, string user)
        {
            XNamespace ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";
            var doc = new XDocument(
                new XDeclaration("1.0", "UTF-16", null),
                new XElement(ns + "Task",
                    new XAttribute("version", "1.2"),
                    new XElement(ns + "RegistrationInfo",
                        new XElement(ns + "Description", "Starts FreeRam in the tray when you sign in.")),
                    new XElement(ns + "Triggers",
                        new XElement(ns + "LogonTrigger",
                            new XElement(ns + "Enabled", "true"),
                            new XElement(ns + "UserId", user),
                            new XElement(ns + "Delay", "PT15S"))),
                    new XElement(ns + "Principals",
                        new XElement(ns + "Principal",
                            new XAttribute("id", "Author"),
                            new XElement(ns + "UserId", user),
                            new XElement(ns + "LogonType", "InteractiveToken"),
                            new XElement(ns + "RunLevel", "HighestAvailable"))),
                    new XElement(ns + "Settings",
                        new XElement(ns + "MultipleInstancesPolicy", "IgnoreNew"),
                        new XElement(ns + "DisallowStartIfOnBatteries", "false"),
                        new XElement(ns + "StopIfGoingOnBatteries", "false"),
                        new XElement(ns + "AllowHardTerminate", "true"),
                        new XElement(ns + "StartWhenAvailable", "false"),
                        new XElement(ns + "RunOnlyIfNetworkAvailable", "false"),
                        new XElement(ns + "IdleSettings",
                            new XElement(ns + "StopOnIdleEnd", "false"),
                            new XElement(ns + "RestartOnIdle", "false")),
                        new XElement(ns + "AllowStartOnDemand", "true"),
                        new XElement(ns + "Enabled", "true"),
                        new XElement(ns + "Hidden", "false"),
                        new XElement(ns + "RunOnlyIfIdle", "false"),
                        new XElement(ns + "WakeToRun", "false"),
                        new XElement(ns + "ExecutionTimeLimit", "PT0S"),
                        new XElement(ns + "Priority", "4")),
                    new XElement(ns + "Actions",
                        new XAttribute("Context", "Author"),
                        new XElement(ns + "Exec",
                            new XElement(ns + "Command", exe),
                            new XElement(ns + "WorkingDirectory", dir)))));

            return doc.Declaration + Environment.NewLine + doc.Root;
        }

        private static (int code, string output) RunSchtasks(string arguments)
        {
            try
            {
                var psi = new ProcessStartInfo("schtasks.exe", arguments)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                using var proc = Process.Start(psi);
                if (proc == null)
                    return (-1, "");

                var errTask = proc.StandardError.ReadToEndAsync();
                var outTask = proc.StandardOutput.ReadToEndAsync();

                if (!proc.WaitForExit(5000))
                {
                    try { proc.Kill(); } catch { }
                    return (-1, "");
                }

                string output = outTask.GetAwaiter().GetResult();
                errTask.GetAwaiter().GetResult();
                return (proc.ExitCode, output);
            }
            catch
            {
                return (-1, "");
            }
        }
    }
}
