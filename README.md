<p align="center">
  <img src="assets/logo.png" width="120" alt="DriverNest">
</p>

<h1 align="center">DriverNest</h1>

<p align="center">
  <strong>Tus drivers, en su nido y al día.</strong><br>
  Actualiza los drivers de tu PC desde fuentes oficiales. Gratis, sin cuentas y sin alarmismo.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Estado-Beta-orange?style=for-the-badge" alt="Beta">
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?style=for-the-badge" alt="Windows 10 y 11">
  <img src="https://img.shields.io/badge/Precio-Gratis-2ea44f?style=for-the-badge" alt="Gratis">
  <a href="https://paypal.me/akkuworld"><img src="https://img.shields.io/badge/Donar-PayPal-00457C?style=for-the-badge" alt="Donar con PayPal"></a>
</p>

> ⚠️ **DriverNest 0.1.0 está en beta temprana.** Funciona, pero seguimos puliéndola. Si algo falla, cuéntanoslo en Issues.

## ¿Qué es DriverNest?

Muchos «actualizadores de drivers» escanean tu PC, te asustan con decenas de drivers «desactualizados» y te cobran una suscripción por arreglarlo. DriverNest hace lo contrario:

- Busca actualizaciones **solo en Windows Update**, la fuente oficial de Microsoft.
- Si no hay nada nuevo, te lo dice claro: **«Tu equipo está bien»**.
- Instala **solo lo que tú marques**, una actualización cada vez.
- Antes de tocar nada crea un **punto de restauración** y una **copia de tus drivers** (ambos con interruptor: activados por defecto, desactivables).
- Para GPU y equipo te enlaza al **fabricante oficial** (NVIDIA, AMD, Intel, ASUS…).
- **Gratis**, sin cuentas, sin suscripción y sin publicidad. Las donaciones son voluntarias y no bloquean ninguna función.

## Características

- 🔍 **Inventario completo** de drivers instalados: dispositivo, proveedor, versión, fecha, categoría y firma, con buscador y filtro por categoría.
- ✅ **Actualizaciones reales** vía Windows Update Agent, separadas en recomendadas y opcionales.
- 🛟 **Copia previa opcional:** punto de restauración + exportación de drivers con `pnputil` a `Documentos\Proyectos\DriverNest\Copias`. Cada uno tiene su interruptor en la pestaña Actualizaciones, activado por defecto; si lo desactivas, no se hace.
- 🕘 **Historial** de lo instalado y desinstalado, con fecha y resultado.
- ↩️ **Reversión guiada:** accesos directos al Administrador de dispositivos, Restaurar sistema y tu carpeta de copias, con instrucciones paso a paso.
- 🏭 **Enlaces oficiales del fabricante** según el hardware detectado.
- 🗑️ **Desinstalar del almacén** (estilo DriverStore Explorer): lista los paquetes `oemXX.inf` con proveedor, clase, versión, fecha y tamaño; marca antiguos/no usados y desinstala uno, varios o todos los seguros de un tirón. Los drivers **en uso están protegidos** y no se pueden quitar, ni forzando. Antes exporta los paquetes a la carpeta de copias para poder reinstalarlos. ⚠️ **Desinstala bajo tu propio riesgo.**
- 🌐 **Español / English** con selector de idioma; se recuerda entre aperturas.
- ⟳ **Auto-actualización:** el símbolo junto a la versión, abajo a la izquierda, busca en GitHub y, si hay una versión más nueva, la descarga e instala sola sin que tengas que ir a GitHub.
- 🧪 **Modo simulación** (`DriverNest.exe --simulate`) con datos de ejemplo para probar la interfaz sin tocar nada real.

## Descarga

Descarga `DriverNest.exe` desde la sección **Releases** de este repositorio y ejecútalo. No necesita instalación.

## Paso a paso

