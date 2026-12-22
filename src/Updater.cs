using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace DriverNest
{
    public enum UpdateCheckStatus
    {
        UpToDate,
        UpdateAvailable,
        NoReleases,
        Error
    }

    public class UpdateInfo
    {
        public UpdateCheckStatus Status;
        public string CurrentVersion = "";
        public string LatestVersion = "";
        public string ReleaseName = "";
        public string Notes = "";
        public string DownloadUrl = "";
        public string AssetName = "";
        public long AssetSize;
        public string Sha256 = "";
        public string ErrorMessage = "";
    }

    /// <summary>
    /// Auto-actualización desde GitHub Releases (AkkuWorld).
    /// Busca la release más nueva (incluidas prereleases beta), compara con
    /// la versión local sin bajar nunca de versión, descarga el .exe,
    /// verifica tamaño y SHA-256 si la release lo publica, reemplaza el
    /// ejecutable actual (el anterior queda como .old y se limpia al
    /// arrancar la versión nueva) y relanza. Los ajustes viven en %AppData%
    /// y no se tocan. Sin conexión o sin releases: error elegante, sin crash.
    /// </summary>
    public static class Updater
    {
        public const string AppName = "DriverNest";
        public const string Repo = "AkkuWorld/DriverNest";
        private const string AssetFileName = "DriverNest.exe";

        public static string CurrentVersionText
        {
            get
            {
                try
                {
                    Assembly asm = Assembly.GetExecutingAssembly();
                    object[] attrs = asm.GetCustomAttributes(
                        typeof(AssemblyInformationalVersionAttribute), false);
                    if (attrs.Length > 0)
                    {
                        string v = ((AssemblyInformationalVersionAttribute)attrs[0])
                            .InformationalVersion;
                        Version parsed = ParseVersion(v);
                        if (parsed != null) return FormatVersion(parsed);
                    }
                    Version av = asm.GetName().Version;
                    if (av != null) return FormatVersion(av);
                }
                catch { }
                return "0.0.0";
            }
        }

        public static string FormatVersion(Version v)
        {
            if (v == null) return "0.0.0";
            return v.Major + "." + v.Minor + "." + Math.Max(0, v.Build);
        }

        /// <summary>Parsea "v0.1.0", "0.1.0-beta", "0.1" a Version; null si no vale.</summary>
        public static Version ParseVersion(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            string s = text.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase) ||
                s.StartsWith("V", StringComparison.OrdinalIgnoreCase))
                s = s.Substring(1);
            int cut = s.IndexOfAny(new char[] { '-', '+', ' ' });
            if (cut >= 0) s = s.Substring(0, cut);
            string[] parts = s.Split('.');
            if (parts.Length == 0 || parts.Length > 4) return null;
            int[] nums = new int[3];
            for (int i = 0; i < parts.Length && i < 3; i++)
            {
                int n;
                if (!int.TryParse(parts[i], NumberStyles.None,
                        CultureInfo.InvariantCulture, out n) || n < 0)
                    return null;
                nums[i] = n;
            }
            if (parts.Length == 1 && nums[0] == 0) return null;
            return new Version(nums[0], nums[1], nums[2]);
        }

        /// <summary>Compara dos versiones en texto: &lt;0, 0, &gt;0.</summary>
        public static int CompareVersions(string a, string b)
        {
            Version va = ParseVersion(a);
            Version vb = ParseVersion(b);
            if (va == null && vb == null) return 0;
            if (va == null) return -1;
            if (vb == null) return 1;
            return va.CompareTo(vb);
        }

        private static string ExePath
        {
            get { return Assembly.GetExecutingAssembly().Location; }
        }

        /// <summary>
        /// Al arrancar: borra el ejecutable anterior (.old) que dejó una
        /// actualización y cualquier descarga a medias (.new).
        /// </summary>
        public static void CleanupOldVersion()
        {
            try
            {
                string exe = ExePath;
                if (string.IsNullOrEmpty(exe)) return;
                DeleteWithRetry(exe + ".old");
                DeleteWithRetry(exe + ".new");
            }
            catch { }
        }

        private static void DeleteWithRetry(string path)
        {
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    if (!File.Exists(path)) return;
                    File.Delete(path);
                    return;
                }
                catch { Thread.Sleep(200); }
            }
        }

        private static HttpWebRequest NewRequest(string url)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
            }
            catch { }
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "AkkuWorld-" + AppName + "-Updater";
            req.Accept = "application/vnd.github+json";
            req.Timeout = 20000;
            req.ReadWriteTimeout = 60000;
            return req;
        }

        /// <summary>
        /// Consulta GitHub Releases. Nunca lanza: cualquier problema vuelve
        /// como Status=Error o NoReleases (repo sin publicar = 404).
        /// </summary>
        public static UpdateInfo CheckForUpdate()
        {
            var info = new UpdateInfo();
            info.CurrentVersion = CurrentVersionText;
            Version current = ParseVersion(info.CurrentVersion);
            try
            {
                string url = "https://api.github.com/repos/" + Repo +
                             "/releases?per_page=30";
                string json;
                try
                {
                    using (WebResponse resp = NewRequest(url).GetResponse())
                    using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        json = reader.ReadToEnd();
                }
                catch (WebException wex)
                {
                    var http = wex.Response as HttpWebResponse;
                    if (http != null && http.StatusCode == HttpStatusCode.NotFound)
                    {
                        info.Status = UpdateCheckStatus.NoReleases;
                        return info;
                    }
                    throw;
                }

                object root = MiniJson.Parse(json);
                var releases = root as List<object>;
                if (releases == null || releases.Count == 0)
                {
                    info.Status = UpdateCheckStatus.NoReleases;
                    return info;
                }

                Version bestOverall = null;
                Version bestWithAsset = null;
                UpdateInfo best = null;

                foreach (object item in releases)
                {
                    var rel = item as Dictionary<string, object>;
                    if (rel == null) continue;
                    if (GetBool(rel, "draft")) continue;
                    Version v = ParseVersion(GetString(rel, "tag_name"));
                    if (v == null) continue;
                    if (bestOverall == null || v > bestOverall) bestOverall = v;

                    // Asset: preferimos el .exe con el nombre de la app.
                    string dl = "", assetName = "", digest = "";
                    long size = 0;
                    var assets = Get(rel, "assets") as List<object>;
                    if (assets != null)
                    {
                        foreach (object aItem in assets)
                        {
                            var asset = aItem as Dictionary<string, object>;
                            if (asset == null) continue;
                            string name = GetString(asset, "name");
                            if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                                continue;
                            bool exact = string.Equals(name, AssetFileName,
                                StringComparison.OrdinalIgnoreCase);
                            if (dl.Length == 0 || exact)
                            {
                                dl = GetString(asset, "browser_download_url");
                                assetName = name;
                                size = GetLong(asset, "size");
                                digest = GetString(asset, "digest");
                                if (exact) break;
                            }
                        }
                    }
                    if (dl.Length == 0) continue;
                    if (bestWithAsset == null || v > bestWithAsset)
                    {
                        bestWithAsset = v;
                        best = new UpdateInfo();
                        best.CurrentVersion = info.CurrentVersion;
                        best.LatestVersion = FormatVersion(v);
                        best.ReleaseName = GetString(rel, "name");
                        best.Notes = GetString(rel, "body");
                        best.DownloadUrl = dl;
                        best.AssetName = assetName;
                        best.AssetSize = size;
                        if (digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                            best.Sha256 = digest.Substring(7).Trim().ToLowerInvariant();
                    }
                }

                if (bestOverall != null && current != null && bestOverall > current &&
                    (bestWithAsset == null || bestWithAsset < bestOverall))
                {
                    info.Status = UpdateCheckStatus.Error;
                    info.LatestVersion = FormatVersion(bestOverall);
                    info.ErrorMessage = L.T(
                        "Hay una versión " + info.LatestVersion +
                        " publicada, pero sin el archivo " + AssetFileName + " para descargar.",
                        "Version " + info.LatestVersion +
                        " is published, but without the " + AssetFileName + " file to download.");
                    return info;
                }

                if (best == null)
                {
                    info.Status = UpdateCheckStatus.NoReleases;
                    return info;
                }

                // Nunca bajar de versión: solo actualiza si es más nueva.
                if (current != null && bestWithAsset <= current)
                {
                    info.Status = UpdateCheckStatus.UpToDate;
                    info.LatestVersion = FormatVersion(bestWithAsset);
                    return info;
                }

                best.Status = UpdateCheckStatus.UpdateAvailable;
                return best;
            }
            catch (Exception ex)
            {
                info.Status = UpdateCheckStatus.Error;
                info.ErrorMessage = ex.Message;
                return info;
            }
        }

        /// <summary>
        /// Descarga el .exe nuevo junto al actual como ".new" y verifica
        /// tamaño y SHA-256 (si la release lo publica). Lanza si falla.
        /// </summary>
        public static string DownloadUpdate(UpdateInfo info)
        {
            string exe = ExePath;
            string dir = Path.GetDirectoryName(exe);
            string target = exe + ".new";
            DeleteWithRetry(target);
            try
            {
                HttpWebRequest req = NewRequest(info.DownloadUrl);
                req.Timeout = 30000;
                req.ReadWriteTimeout = 120000;
                using (WebResponse resp = req.GetResponse())
                using (Stream input = resp.GetResponseStream())
                using (var output = new FileStream(target, FileMode.Create,
                           FileAccess.Write, FileShare.None))
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                        output.Write(buffer, 0, read);
                }

                var file = new FileInfo(target);
                if (file.Length == 0)
                    throw new IOException(L.T("La descarga llegó vacía.",
                                              "The download arrived empty."));
                if (info.AssetSize > 0 && file.Length != info.AssetSize)
                    throw new IOException(L.T(
                        "La descarga no tiene el tamaño esperado (" + file.Length +
                        " de " + info.AssetSize + " bytes). No se instaló nada.",
                        "The download size does not match (" + file.Length +
                        " of " + info.AssetSize + " bytes). Nothing was installed."));
                if (!string.IsNullOrEmpty(info.Sha256))
                {
                    string actual = Sha256Hex(target);
                    if (!string.Equals(actual, info.Sha256,
                            StringComparison.OrdinalIgnoreCase))
                        throw new IOException(L.T(
                            "La huella SHA-256 de la descarga no coincide con la publicada en GitHub. No se instaló nada.",
                            "The download SHA-256 fingerprint does not match the one published on GitHub. Nothing was installed."));
                }
                // Sin marca de origen de internet: que SmartScreen no salte
                // por el archivo recién descargado (el UAC sí puede salir).
                try { File.Delete(target + ":Zone.Identifier"); } catch { }
                return target;
            }
            catch
            {
                try { if (File.Exists(target)) File.Delete(target); } catch { }
                throw;
            }
        }

        private static string Sha256Hex(string path)
        {
            using (var sha = new SHA256Managed())
            using (var fs = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(fs);
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        /// <summary>
        /// Reemplaza el ejecutable actual por el descargado y relanza.
        /// El anterior queda como ".old" (lo limpia el arranque nuevo).
        /// Si algo falla, restaura el anterior y lanza con el motivo.
        /// El llamador debe cerrar la app justo después.
        /// </summary>
        public static void ApplyUpdateAndRelaunch(string downloadedPath)
        {
            string exe = ExePath;
            string old = exe + ".old";
            DeleteWithRetry(old);
            File.Move(exe, old);
            try
            {
                File.Move(downloadedPath, exe);
            }
            catch
            {
                try { File.Move(old, exe); } catch { }
                throw;
            }
            try
            {
                var psi = new ProcessStartInfo();
                psi.FileName = exe;
                psi.WorkingDirectory = Path.GetDirectoryName(exe);
                psi.UseShellExecute = true; // manifiesto requireAdministrator -> UAC
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                // Windows lo bloqueó (SmartScreen/UAC cancelado): volver atrás.
                try
                {
                    File.Delete(exe);
                    File.Move(old, exe);
                }
                catch { }
                throw new IOException(L.T(
                    "Windows no dejó abrir la versión nueva (" + ex.Message +
                    "). Puede ser SmartScreen o que cancelaste el aviso de administrador. Sigues con la versión anterior.",
                    "Windows would not open the new version (" + ex.Message +
                    "). It may be SmartScreen or a cancelled administrator prompt. You are still on the previous version."), ex);
            }
        }

        // ---------- Ayudas JSON ----------

        private static object Get(Dictionary<string, object> obj, string key)
        {
            object value;
            return obj.TryGetValue(key, out value) ? value : null;
        }

        private static string GetString(Dictionary<string, object> obj, string key)
        {
            object value = Get(obj, key);
            return value == null ? "" : value.ToString();
        }

        private static bool GetBool(Dictionary<string, object> obj, string key)
        {
            object value = Get(obj, key);
            return value is bool && (bool)value;
        }

        private static long GetLong(Dictionary<string, object> obj, string key)
        {
            object value = Get(obj, key);
            if (value is double) return (long)(double)value;
            long n;
            return long.TryParse(GetString(obj, key), out n) ? n : 0;
        }
    }

    /// <summary>Parser JSON mínimo (objetos, listas, textos, números, bool, null).</summary>
    internal class MiniJson
    {
        private string _s;
        private int _i;

        public static object Parse(string text)
        {
            var parser = new MiniJson();
            parser._s = text ?? "";
            parser._i = 0;
            object value = parser.ParseValue();
            parser.SkipWs();
            return value;
        }

        private void SkipWs()
        {
            while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++;
        }

        private object ParseValue()
        {
            SkipWs();
            if (_i >= _s.Length) return null;
            char c = _s[_i];
            if (c == '{') return ParseObject();
            if (c == '[') return ParseArray();
            if (c == '"') return ParseString();
            if (c == 't') { Expect("true"); return true; }
            if (c == 'f') { Expect("false"); return false; }
            if (c == 'n') { Expect("null"); return null; }
            return ParseNumber();
        }

        private void Expect(string literal)
        {
            if (_i + literal.Length > _s.Length ||
                string.Compare(_s, _i, literal, 0, literal.Length,
                    StringComparison.Ordinal) != 0)
                throw new FormatException("JSON inválido");
            _i += literal.Length;
        }

        private Dictionary<string, object> ParseObject()
        {
            var obj = new Dictionary<string, object>();
            _i++; // {
            SkipWs();
            if (_i < _s.Length && _s[_i] == '}') { _i++; return obj; }
            while (true)
            {
                SkipWs();
                string key = ParseString();
                SkipWs();
                if (_i < _s.Length && _s[_i] == ':') _i++;
                obj[key] = ParseValue();
                SkipWs();
                if (_i < _s.Length && _s[_i] == ',') { _i++; continue; }
                if (_i < _s.Length && _s[_i] == '}') { _i++; break; }
                break;
            }
            return obj;
        }

        private List<object> ParseArray()
        {
            var list = new List<object>();
            _i++; // [
            SkipWs();
            if (_i < _s.Length && _s[_i] == ']') { _i++; return list; }
            while (true)
            {
                list.Add(ParseValue());
                SkipWs();
                if (_i < _s.Length && _s[_i] == ',') { _i++; continue; }
                if (_i < _s.Length && _s[_i] == ']') { _i++; break; }
                break;
            }
            return list;
        }

        private string ParseString()
        {
            var sb = new StringBuilder();
            _i++; // comilla inicial
            while (_i < _s.Length)
            {
                char c = _s[_i++];
                if (c == '"') break;
                if (c == '\\' && _i < _s.Length)
                {
                    char e = _s[_i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (_i + 4 <= _s.Length)
                            {
                                int code;
                                if (int.TryParse(_s.Substring(_i, 4),
                                        NumberStyles.HexNumber,
                                        CultureInfo.InvariantCulture, out code))
                                    sb.Append((char)code);
                                _i += 4;
                            }
                            break;
                        default: sb.Append(e); break;
                    }
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private double ParseNumber()
        {
            int start = _i;
            while (_i < _s.Length &&
                   "-+0123456789.eE".IndexOf(_s[_i]) >= 0) _i++;
            double value;
            double.TryParse(_s.Substring(start, _i - start),
                NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            return value;
        }
    }
}
