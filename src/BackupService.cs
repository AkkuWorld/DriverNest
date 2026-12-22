using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;

namespace DriverNest
{
    /// <summary>
    /// Copia previa antes de instalar: punto de restauración del sistema y
    /// exportación de drivers con pnputil. Historial en %AppData%\DriverNest.
    /// En simulación no crea nada real.
    /// </summary>
    public static class BackupService
    {
        public static string AppDataDir
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DriverNest");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string BackupRoot
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Proyectos", "DriverNest", "Copias");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        /// <summary>Crea punto de restauración. Devuelve mensaje de resultado.</summary>
        public static string CreateRestorePoint()
        {
            if (Program.Simulate)
                return L.T("Punto de restauración simulado", "Restore point simulated");
            try
            {
                var scope = new ManagementScope(@"\\.\root\default");
                scope.Connect();
                using (var restore = new ManagementClass(scope, new ManagementPath("SystemRestore"), null))
                {
                    ManagementBaseObject inParams = restore.GetMethodParameters("CreateRestorePoint");
                    inParams["Description"] = "DriverNest " + DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                    inParams["RestorePointType"] = 12; // MODIFY_SETTINGS
                    inParams["EventType"] = 100;        // BEGIN_SYSTEM_CHANGE
                    ManagementBaseObject outParams = restore.InvokeMethod("CreateRestorePoint", inParams, null);
                    uint code = Convert.ToUInt32(outParams["ReturnValue"]);
                    if (code == 0)
                        return L.T("Punto de restauración creado ✓", "Restore point created ✓");
                    return L.T("No se pudo crear el punto de restauración (código ",
                               "Could not create restore point (code ") + code + ")";
                }
            }
            catch (Exception ex)
            {
                return L.T("No se pudo crear el punto de restauración: ",
                           "Could not create restore point: ") + ex.Message;
            }
        }

        /// <summary>
        /// Exporta los drivers de terceros con pnputil a una carpeta con fecha.
        /// Devuelve la carpeta creada (o "" si falló) y mensaje por out.
        /// </summary>
        public static string ExportDrivers(out string message)
        {
            if (Program.Simulate)
            {
                message = L.T("Copia de drivers simulada", "Driver backup simulated");
                return "(simulación)";
            }
            string folder = Path.Combine(BackupRoot,
                "drivers-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
            try
            {
                Directory.CreateDirectory(folder);
                string pnputil = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.System), "pnputil.exe");
                var psi = new ProcessStartInfo(pnputil, "/export-driver * \"" + folder + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    p.StandardOutput.ReadToEnd();
                    p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    if (p.ExitCode == 0)
                    {
                        message = L.T("Copia de drivers guardada ✓", "Driver backup saved ✓");
                        return folder;
                    }
                    message = L.T("pnputil terminó con código ", "pnputil finished with code ") + p.ExitCode;
                    return folder;
                }
            }
            catch (Exception ex)
            {
                message = L.T("No se pudo exportar la copia: ", "Could not export backup: ") + ex.Message;
                return "";
            }
        }

        // ---------- Historial ----------

        private static string HistoryPath
        {
            get { return Path.Combine(AppDataDir, "history.txt"); }
        }

        public static void AddHistory(string title, string result, string backupFolder)
        {
            try
            {
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\t" +
                              (title ?? "").Replace("\t", " ") + "\t" +
                              (result ?? "").Replace("\t", " ") + "\t" +
                              (backupFolder ?? "");
                File.AppendAllText(HistoryPath, line + Environment.NewLine);
            }
            catch { }
        }

        public static List<HistoryEntry> LoadHistory()
        {
            var list = new List<HistoryEntry>();
            try
            {
                if (!File.Exists(HistoryPath)) return list;
                foreach (string line in File.ReadAllLines(HistoryPath))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] parts = line.Split('\t');
                    var entry = new HistoryEntry();
                    DateTime when;
                    entry.When = DateTime.TryParse(parts[0], out when) ? when : DateTime.MinValue;
                    entry.Title = parts.Length > 1 ? parts[1] : "";
                    entry.Result = parts.Length > 2 ? parts[2] : "";
                    entry.BackupFolder = parts.Length > 3 ? parts[3] : "";
                    list.Add(entry);
                }
            }
            catch { }
            list.Reverse();
            return list;
        }

        // ---------- Reversión guiada ----------

        public static void OpenDeviceManager()
        {
            try { Process.Start("devmgmt.msc"); } catch { }
        }

        public static void OpenSystemRestore()
        {
            try { Process.Start("rstrui.exe"); } catch { }
        }

        public static void OpenFolder(string folder)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
                    Process.Start("explorer.exe", "\"" + folder + "\"");
                else
                    Process.Start("explorer.exe", "\"" + BackupRoot + "\"");
            }
            catch { }
        }

        public static void OpenUrl(string url)
        {
            try
            {
                var psi = new ProcessStartInfo(url);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch { }
        }
    }
}
