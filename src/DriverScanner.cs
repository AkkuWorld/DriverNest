using System;
using System.Collections.Generic;
using System.Management;

namespace DriverNest
{
    /// <summary>
    /// Inventario de drivers instalados vía WMI (Win32_PnPSignedDriver) y
    /// detección de fabricante/GPU para enlaces oficiales.
    /// </summary>
    public static class DriverScanner
    {
        public static ScanResult Scan()
        {
            if (Program.Simulate) return SimulateScan();

            var result = new ScanResult();
            try
            {
                using (var searcher = new ManagementObjectSearcher(
                    "SELECT DeviceName, DriverProviderName, DriverVersion, DriverDate, DeviceClass, InfName, IsSigned, Signer, DeviceID FROM Win32_PnPSignedDriver"))
                {
                    foreach (ManagementObject mo in searcher.Get())
                    {
                        string name = GetString(mo, "DeviceName");
                        if (string.IsNullOrWhiteSpace(name)) continue;
                        var d = new DriverInfo();
                        d.DeviceName = name.Trim();
                        d.Provider = GetString(mo, "DriverProviderName");
                        d.Version = GetString(mo, "DriverVersion");
                        d.DeviceClass = GetString(mo, "DeviceClass");
                        d.InfName = GetString(mo, "InfName");
                        d.Signer = GetString(mo, "Signer");
                        d.DeviceId = GetString(mo, "DeviceID");
                        object signed = mo["IsSigned"];
                        d.Signed = signed != null && Convert.ToBoolean(signed);
                        string rawDate = GetString(mo, "DriverDate");
                        if (!string.IsNullOrWhiteSpace(rawDate))
                        {
                            try { d.Date = ManagementDateTimeConverter.ToDateTime(rawDate); }
                            catch { d.Date = null; }
                        }
                        result.Drivers.Add(d);
                    }
                }
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
            }

            result.Drivers.Sort(delegate(DriverInfo a, DriverInfo b)
            {
                int c = string.Compare(a.DeviceClass ?? "", b.DeviceClass ?? "", StringComparison.OrdinalIgnoreCase);
                if (c != 0) return c;
                return string.Compare(a.DeviceName ?? "", b.DeviceName ?? "", StringComparison.OrdinalIgnoreCase);
            });

            DetectComputer(result);
            result.Vendors = BuildVendorLinks(result);
            return result;
        }

        private static string GetString(ManagementObject mo, string property)
        {
            try
            {
                object v = mo[property];
                return v == null ? "" : v.ToString().Trim();
            }
            catch { return ""; }
        }

