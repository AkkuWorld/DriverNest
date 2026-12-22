using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Text;

namespace DriverNest
{
    /// <summary>
    /// Almacén de drivers (Driver Store), estilo DriverStore Explorer (Rapr):
    /// lista los paquetes oemXX.inf con pnputil /enum-drivers, cruza con WMI
    /// para saber cuáles están en uso por dispositivos presentes (protegidos)
    /// y desinstala los elegidos con pnputil /delete-driver.
    /// En simulación no toca nada real.
    /// </summary>
    public static class DriverStoreService
    {
        public class ListOutcome
        {
            public List<DriverPackage> Packages = new List<DriverPackage>();
            public string Error = "";
        }

        private static string PnpUtilPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.System), "pnputil.exe");
            }
        }

        private static string RunPnpUtil(string arguments, out int exitCode)
        {
            exitCode = -1;
            var psi = new ProcessStartInfo(PnpUtilPath, arguments);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.Default;
            psi.StandardErrorEncoding = Encoding.Default;
            using (Process p = Process.Start(psi))
            {
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                exitCode = p.ExitCode;
                return (stdout + "\n" + stderr).Trim();
            }
        }

        // ---------- Listado ----------

        public static ListOutcome ListPackages()
        {
            if (Program.Simulate) return SimulateList();
            var outcome = new ListOutcome();
            try
            {
                int code;
                string output = RunPnpUtil("/enum-drivers", out code);
                outcome.Packages = ParseEnumDrivers(output);
                if (outcome.Packages.Count == 0 && code != 0)
                    outcome.Error = "pnputil (" + code + ")";
            }
            catch (Exception ex)
            {
                outcome.Error = ex.Message;
                return outcome;
            }

            MarkInUse(outcome.Packages);
            MarkOldDuplicates(outcome.Packages);
            foreach (DriverPackage pkg in outcome.Packages)
                pkg.SizeBytes = EstimateSize(pkg.OriginalName);

            outcome.Packages.Sort(delegate(DriverPackage a, DriverPackage b)
            {
                // Primero los desinstalables antiguos/libres, protegidos al final.
                int pa = a.IsProtected ? 1 : 0, pb = b.IsProtected ? 1 : 0;
                if (pa != pb) return pa.CompareTo(pb);
                int c = string.Compare(a.ClassName ?? "", b.ClassName ?? "",
                                       StringComparison.OrdinalIgnoreCase);
                if (c != 0) return c;
                c = string.Compare(a.OriginalName ?? "", b.OriginalName ?? "",
                                   StringComparison.OrdinalIgnoreCase);
                if (c != 0) return c;
                return Nullable.Compare(b.Date, a.Date);
            });
            return outcome;
        }

        /// <summary>
        /// Parsea la salida de pnputil /enum-drivers sin depender del idioma de
        /// Windows: cada bloque trae líneas «etiqueta: valor» en orden fijo
        /// (publicado, original, proveedor, clase, GUID, versión, firmante).
        /// Se reconoce la etiqueta por palabras clave ES/EN y, si no, por orden.
        /// </summary>
        public static List<DriverPackage> ParseEnumDrivers(string output)
        {
            var list = new List<DriverPackage>();
            if (string.IsNullOrWhiteSpace(output)) return list;
            DriverPackage current = null;
            foreach (string raw in output.Split('\n'))
            {
                string line = raw.Trim();
                int colon = line.IndexOf(':');
                if (line.Length == 0 || colon <= 0) continue;
                string label = line.Substring(0, colon).Trim().ToLowerInvariant();
                string value = line.Substring(colon + 1).Trim();
                if (value.Length == 0) continue;

                bool isPublished = label.Contains("published") || label.Contains("publicado") ||
                                   value.StartsWith("oem", StringComparison.OrdinalIgnoreCase) &&
                                   value.EndsWith(".inf", StringComparison.OrdinalIgnoreCase) &&
                                   (current == null || !string.IsNullOrEmpty(current.PublishedName));
                if (isPublished)
                {
                    current = new DriverPackage();
                    current.PublishedName = value;
                    list.Add(current);
                    continue;
                }
                if (current == null) continue;

                if (label.Contains("original"))
                    current.OriginalName = value;
                else if (label.Contains("provider") || label.Contains("proveedor"))
                    current.Provider = value;
                else if (label.Contains("guid"))
                {
                    // GUID de clase: no se muestra.
                }
                else if (label.Contains("class") || label.Contains("clase"))
                    current.ClassName = value;
                else if (label.Contains("version") || label.Contains("versión") || label.Contains("version"))
                    ParseVersionLine(current, value);
                // Firmante y atributos: no se muestran.
            }
            list.RemoveAll(delegate(DriverPackage p)
            {
                return string.IsNullOrWhiteSpace(p.PublishedName);
            });
            return list;
        }

        private static void ParseVersionLine(DriverPackage pkg, string value)
        {
            // Formato: "12/05/2024 32.0.15.6636" (fecha + versión)
            string[] parts = value.Split(new[] { ' ', '\t' },
                                         StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                DateTime date;
                if (TryParseDate(parts[0], out date)) pkg.Date = date;
                pkg.Version = parts[parts.Length - 1];
            }
            else if (parts.Length == 1)
            {
                pkg.Version = parts[0];
            }
        }

        private static bool TryParseDate(string text, out DateTime date)
        {
            string[] formats = { "MM/dd/yyyy", "M/d/yyyy", "dd/MM/yyyy", "d/M/yyyy",
                                 "yyyy-MM-dd", "MM-dd-yyyy", "dd-MM-yyyy" };
            return DateTime.TryParseExact(text, formats,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out date);
        }

        /// <summary>Marca en uso los paquetes cuyo oemXX.inf usa un dispositivo presente (WMI).</summary>
        private static void MarkInUse(List<DriverPackage> packages)
        {
            var usedBy = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var searcher = new ManagementObjectSearcher(
                    "SELECT DeviceName, InfName FROM Win32_PnPSignedDriver"))
                {
                    foreach (ManagementObject mo in searcher.Get())
                    {
                        object infObj = mo["InfName"];
                        object nameObj = mo["DeviceName"];
                        if (infObj == null) continue;
                        string inf = infObj.ToString().Trim();
                        if (!inf.StartsWith("oem", StringComparison.OrdinalIgnoreCase)) continue;
                        List<string> names;
                        if (!usedBy.TryGetValue(inf, out names))
                        {
                            names = new List<string>();
                            usedBy[inf] = names;
                        }
                        string name = nameObj == null ? "" : nameObj.ToString().Trim();
                        if (name.Length > 0 && !names.Contains(name)) names.Add(name);
                    }
                }
            }
            catch { }
            foreach (DriverPackage pkg in packages)
            {
                List<string> names;
                if (pkg.PublishedName != null && usedBy.TryGetValue(pkg.PublishedName, out names))
                {
                    pkg.InUse = true;
                    pkg.UsedBy = string.Join(", ", names.ToArray());
                }
            }
        }

        /// <summary>Versiones antiguas de un mismo paquete repetido (estilo Rapr).</summary>
        public static void MarkOldDuplicates(List<DriverPackage> packages)
        {
            var groups = new Dictionary<string, List<DriverPackage>>(StringComparer.OrdinalIgnoreCase);
            foreach (DriverPackage pkg in packages)
            {
                string key = (pkg.OriginalName ?? "") + "|" + (pkg.Provider ?? "") +
                             "|" + (pkg.ClassName ?? "");
                List<DriverPackage> group;
                if (!groups.TryGetValue(key, out group))
                {
                    group = new List<DriverPackage>();
                    groups[key] = group;
                }
                group.Add(pkg);
            }
            foreach (List<DriverPackage> group in groups.Values)
            {
                if (group.Count < 2) continue;
                DriverPackage newest = group[0];
                foreach (DriverPackage pkg in group)
                {
                    if (Nullable.Compare(pkg.Date, newest.Date) > 0) newest = pkg;
                }
                foreach (DriverPackage pkg in group)
                    pkg.IsOldDuplicate = pkg != newest && !pkg.InUse;
            }
        }

        /// <summary>Tamaño aproximado en DriverStore\FileRepository (carpetas nombre.inf_*).</summary>
        private static long EstimateSize(string originalName)
        {
            if (string.IsNullOrWhiteSpace(originalName)) return 0;
            try
            {
                string repo = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.System),
                    "DriverStore", "FileRepository");
                if (!Directory.Exists(repo)) return 0;
                long total = 0;
                foreach (string dir in Directory.GetDirectories(repo, originalName + "_*"))
                {
                    foreach (string file in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                    {
                        try { total += new FileInfo(file).Length; } catch { }
                    }
                }
                return total;
            }
            catch { return 0; }
        }

        // ---------- Exportar / desinstalar ----------

        /// <summary>Exporta un paquete a la carpeta de copias. Devuelve mensaje.</summary>
        public static string ExportOne(DriverPackage pkg, string folder)
        {
            if (Program.Simulate)
                return L.T("Copia simulada", "Backup simulated");
            try
            {
                Directory.CreateDirectory(folder);
                int code;
                RunPnpUtil("/export-driver " + pkg.PublishedName + " \"" + folder + "\"", out code);
                return code == 0
                    ? L.T("Copia guardada ✓", "Backup saved ✓")
                    : L.T("No se pudo exportar (código ", "Export failed (code ") + code + ")";
            }
            catch (Exception ex)
            {
                return L.T("No se pudo exportar: ", "Export failed: ") + ex.Message;
            }
        }

        /// <summary>
        /// Desinstala un paquete con pnputil /delete-driver. Sin /force salvo
        /// petición explícita. Los protegidos nunca llegan aquí.
        /// </summary>
        public static string DeleteOne(DriverPackage pkg, bool force)
        {
            if (pkg.IsProtected)
                return L.T("Protegido: está en uso, no se desinstala.",
                           "Protected: in use, not uninstalled.");
            if (Program.Simulate)
                return L.T("Desinstalado (simulación) ✓", "Uninstalled (simulation) ✓");
            try
            {
                int code;
                string args = "/delete-driver " + pkg.PublishedName + (force ? " /force" : "");
                string output = RunPnpUtil(args, out code);
                if (code == 0)
                    return L.T("Desinstalado ✓", "Uninstalled ✓");
                string detail = FirstUsefulLine(output);
                return L.T("No se pudo desinstalar (código ", "Could not uninstall (code ") +
                       code + ")" + (detail.Length > 0 ? ": " + detail : "");
            }
            catch (Exception ex)
            {
                return L.T("Error: ", "Error: ") + ex.Message;
            }
        }

        private static string FirstUsefulLine(string output)
        {
            if (string.IsNullOrWhiteSpace(output)) return "";
            foreach (string raw in output.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length > 3) return line.Length > 140 ? line.Substring(0, 140) : line;
            }
            return "";
        }

        // ---------- Simulación ----------

        private static ListOutcome SimulateList()
        {
            var o = new ListOutcome();
            o.Packages.Add(Sim("oem42.inf", "nv_dispi.inf", "NVIDIA", "DISPLAY",
                               "32.0.15.6636", "2024-12-05", 780, true,
                               "NVIDIA GeForce RTX 4060"));
            o.Packages.Add(Sim("oem12.inf", "nv_dispi.inf", "NVIDIA", "DISPLAY",
                               "31.0.15.3623", "2023-08-14", 720, false, ""));
            o.Packages.Add(Sim("oem5.inf", "nv_dispi.inf", "NVIDIA", "DISPLAY",
                               "30.0.14.7212", "2021-09-13", 640, false, ""));
            o.Packages.Add(Sim("oem18.inf", "netwtw14.inf", "Intel", "NET",
                               "23.90.0.2", "2024-10-17", 18, true,
                               "Intel(R) Wi-Fi 6 AX200 160MHz"));
            o.Packages.Add(Sim("oem9.inf", "netwtw14.inf", "Intel", "NET",
                               "22.250.1.2", "2023-05-02", 15, false, ""));
            o.Packages.Add(Sim("oem7.inf", "hdxrt.inf", "Realtek Semiconductor Corp.", "MEDIA",
                               "6.0.9700.1", "2024-06-11", 95, true,
                               "Realtek High Definition Audio"));
            o.Packages.Add(Sim("oem31.inf", "amdppm.inf", "Advanced Micro Devices, Inc.", "SYSTEM",
                               "6.10.17.152", "2024-09-02", 4, true, "AMD Chipset Driver"));
            o.Packages.Add(Sim("oem55.inf", "prnms009.inf", "Microsoft", "PRINTER",
                               "10.0.26100.1", "2006-06-21", 2, false, ""));
            o.Packages.Add(Sim("oem60.inf", "oem60.inf", "Ejemplo", "HIDCLASS",
                               "1.0.0.0", "2023-01-15", 1, false, ""));
            MarkOldDuplicates(o.Packages);
            return o;
        }

        private static DriverPackage Sim(string published, string original, string provider,
                                         string cls, string version, string date,
                                         int sizeMb, bool inUse, string usedBy)
        {
            return new DriverPackage
            {
                PublishedName = published,
                OriginalName = original,
                Provider = provider,
                ClassName = cls,
                Version = version,
                Date = DateTime.Parse(date),
                SizeBytes = (long)sizeMb * 1048576,
                InUse = inUse,
                UsedBy = usedBy
            };
        }
    }
}
