using System;
using System.IO;
using System.Text;

namespace ExchangeTroubleshooter.Core
{
    /// <summary>Thread-safe file + event logger.</summary>
    public static class Log
    {
        private static readonly object Sync = new object();
        public static readonly string Folder;
        public static readonly string LogFolder;
        public static readonly string ExportFolder;
        public static readonly string CollectedFolder;
        public static string FilePath { get; private set; }
        public static event Action<string> Written;

        static Log()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
                if (baseDir.EndsWith("\\bin", StringComparison.OrdinalIgnoreCase))
                {
                    string parent = Path.GetDirectoryName(baseDir);
                    if (!string.IsNullOrEmpty(parent)) baseDir = parent;
                }
                Folder = baseDir;
            }
            catch
            {
                Folder = @"C:\ExchangeTroubleshooter";
            }

            LogFolder = Path.Combine(Folder, "logs");
            ExportFolder = Path.Combine(Folder, "exports");
            CollectedFolder = Path.Combine(Folder, "collected");

            try
            {
                if (!Directory.Exists(LogFolder)) Directory.CreateDirectory(LogFolder);
                if (!Directory.Exists(ExportFolder)) Directory.CreateDirectory(ExportFolder);
                if (!Directory.Exists(CollectedFolder)) Directory.CreateDirectory(CollectedFolder);
                FilePath = Path.Combine(LogFolder, "app_" + DateTime.Now.ToString("yyyyMMdd") + ".log");
            }
            catch
            {
                try
                {
                    string fallback = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ExchangeTroubleshooter");
                    LogFolder = Path.Combine(fallback, "logs");
                    ExportFolder = Path.Combine(fallback, "exports");
                    CollectedFolder = Path.Combine(fallback, "collected");
                    Directory.CreateDirectory(LogFolder);
                    Directory.CreateDirectory(ExportFolder);
                    Directory.CreateDirectory(CollectedFolder);
                    FilePath = Path.Combine(LogFolder, "app_" + DateTime.Now.ToString("yyyyMMdd") + ".log");
                }
                catch { FilePath = null; }
            }
        }

        public static void Info(string msg) { Write("INFO ", msg); }
        public static void Warn(string msg) { Write("WARN ", msg); }
        public static void Error(string msg, Exception ex = null)
        {
            Write("ERROR", ex == null ? msg : msg + " :: " + ex.GetType().Name + ": " + ex.Message + Environment.NewLine + ex);
        }

        private static void Write(string level, string msg)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " [" + level + "] " + msg;
            lock (Sync)
            {
                try { if (FilePath != null) File.AppendAllText(FilePath, line + Environment.NewLine, Encoding.UTF8); }
                catch { /* logging must never throw */ }
            }
            Action<string> h = Written;
            if (h != null) { try { h(line); } catch { } }
        }
    }
}