        private static void DetectComputer(ScanResult result)
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT Manufacturer, Model FROM Win32_ComputerSystem"))
                {
                    foreach (ManagementObject mo in searcher.Get())
                    {
                        result.ComputerMaker = GetString(mo, "Manufacturer");
                        result.ComputerModel = GetString(mo, "Model");
                        break;
                    }
                }
            }
            catch { }
        }

        private static bool Contains(string text, string needle)
        {
            return text != null && text.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static List<VendorLink> BuildVendorLinks(ScanResult result)
        {
            var links = new List<VendorLink>();
            bool nvidia = false, amd = false, intel = false;

            foreach (DriverInfo d in result.Drivers)
            {
                string all = (d.DeviceName ?? "") + " " + (d.Provider ?? "");
                bool isDisplay = Contains(d.DeviceClass, "DISPLAY");
                if (isDisplay && Contains(all, "NVIDIA")) nvidia = true;
                if (isDisplay && (Contains(all, "AMD") || Contains(all, "Radeon") || Contains(all, "Advanced Micro Devices"))) amd = true;
                if (Contains(all, "Intel")) intel = true;
            }

            if (nvidia)
                links.Add(new VendorLink { Name = "NVIDIA", Url = "https://www.nvidia.com/download/index.aspx", ReasonEs = "GPU NVIDIA detectada", ReasonEn = "NVIDIA GPU detected" });
            if (amd)
                links.Add(new VendorLink { Name = "AMD", Url = "https://www.amd.com/en/support/download/drivers.html", ReasonEs = "GPU AMD detectada", ReasonEn = "AMD GPU detected" });
            if (intel)
                links.Add(new VendorLink { Name = "Intel", Url = "https://www.intel.com/content/www/us/en/support/detect.html", ReasonEs = "Hardware Intel detectado", ReasonEn = "Intel hardware detected" });

            string maker = result.ComputerMaker ?? "";
            if (Contains(maker, "ASUS"))
                links.Add(new VendorLink { Name = "ASUS / MyASUS", Url = "https://www.asus.com/support/download-center/", ReasonEs = "Equipo ASUS", ReasonEn = "ASUS computer" });
            else if (Contains(maker, "Dell"))
                links.Add(new VendorLink { Name = "Dell SupportAssist", Url = "https://www.dell.com/support/home", ReasonEs = "Equipo Dell", ReasonEn = "Dell computer" });
            else if (Contains(maker, "HP") || Contains(maker, "Hewlett"))
                links.Add(new VendorLink { Name = "HP Support Assistant", Url = "https://support.hp.com/drivers", ReasonEs = "Equipo HP", ReasonEn = "HP computer" });
            else if (Contains(maker, "Lenovo"))
                links.Add(new VendorLink { Name = "Lenovo Vantage", Url = "https://support.lenovo.com/drivers", ReasonEs = "Equipo Lenovo", ReasonEn = "Lenovo computer" });
            else if (Contains(maker, "MSI") || Contains(maker, "Micro-Star"))
                links.Add(new VendorLink { Name = "MSI", Url = "https://www.msi.com/support/download", ReasonEs = "Equipo MSI", ReasonEn = "MSI computer" });
            else if (Contains(maker, "Acer"))
                links.Add(new VendorLink { Name = "Acer", Url = "https://www.acer.com/support/drivers-and-manuals", ReasonEs = "Equipo Acer", ReasonEn = "Acer computer" });
            else if (Contains(maker, "Gigabyte"))
                links.Add(new VendorLink { Name = "GIGABYTE", Url = "https://www.gigabyte.com/Support", ReasonEs = "Equipo GIGABYTE", ReasonEn = "GIGABYTE computer" });

            links.Add(new VendorLink
            {
                Name = "Windows Update",
                Url = "ms-settings:windowsupdate-optionalupdates",
                ReasonEs = "Drivers opcionales de Microsoft", ReasonEn = "Optional drivers from Microsoft"
            });
            return links;
        }

        private static ScanResult SimulateScan()
        {
            var r = new ScanResult();
            r.ComputerMaker = "ASUSTeK COMPUTER INC.";
            r.ComputerModel = "ROG STRIX G15DK (simulación)";
            r.Drivers.Add(Sim("NVIDIA GeForce RTX 4060", "NVIDIA", "32.0.15.6636", "2024-12-05", "DISPLAY", "oem42.inf", true, "Microsoft Windows Hardware Compatibility Publisher"));
            r.Drivers.Add(Sim("Intel(R) Wi-Fi 6 AX200 160MHz", "Intel", "23.90.0.2", "2024-10-17", "NET", "oem18.inf", true, "Microsoft Windows Hardware Compatibility Publisher"));
            r.Drivers.Add(Sim("Realtek High Definition Audio", "Realtek Semiconductor Corp.", "6.0.9700.1", "2024-06-11", "MEDIA", "oem7.inf", true, "Microsoft Windows Hardware Compatibility Publisher"));
            r.Drivers.Add(Sim("AMD Chipset Driver", "Advanced Micro Devices, Inc.", "6.10.17.152", "2024-09-02", "SYSTEM", "oem31.inf", true, "Microsoft Windows Hardware Compatibility Publisher"));
            r.Drivers.Add(Sim("Bluetooth Device (RFCOMM Protocol TDI)", "Microsoft", "10.0.26100.1", "2006-06-21", "BLUETOOTH", "bth.inf", true, "Microsoft Windows"));
            r.Drivers.Add(Sim("USB Root Hub (USB 3.0)", "Microsoft", "10.0.26100.1", "2006-06-21", "USB", "usbhub3.inf", true, "Microsoft Windows"));
            r.Drivers.Add(Sim("Dispositivo de ejemplo sin firma", "Ejemplo", "1.0.0.0", "2023-01-15", "HIDCLASS", "oem99.inf", false, ""));
            r.Vendors = BuildVendorLinks(r);
            return r;
        }

        private static DriverInfo Sim(string name, string provider, string version, string date, string cls, string inf, bool signed, string signer)
        {
            return new DriverInfo
            {
                DeviceName = name,
                Provider = provider,
                Version = version,
                Date = DateTime.Parse(date),
                DeviceClass = cls,
                InfName = inf,
                Signed = signed,
                Signer = signer,
                DeviceId = "SIMULATED"
            };
        }
    }
}
