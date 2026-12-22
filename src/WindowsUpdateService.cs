using System;
using System.Collections.Generic;
using System.Threading;

namespace DriverNest
{
    /// <summary>
    /// Actualizaciones de drivers vía Windows Update Agent API
    /// (Microsoft.Update.Session, COM con enlace tardío).
    /// Solo busca drivers; instala únicamente lo que el usuario seleccione,
    /// una actualización cada vez. En simulación no toca nada real.
    /// </summary>
    public static class WindowsUpdateService
    {
        public class SearchOutcome
        {
            public List<DriverUpdate> Updates = new List<DriverUpdate>();
            public string Error = "";
        }

        public static SearchOutcome SearchDrivers()
        {
            if (Program.Simulate) return SimulateSearch();

            var outcome = new SearchOutcome();
            try
            {
                Type sessionType = Type.GetTypeFromProgID("Microsoft.Update.Session");
                if (sessionType == null)
                {
                    outcome.Error = L.T("Windows Update no está disponible en este equipo.",
                                        "Windows Update is not available on this computer.");
                    return outcome;
                }
                dynamic session = Activator.CreateInstance(sessionType);
                dynamic searcher = session.CreateUpdateSearcher();
                // Incluye actualizaciones opcionales (BrowseOnly) además de las recomendadas.
                string criteria = "IsInstalled=0 and IsHidden=0 and Type='Driver'";
                dynamic searchResult = searcher.Search(criteria);
                dynamic updates = searchResult.Updates;
                int count = (int)updates.Count;
                for (int i = 0; i < count; i++)
                {
                    dynamic u = updates.Item(i);
                    var du = new DriverUpdate();
                    du.Title = SafeString(delegate { return (string)u.Title; });
                    du.Description = SafeString(delegate { return (string)u.Description; });
                    bool browseOnly = false;
                    try { browseOnly = (bool)u.BrowseOnly; } catch { }
                    du.Kind = browseOnly ? UpdateKind.Optional : UpdateKind.Recommended;
                    try { du.SizeBytes = Convert.ToInt64(u.MaxDownloadSize); } catch { du.SizeBytes = 0; }
                    du.ComUpdate = u;
                    du.Selected = du.Kind == UpdateKind.Recommended;
                    outcome.Updates.Add(du);
                }
            }
            catch (Exception ex)
            {
                outcome.Error = ex.Message;
            }
            return outcome;
        }

        /// <summary>
        /// Descarga e instala UNA actualización. Devuelve texto de resultado.
        /// onProgress recibe 0-100 aproximado por fase.
        /// </summary>
        public static string InstallOne(DriverUpdate driverUpdate, Action<int, string> onProgress)
        {
            if (Program.Simulate)
            {
                for (int p = 0; p <= 100; p += 10)
                {
                    if (onProgress != null)
                        onProgress(p, L.T("Simulando… ", "Simulating… ") + p + "%");
                    Thread.Sleep(120);
                }
                return L.T("Simulado (no se instaló nada)", "Simulated (nothing was installed)");
            }

            Type sessionType = Type.GetTypeFromProgID("Microsoft.Update.Session");
            dynamic session = Activator.CreateInstance(sessionType);
            dynamic update = driverUpdate.ComUpdate;

            // Aceptar EULA si hace falta (solo de esta actualización elegida).
            try
            {
                if (!(bool)update.EulaAccepted) update.AcceptEula();
            }
            catch { }

            Type collectionType = Type.GetTypeFromProgID("Microsoft.Update.UpdateColl");
            dynamic toDownload = Activator.CreateInstance(collectionType);
            toDownload.Add(update);

            if (onProgress != null) onProgress(10, L.T("Descargando…", "Downloading…"));
            dynamic downloader = session.CreateUpdateDownloader();
            downloader.Updates = toDownload;
            dynamic downloadResult = downloader.Download();
            int downloadCode = (int)downloadResult.ResultCode;
            // OperationResultCode: 2 = Succeeded, 3 = SucceededWithErrors
            if (downloadCode != 2 && downloadCode != 3)
                return L.T("La descarga no se completó (código ", "Download did not complete (code ") + downloadCode + ")";

            if (onProgress != null) onProgress(60, L.T("Instalando…", "Installing…"));
            dynamic toInstall = Activator.CreateInstance(collectionType);
            toInstall.Add(update);
            dynamic installer = session.CreateUpdateInstaller();
            installer.Updates = toInstall;
            dynamic installResult = installer.Install();
            int installCode = (int)installResult.ResultCode;
            bool reboot = false;
            try { reboot = (bool)installResult.RebootRequired; } catch { }

            if (onProgress != null) onProgress(100, L.T("Terminado", "Done"));
            if (installCode == 2)
                return reboot
                    ? L.T("Instalado ✓ (reinicia cuando puedas)", "Installed ✓ (restart when convenient)")
                    : L.T("Instalado ✓", "Installed ✓");
            if (installCode == 3)
                return L.T("Instalado con avisos", "Installed with warnings");
            return L.T("No se instaló (código ", "Not installed (code ") + installCode + ")";
        }

        private static string SafeString(Func<string> getter)
        {
            try
            {
                string s = getter();
                return s == null ? "" : s.Trim();
            }
            catch { return ""; }
        }

        private static SearchOutcome SimulateSearch()
        {
            Thread.Sleep(600);
            var outcome = new SearchOutcome();
            outcome.Updates.Add(new DriverUpdate
            {
                Title = "Intel Corporation - Net - 23.100.0.4 (simulación)",
                DescriptionEs = "Actualización de ejemplo para probar la interfaz. No se instalará nada real.",
                DescriptionEn = "Sample update to test the interface. Nothing real will be installed.",
                Kind = UpdateKind.Recommended,
                SizeBytes = 5242880,
                Selected = true
            });
            outcome.Updates.Add(new DriverUpdate
            {
                Title = "Realtek Semiconductor Corp. - MEDIA - 6.0.9800.1 (simulación)",
                DescriptionEs = "Actualización opcional de ejemplo.",
                DescriptionEn = "Sample optional update.",
                Kind = UpdateKind.Optional,
                SizeBytes = 12582912,
                Selected = false
            });
            return outcome;
        }
    }
}
