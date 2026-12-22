using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

// Declarar el framework destino es imprescindible: sin esto WPF asume
// compatibilidad antigua e ignora el PerMonitorV2 del manifiesto,
// y Windows escala la ventana como bitmap (se ve pixelada).
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

[assembly: AssemblyTitle("DriverNest")]
[assembly: AssemblyDescription("Actualiza tus drivers desde fuentes oficiales, gratis y sin alarmismo. De AkkuWorld.")]
[assembly: AssemblyCompany("AkkuWorld")]
[assembly: AssemblyProduct("DriverNest")]
[assembly: AssemblyCopyright("AkkuWorld")]
[assembly: ComVisible(false)]
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyFileVersion("0.1.0.0")]
[assembly: AssemblyInformationalVersion("0.1.0-beta")]