1. Ejecuta `DriverNest.exe` y acepta el aviso de administrador (UAC).
2. En **«1 · Tus drivers»** revisa qué tienes instalado.
3. En **«2 · Actualizaciones»** pulsa **«Buscar actualizaciones»**.
4. Si Windows Update no ofrece nada, verás **«Tu equipo está bien»**. No hay nada que hacer, y eso es buena noticia.
5. Si hay actualizaciones, marca solo las que quieras y pulsa **«Instalar seleccionadas»**. Primero se crea el punto de restauración y la copia de drivers (si dejaste sus interruptores activados); luego se instala una a una con su progreso.
6. En **«3 · Fabricantes»** tienes los enlaces oficiales para tu GPU y tu equipo.
7. En **«4 · Desinstalar»** puedes limpiar paquetes viejos del almacén: marca uno, varios, los antiguos o todos los seguros y pulsa **«Desinstalar seleccionados»**. Los que están en uso salen como **Protegido** y no se pueden marcar. ⚠️ **Desinstala bajo tu propio riesgo.**
8. En **«Historial»** queda registrado lo instalado y desinstalado, y cómo revertirlo.

## Avisos importantes

- **Administrador:** la aplicación pide elevación al abrir (aviso UAC); instalar drivers y crear puntos de restauración lo requiere.
- **SmartScreen:** el ejecutable no está firmado, así que Windows puede mostrar el aviso de SmartScreen la primera vez: «Más información» → «Ejecutar de todas formas».
- **Más nuevo no siempre es mejor.** Las actualizaciones opcionales no son obligatorias; instálalas solo si resuelven algo o el fabricante lo recomienda. En portátiles, el driver del fabricante del equipo suele ser preferible al genérico.
- DriverNest no crea, modifica ni redistribuye drivers de terceros: todo viene de Microsoft o del fabricante oficial.

## Preguntas frecuentes

**¿Es gratis de verdad?**
Sí. Sin cuentas, sin suscripción y sin funciones bloqueadas. Si te sirve y quieres apoyar, toda donación es bienvenida: https://paypal.me/akkuworld

**¿Por qué no encuentra tantos drivers «desactualizados» como otras apps?**
Porque no inventa problemas. Solo muestra lo que Windows Update ofrece de verdad para tu equipo. Que un driver sea de 2006 (muchos de Microsoft lo son) no significa que esté mal.

**¿Qué pasa si un driver nuevo da problemas?**
En la pestaña Historial tienes la guía: Administrador de dispositivos → Propiedades → Controlador → Revertir al controlador anterior, o Restaurar sistema con el punto creado antes de instalar (si estaba activado). También queda la copia exportada de tus drivers (si estaba activada).

**¿Necesito internet?**
Para buscar e instalar actualizaciones, sí. El inventario de drivers funciona sin conexión.

**¿Desinstalar drivers puede dejar mi equipo sin red o pantalla?**
Los paquetes que están en uso por un dispositivo presente salen como **Protegidos** y DriverNest no permite marcarlos ni desinstalarlos, ni con la opción Forzar. Aun así: ⚠️ **desinstala bajo tu propio riesgo**, deja activados el punto de restauración y la copia previa, y revisa la lista antes de confirmar.

**¿Puedo probarla sin riesgo?**
Sí: `DriverNest.exe --simulate` abre la interfaz con datos de ejemplo y no instala nada real.

## Compilación

Requiere Windows con .NET Framework 4.8. Desde la raíz del repositorio:

```bat
mkdir dist
csc @build.rsp
```

El resultado es `dist\DriverNest.exe`.

## Estructura

- `src\` — código fuente (C# / WPF).
- `assets\` — icono y logos.
- `build.rsp`, `app.manifest` — compilación y manifiesto.

---

<p align="center">
  Hecho por <strong>AkkuWorld</strong> 🪺 — un pequeño grupo creando aplicaciones gratuitas y útiles.<br>
  <a href="https://github.com/AkkuWorld">GitHub</a> · <a href="https://www.instagram.com/akkuworld.app/">Instagram</a> · <a href="https://paypal.me/akkuworld">Donaciones</a>
</p>
