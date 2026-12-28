using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32;
using wumgr;

// Compile the real download/install classes with minimal collaborators.
class AppLog { public static void Line(string text, params object[] args) { } }
namespace wumgr
{
    class MsUpdate { public string KB; public string Title; public string UUID = ""; public DateTime Date; public int HResult; }
    class WuAgent
    {
        public class ProgressArgs : EventArgs
        {
            public ProgressArgs(int total, int percent, int current, int itemPercent, string info) { }
        }
    }
}

class RegressionTests
{
    static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        Console.WriteLine("PASS: " + message);
    }

    static void PumpUntil(Func<bool> completed)
    {
        var frame = new DispatcherFrame();
        var watch = Stopwatch.StartNew();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(10) };
        timer.Tick += delegate { if (completed() || watch.Elapsed.TotalSeconds > 15) frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
        timer.Stop();
        Assert(completed(), "asynchronous operation completes within timeout");
    }

    static void DownloadCase(string directory, string headers, string payload, bool success, string expectedName, bool cancel = false)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        Task server = Task.Run(delegate
        {
            using (TcpClient client = listener.AcceptTcpClient())
            using (NetworkStream stream = client.GetStream())
            {
                var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);
                while (!string.IsNullOrEmpty(reader.ReadLine())) { }
                byte[] data = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nConnection: close\r\n" + headers + "\r\n" + payload);
                stream.Write(data, 0, data.Length);
            }
        });
        try
        {
            var download = new HttpTask("http://127.0.0.1:" + port + "/update.cab?token=test", directory);
            HttpTask.FinishedEventArgs result = null;
            download.Finished += delegate(object sender, HttpTask.FinishedEventArgs args) { result = args; };
            if (cancel) download.Progress += delegate { download.Cancel(); };
            Assert(download.Start(), "HTTP download starts");
            PumpUntil(() => result != null);
            Assert(result.Success == success, "HTTP result matches expected integrity status");
            Assert(result.Cancelled == cancel, "HTTP cancellation status preserved");
            if (success)
            {
                Assert(download.DlName == expectedName, "filename excludes URL query and disposition parameters");
                Assert(File.ReadAllText(Path.Combine(directory, expectedName)) == payload, "download contents preserved");
            }
            else Assert(!File.Exists(Path.Combine(directory, download.DlName + ".tmp")), "partial download removed");
            Assert(server.Wait(5000), "local HTTP server finished");
        }
        finally { listener.Stop(); }
    }

    // Uses a temporary HKCU branch as registry root; HKLM is never touched.
    static void ElevationPolicyCase()
    {
        const string policy64 = @"SOFTWARE\Microsoft\Internet Explorer\Low Rights\ElevationPolicy\";
        const string policy32 = @"SOFTWARE\Wow6432Node\Microsoft\Internet Explorer\Low Rights\ElevationPolicy\";
        string name = @"Software\WinSlimRegression_" + Guid.NewGuid().ToString("N");
        try
        {
            using (RegistryKey root = Registry.CurrentUser.CreateSubKey(name))
            {
                string existing = policy32 + "{1F1E561D-AF17-4510-B996-351BBA0862A7}";
                using (RegistryKey key = root.CreateSubKey(existing)) key.SetValue("Policy", 7, RegistryValueKind.DWord);
                List<string> restored = NetFxElevationPolicy.RestoreMissingKeys(root, @"C:\Windows");
                Assert(restored.Count == 4 && !restored.Contains(existing), "only missing ClickOnce keys are restored");
                using (RegistryKey key = root.OpenSubKey(existing))
                    Assert((int)key.GetValue("Policy") == 7 && key.GetValue("CLSID") == null, "existing ClickOnce key is left untouched");
                using (RegistryKey key = root.OpenSubKey(policy64 + "{C8999AEC-AECE-4E27-9BCB-5358B13F9FF9}"))
                    Assert((string)key.GetValue("AppPath") == @"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\" &&
                        (string)key.GetValue("AppName") == "dfsvc.exe" && (int)key.GetValue("Policy") == 3, "64-bit dfsvc entry restored");
                using (RegistryKey key = root.OpenSubKey(policy32 + "{C8999AEC-AECE-4E27-9BCB-5358B13F9FF9}"))
                    Assert((string)key.GetValue("AppPath") == @"C:\Windows\Microsoft.NET\Framework\v4.0.30319\", "32-bit dfsvc entry uses Framework path");
                using (RegistryKey key = root.OpenSubKey(policy32 + "{C8999AED-AECE-4E27-9BCB-5358B13F9FF9}"))
                    Assert((string)key.GetValue("AppPath") == @"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\", "Wow6432Node AED entry uses Framework64 path");
                using (RegistryKey key = root.OpenSubKey(policy64 + "{1F1E561D-AF17-4510-B996-351BBA0862A7}"))
                    Assert((string)key.GetValue("CLSID") == "{20FD4E26-8E0F-4F73-A0E0-F27B8C57BE6F}" && (int)key.GetValue("Policy") == 3,
                        "ClickOnce COM entry restored");
                Assert(NetFxElevationPolicy.RestoreMissingKeys(root, @"C:\Windows").Count == 0, "restoring ClickOnce keys is idempotent");
            }
            Assert(NetFxElevationPolicy.IsNetFrameworkUpdate("2026-10 .NET Framework Actualizacion de seguridad (KB5127694)") &&
                !NetFxElevationPolicy.IsNetFrameworkUpdate("2026-10 Actualizacion de seguridad de .NET 8.0"), ".NET Framework updates detected by title");
        }
        finally { Registry.CurrentUser.DeleteSubKeyTree(name, false); }
    }

    [STAThread]
    static void RebootRetryCase()
    {
        const int failed = unchecked((int)0x800F0823);
        Func<string, int, int, MsUpdate> entry = (id, day, result) =>
            new MsUpdate { UUID = id, Date = new DateTime(2026, 11, day), HResult = result };
        var lcu = new MsUpdate { UUID = "lcu" };
        var net = new MsUpdate { UUID = "net" };
        var both = new List<MsUpdate> { lcu, net };
        var none = new List<MsUpdate>();

        Assert(string.Join(",", RebootRetry.SelectToArm(both, none)) == "lcu,net", "installed updates are armed for the reboot");
        Assert(string.Join(",", RebootRetry.SelectToArm(both, new[] { entry("LCU", 1, failed), entry("LCU", 2, 0) })) == "net",
            "an update that already failed with 0x800F0823 is never retried twice");

        var armed = new[] { "lcu", "net" };
        var history = new[] { entry("LCU", 2, failed), entry("lcu", 1, 0), entry("net", 2, 0) };
        List<MsUpdate> retry = RebootRetry.SelectToRetry(armed, both, history);
        Assert(retry.Count == 1 && retry[0] == lcu, "only the update rejected with 0x800F0823 is reinstalled");
        Assert(RebootRetry.SelectToRetry(new[] { "net" }, both, history).Count == 0, "updates the user did not install are ignored");
        Assert(RebootRetry.SelectToRetry(armed, new List<MsUpdate> { net }, history).Count == 0, "an update no longer pending is not reinstalled");
        Assert(RebootRetry.SelectToRetry(armed, both, new[] { entry("lcu", 1, failed), entry("lcu", 2, unchecked((int)0x80070005)) }).Count == 0,
            "a later failure with another code is not retried");
    }

    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--flood")
        {
            Console.Out.Write(new string('x', 262144));
            Console.Error.Write(new string('y', 262144));
            return 7;
        }
        string directory = Path.Combine(Path.GetTempPath(), "WinSlimRegression_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            UpdateDownloader.FinishedEventArgs result = null;
            var downloader = new UpdateDownloader();
            downloader.Finished += delegate(object sender, UpdateDownloader.FinishedEventArgs e) { result = e; };
            downloader.Download(new List<UpdateDownloader.Task> {
                new UpdateDownloader.Task { Url = "not a URL", Path = directory, KB = "KB1" }
            });
            Assert(result != null && !result.Success && result.Downloads[0].Failed && !downloader.IsBusy(),
                "failed request start is reported and downloader returns idle");
            Assert(!new UpdateDownloader.FinishedEventArgs {
                Downloads = new List<UpdateDownloader.Task>(), Cancelled = true
            }.Success, "cancellation is not reported as success");

            var installer = new UpdateInstaller();
            UpdateInstaller.FinishedEventArgs installed = null;
            installer.Finished += delegate(object sender, UpdateInstaller.FinishedEventArgs e) { installed = e; };
            installer.Install(new List<MsUpdate> { new MsUpdate { KB = "KB1", Title = "Missing files" } },
                new MultiValueDictionary<string, string>());
            PumpUntil(() => installed != null);
            Assert(!installed.Success && installed.ErrorCount == 1, "update without files is not marked installed");

            MethodInfo execute = typeof(UpdateInstaller).GetMethod("ExecTask", BindingFlags.Instance | BindingFlags.NonPublic);
            var start = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--flood");
            int code = (int)execute.Invoke(installer, new object[] { start, true });
            Assert(code == 7, "large stdout and stderr drain without blocking and preserve exit code");

            ElevationPolicyCase();
            RebootRetryCase();

            DownloadCase(directory, "Content-Length: 4\r\n", "data", true, "update.cab");
            DownloadCase(directory, "Content-Length: 4\r\nContent-Disposition: attachment; filename=\"other.cab\"; size=4\r\n", "next", true, "other.cab");
            DownloadCase(directory, "Content-Length: 2147483648\r\nContent-Disposition: attachment; filename=\"large.cab\"\r\n", "short", false, null);
            DownloadCase(directory, "Content-Length: 4\r\nContent-Disposition: attachment; filename=\"cancel.cab\"\r\n", "stop", false, null, true);
            Console.WriteLine("All regression tests passed.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
        finally { Directory.Delete(directory, true); }
    }
}
