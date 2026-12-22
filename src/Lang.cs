using System;
using System.IO;

namespace DriverNest
{
    /// <summary>
    /// Idioma de la interfaz: español (por defecto) o inglés.
    /// La elección se recuerda en %AppData%\DriverNest\language.txt.
    /// </summary>
    public static class L
    {
        private static bool? _english;

        public static bool English
        {
            get
            {
                if (_english == null) _english = Load();
                return _english.Value;
            }
        }

        public static string Code { get { return English ? "en" : "es"; } }

        /// <summary>Devuelve el texto en el idioma elegido.</summary>
        public static string T(string spanish, string english)
        {
            return English ? english : spanish;
        }

        public static void SetEnglish(bool english)
        {
            _english = english;
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DriverNest");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "language.txt"), english ? "en" : "es");
            }
            catch { }
        }

        private static bool Load()
        {
            try
            {
                string env = Environment.GetEnvironmentVariable("DRIVERNEST_LANGUAGE");
                if (!string.IsNullOrWhiteSpace(env))
                    return env.Trim().StartsWith("en", StringComparison.OrdinalIgnoreCase);
                string path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "DriverNest", "language.txt");
                if (File.Exists(path))
                    return File.ReadAllText(path).Trim().StartsWith("en", StringComparison.OrdinalIgnoreCase);
            }
            catch { }
            return false; // español por defecto
        }
    }
}
