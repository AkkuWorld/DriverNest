using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace DriverNest
{
    public class DriverInfo : INotifyPropertyChanged
    {
        public string DeviceName { get; set; }
        public string Provider { get; set; }
        public string Version { get; set; }
        public DateTime? Date { get; set; }
        public string DeviceClass { get; set; }
        public string InfName { get; set; }
        public bool Signed { get; set; }
        public string Signer { get; set; }
        public string DeviceId { get; set; }

        public string DateText
        {
            get { return Date.HasValue ? Date.Value.ToString("yyyy-MM-dd") : "—"; }
        }

        public string SignedText
        {
            get
            {
                if (Signed)
                    return string.IsNullOrWhiteSpace(Signer) ? L.T("Firmado ✓", "Signed ✓") : L.T("Firmado ✓ ", "Signed ✓ ") + Signer;
                return L.T("Sin firma", "Unsigned");
            }
        }

        /// <summary>Reemite los textos calculados tras cambiar de idioma en caliente.</summary>
        public void RefreshLanguage() { OnPropertyChanged("SignedText"); }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChangedEventHandler h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }
    }

    public enum UpdateKind
    {
        Recommended,
        Optional
    }

    public class DriverUpdate : INotifyPropertyChanged
    {
        private bool _selected;
        private string _status;

        public string Title { get; set; }
        private string _description;
        public string DescriptionEs { get; set; }
        public string DescriptionEn { get; set; }
        public string Description
        {
            get
            {
                if (DescriptionEs != null || DescriptionEn != null)
                    return L.English ? (DescriptionEn ?? DescriptionEs ?? "")
                                     : (DescriptionEs ?? DescriptionEn ?? "");
                return _description ?? "";
            }
            set { _description = value; }
        }
        public UpdateKind Kind { get; set; }
        public long SizeBytes { get; set; }
        /// <summary>Objeto COM IUpdate (solo modo real); null en simulación.</summary>
        public object ComUpdate { get; set; }

        public bool Selected
        {
            get { return _selected; }
            set
            {
                if (_selected == value) return;
                _selected = value;
                OnPropertyChanged("Selected");
            }
        }

        public string Status
        {
            get { return _status ?? ""; }
            set
            {
                _status = value;
                OnPropertyChanged("Status");
            }
        }

        public string KindText
        {
            get
            {
                return Kind == UpdateKind.Recommended
                    ? L.T("Recomendada", "Recommended")
                    : L.T("Opcional", "Optional");
            }
        }

        public string SizeText
        {
            get
            {
                if (SizeBytes <= 0) return "";
                double mb = SizeBytes / 1048576.0;
                if (mb >= 1) return mb.ToString("0.0") + " MB";
                return Math.Max(1, SizeBytes / 1024) + " KB";
            }
        }

        /// <summary>Reemite los textos calculados tras cambiar de idioma en caliente.</summary>
        public void RefreshLanguage()
        {
            OnPropertyChanged("KindText");
            OnPropertyChanged("Description");
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChangedEventHandler h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }
    }

    public class HistoryEntry
    {
        public DateTime When { get; set; }
        public string Title { get; set; }
        public string Result { get; set; }
        public string BackupFolder { get; set; }

        public string Line
        {
            get
            {
                return When.ToString("yyyy-MM-dd HH:mm") + "  ·  " + Title + "  ·  " + Result;
            }
        }
    }

    public class VendorLink
    {
        public string Name { get; set; }
        public string Url { get; set; }
        public string ReasonEs { get; set; }
        public string ReasonEn { get; set; }
        /// <summary>Motivo en el idioma actual (se resuelve al leer, no al escanear).</summary>
        public string Reason
        {
            get { return L.English ? (ReasonEn ?? ReasonEs ?? "") : (ReasonEs ?? ReasonEn ?? ""); }
        }
    }

    public class ScanResult
    {
        public List<DriverInfo> Drivers = new List<DriverInfo>();
        public List<VendorLink> Vendors = new List<VendorLink>();
        public string ComputerMaker = "";
        public string ComputerModel = "";
        public string Error = "";
    }

    /// <summary>Paquete del almacén de drivers (Driver Store), estilo DriverStore Explorer.</summary>
    public class DriverPackage : INotifyPropertyChanged
    {
        private bool _selected;
        private string _status;

        public string PublishedName { get; set; }   // oemXX.inf
        public string OriginalName { get; set; }    // nombre original del INF
        public string Provider { get; set; }
        public string ClassName { get; set; }
        public string Version { get; set; }
        public DateTime? Date { get; set; }
        public long SizeBytes { get; set; }
        public bool InUse { get; set; }             // usado por un dispositivo presente
        public string UsedBy { get; set; }          // dispositivos que lo usan
        public bool IsOldDuplicate { get; set; }    // versión antigua de un paquete repetido

        /// <summary>Clases donde un error deja el equipo sin red/pantalla/disco.</summary>
        public bool IsCriticalClass
        {
            get
            {
                string c = (ClassName ?? "").ToUpperInvariant();
                return c == "NET" || c == "DISPLAY" || c == "HDC" ||
                       c == "SCSIADAPTER" || c == "SYSTEM" || c == "USB" ||
                       c.Contains("NETWORK") || c.Contains("DISPLAY") ||
                       c.Contains("STORAGE") || c.Contains("SCSI");
            }
        }

        /// <summary>
        /// Protegido = en uso por un dispositivo presente. Nunca se puede
        /// marcar ni desinstalar, ni con /force: así no se deshabilita el equipo.
        /// </summary>
        public bool IsProtected { get { return InUse; } }
        public bool CanSelect { get { return !IsProtected; } }

        public bool Selected
        {
            get { return _selected && CanSelect; }
            set
            {
                bool v = value && CanSelect;
                if (_selected == v) return;
                _selected = v;
                OnPropertyChanged("Selected");
            }
        }

        public string Status
        {
            get { return _status ?? ""; }
            set { _status = value; OnPropertyChanged("Status"); }
        }

        public string Title
        {
            get
            {
                string t = string.IsNullOrWhiteSpace(OriginalName) ? PublishedName : OriginalName;
                return t + "   ·   " + PublishedName;
            }
        }

        public string MetaText
        {
            get
            {
                var parts = new System.Collections.Generic.List<string>();
                if (!string.IsNullOrWhiteSpace(Provider)) parts.Add(Provider);
                if (!string.IsNullOrWhiteSpace(ClassName)) parts.Add(ClassName);
                if (!string.IsNullOrWhiteSpace(Version)) parts.Add("v" + Version);
                if (Date.HasValue) parts.Add(Date.Value.ToString("yyyy-MM-dd"));
                if (SizeBytes > 0) parts.Add(SizeText);
                return string.Join("  ·  ", parts.ToArray());
            }
        }

        public string SizeText
        {
            get
            {
                if (SizeBytes <= 0) return "";
                double mb = SizeBytes / 1048576.0;
                if (mb >= 1) return mb.ToString("0.0") + " MB";
                return Math.Max(1, SizeBytes / 1024) + " KB";
            }
        }

        public string StateText
        {
            get
            {
                if (InUse)
                    return L.T("En uso · protegido", "In use · protected") +
                           (string.IsNullOrWhiteSpace(UsedBy) ? "" : ": " + UsedBy);
                if (IsOldDuplicate)
                    return L.T("Versión antigua · no usado", "Old version · not in use");
                return L.T("No usado", "Not in use");
            }
        }

        public string BadgeText
        {
            get
            {
                if (InUse) return L.T("Protegido", "Protected");
                if (IsOldDuplicate) return L.T("Antiguo", "Old");
                if (IsCriticalClass) return L.T("Crítico", "Critical");
                return L.T("Libre", "Unused");
            }
        }

        public void RefreshLanguage()
        {
            OnPropertyChanged("StateText");
            OnPropertyChanged("BadgeText");
            OnPropertyChanged("MetaText");
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChangedEventHandler h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }
    }
}
