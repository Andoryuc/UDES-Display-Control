# UDES Display Control — Sistema de Gestión y Transmisión Continua para Pantalla LED Institucional

![C#](https://img.shields.io/badge/C%23-.NET%208-239120?style=flat-square)
![WPF](https://img.shields.io/badge/UI-WPF%20Desktop-014C97?style=flat-square)
![SQLite](https://img.shields.io/badge/Database-SQLite%203-003B57?style=flat-square)
![Win32 API](https://img.shields.io/badge/Win32%20API-user32%20%7C%20gdi32%20%7C%20kernel32-0B2545?style=flat-square)
![OS](https://img.shields.io/badge/OS-Windows%2010%2F11%20x64-0078D6?style=flat-square)
![Version](https://img.shields.io/badge/Version-v3.8.0-CEA284?style=flat-square)
![License](https://img.shields.io/badge/License-MIT-1E293B?style=flat-square)

Sistema de escritorio en **C# / .NET 8 (WPF)** desarrollado para gestionar y transmitir contenido multimedia y aplicaciones en vivo hacia la pantalla LED gigante de la **Universidad de Santander (UDES)**. Reemplaza al software heredado *LEDStudio V12.60*, eliminando el doble guardado manual, los fallos del modo pausa, la pérdida de configuración en reinicios y la complejidad operativa diaria.

![Pantalla LED institucional en el campus de la Universidad de Santander (UDES)](docs/media/pantalla-led-udes.jpg)

---

## Características Principales (Versión 3.8.0)

### 1. Arquitectura de Doble Ventana Desacoplada
- **`MainWindow`:** Panel administrativo compacto adaptable desde resoluciones de `1024×768`, con vista previa proporcional en vivo, selector rápido de diseño y posicionamiento automático que evita solapar el área de proyección LED.
- **`DisplayWindow`:** Lienzo de emisión sin bordes (`WindowStyle="None"`) en negro puro (`#000000`) libre de superposiciones institucionales o textos parásitos, preparado para captura directa por tarjeta emisora (*Sending Card*) mediante coordenadas físicas exactas en píxeles (`PerMonitorV2` + `SetWindowPos`).

### 2. Calibración UDES Inmutable con Desbloqueo Seguro
- Parámetros calibrados en campo bloqueados por defecto (`LockScreenArea = 1`): **Pantalla 1**, `X: 0`, `Y: 250`, `321×241` píxeles físicos.
- Protección contra edición accidental en `ScreenConfigModal` y bloqueo estricto de arrastre (`DragMove`) sobre `DisplayWindow`.
- Casilla explícita **"Permitir cambiar área de pantalla (desbloquear valores calibrados)"** para tareas de mantenimiento o migración a **Pantalla 2 Extendida (`Windows + P`)**, junto con restauración en un clic a la calibración oficial UDES.

### 3. Gestión Multimedia Completa y Productividad
- Soporte nativo para imágenes (`.jpg`, `.jpeg`, `.png`), animaciones (`.gif` por fotogramas) y video (`.mp4`), con recorte/zoom por ítem (`CropAdjustModal`) y catálogo de transiciones corporativas (`Fundido Suave`, `Deslizar Izquierda/Derecha/Arriba/Abajo`, `Zoom Sutil`, `Corte Directo` y `Aleatoria`).
- Copia automática opcional hacia `%LocalAppData%\UDES Display Control\Media\` con política de retención configurable (`0`, `7`, `15` o `30` días).
- Persistencia inmediata sin botón de guardar mediante **SQLite 3** (`udes_pantalla.db`) y respaldo espejo en **JSON** (`playlist_config.json`).
- Selección múltiple con casillas para acciones en lote, inserción directa debajo del ítem seleccionado en la lista, reordenamiento por `Drag & Drop` con auto-scroll suave y emisión continua durante pausas mediante imagen institucional configurable (`PauseConfigModal`).

### 4. Transmisión Externa en Vivo (60 FPS) y Pantalla Dividida (`50/50`)
- Captura directa de ventanas de navegadores y aplicaciones externas mediante Win32 API (`PrintWindow` con `PW_RENDERFULLCONTENT` y respaldo `BitBlt`), compatible con diseño **Completo** (`Full`) y **Pantalla Dividida** (`SplitVertical` / `SplitHorizontal` 50/50).
- Soporte de **doble transmisión externa simultánea** (dos aplicaciones en Zona 1 y Zona 2) o combinación de una aplicación externa con el carrusel multimedia UDES.
- **Accesos Guardados** (`SavedShortcutsModal`) para abrir rápidamente plataformas web o ejecutables frecuentes, y botón **"Ocultar Ventana"** que desplaza la ventana capturada fuera del área visible (`-32000, -32000`) sin minimizarla para impedir que los navegadores congelen el renderizado, restaurándola automáticamente al detener la captura o cerrar la aplicación.

### 5. Operación Autónoma 24/7 y Compatibilidad Windows 10 / RustDesk
- Prevención de suspensión del equipo y apagado de monitor mediante `SetThreadExecutionState`.
- Instancia única garantizada (`Mutex` + `EventWaitHandle`) e integración en bandeja del sistema (`NotifyIcon`) para segundo plano continuo sin bloquear la pantalla.
- Autoinicio configurable en el registro de Windows (`HKCU\...\Run`), registro de fallos en `%LocalAppData%\UDES Display Control\error_log.txt`, **Modo Compatibilidad Gráfica (`RenderMode.SoftwareOnly`)** para entornos Windows 10 o sesiones remotas con RustDesk, y **Manual de Uso tipo libro** (`UserManualModal`) integrado en la interfaz.

### 6. Instalador Portátil Autocontenido (`AppPayload.zip`)
- Compilación del programa principal como carpeta autocontenida completa (`PublishSingleFile=false`) para garantizar la presencia física de todas las bibliotecas nativas junto al ejecutable (incluida `UIAutomationProvider.dll`) y evitar errores de extracción en `%TEMP%\.net\`.
- Empaquetado en `AppPayload.zip` como recurso embebido dentro de `UDES.DisplayControl.Installer.exe`, un asistente paso a paso en archivo único portátil que instala o actualiza la aplicación en `%LocalAppData%\UDES Display Control\` sin borrar la base de datos ni la carpeta `Media\`.

---

## Arquitectura y Stack Tecnológico

| Capa | Tecnología | Descripción en el Proyecto |
| :--- | :--- | :--- |
| **Interfaz (Frontend)** | `XAML / WPF (.NET 8)` | `MainWindow`, `DisplayWindow` y 7 ventanas modales (`ScreenConfigModal`, `SettingsModal`, `WindowPickerModal`, `SavedShortcutsModal`, `PauseConfigModal`, `CropAdjustModal`, `UserManualModal`). |
| **Lógica de Negocio (Backend)** | `C# 12 / .NET 8 (win-x64)` | Servicios modulares en `UDES.DisplayControl.Services`: `AppPaths`, `BrandAssetService`, `DatabaseService`, `MediaRetentionService`, `ModalLayoutHelper`, `SmoothScrollHelper`, `StartupRegistryService`, `WindowCaptureService`. |
| **Persistencia** | `SQLite 3 + JSON` | `Microsoft.Data.Sqlite` (`8.0.8`) con migraciones incrementales seguras y respaldo automático en `playlist_config.json`. |
| **Integración con el SO** | `Win32 API (P/Invoke)` | Llamadas nativas a `user32.dll`, `gdi32.dll` y `kernel32.dll` para posicionamiento exacto DPI, captura de ventanas sin foco, prevención de suspensión y bandeja del sistema. |
| **Empaquetado e Instalación** | `UDES.DisplayControl.Installer` | Instalador WPF en archivo único con extracción de `AppPayload.zip` vía `System.IO.Compression.ZipFile`, creación de accesos directos y registro de desinstalación. |

---

## Estructura del Repositorio

```text
UDES Pantalla/
├── README.md
├── LICENSE
├── .gitignore
├── UDES.DisplayControl.sln
├── src/
│   ├── UDES.DisplayControl/
│   │   ├── UDES.DisplayControl.csproj
│   │   ├── App.xaml / App.xaml.cs
│   │   ├── Assets/
│   │   │   ├── app_icon.ico
│   │   │   ├── escudo_udes.png
│   │   │   ├── logo_udes_blanco.png
│   │   │   ├── logo_udes_color.png
│   │   │   └── Extract-BrandAssets.ps1
│   │   ├── Models/
│   │   │   ├── MediaItem.cs
│   │   │   ├── SavedShortcut.cs
│   │   │   └── ScreenConfig.cs
│   │   ├── Services/
│   │   │   ├── AppPaths.cs
│   │   │   ├── BrandAssetService.cs
│   │   │   ├── DatabaseService.cs
│   │   │   ├── MediaRetentionService.cs
│   │   │   ├── ModalLayoutHelper.cs
│   │   │   ├── SmoothScrollHelper.cs
│   │   │   ├── StartupRegistryService.cs
│   │   │   └── WindowCaptureService.cs
│   │   └── Views/
│   │       ├── CropAdjustModal.xaml / .cs
│   │       ├── DisplayWindow.xaml / .cs
│   │       ├── MainWindow.xaml / .cs
│   │       ├── PauseConfigModal.xaml / .cs
│   │       ├── SavedShortcutsModal.xaml / .cs
│   │       ├── ScreenConfigModal.xaml / .cs
│   │       ├── SettingsModal.xaml / .cs
│   │       ├── UserManualModal.xaml / .cs
│   │       └── WindowPickerModal.xaml / .cs
│   └── UDES.DisplayControl.Installer/
│       ├── UDES.DisplayControl.Installer.csproj
│       ├── App.xaml / App.xaml.cs
│       └── MainWindow.xaml / MainWindow.xaml.cs
├── database/
│   └── schema.sql
├── scripts/
│   └── compilar-release.ps1
├── releases/                                     (ignorado en Git; generado localmente)
│   ├── ejecutable/
│   └── instalador/
└── docs/
    ├── referencias/
    │   └── manual-de-marca-udes.pdf
    ├── media/
    │   └── pantalla-led-udes.jpg
    ├── informe-final/
    └── bitacora/
        ├── 01-nucleo-y-ejecutable/
        ├── 02-transiciones-y-miniaturas/
        ├── 03-identidad-udes-y-produccion/
        └── 04-preparacion-repositorio/
```

---

## Instalación y Compilación desde Código Fuente

### Requisitos
- **Sistema operativo:** Windows 10 / Windows 11 (arquitectura `x64`).
- **SDK:** [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

### Compilación en Desarrollo
Puede abrir [UDES.DisplayControl.sln](UDES.DisplayControl.sln) directamente en Visual Studio 2022 o compilar por línea de comandos desde la raíz del repositorio:

```powershell
dotnet build UDES.DisplayControl.sln -c Release
```

### Generar el Instalador Oficial (Release v3.8.0)
El repositorio incluye el script portable [scripts/compilar-release.ps1](scripts/compilar-release.ps1), que automatiza la publicación autocontenida de `UDES.DisplayControl`, la verificación de `UIAutomationProvider.dll`, la compresión de `AppPayload.zip` y la compilación del instalador único:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\compilar-release.ps1 -OpenFolder
```

> **Nota sobre distribución:** El instalador compilado `UDES.DisplayControl.Installer.exe` (~222.5 MiB / ~233 MB decimales) y el paquete intermedio `AppPayload.zip` (~68.0 MiB) están excluidos del historial de Git mediante [.gitignore](.gitignore) para respetar los límites de tamaño de GitHub. Para usuarios finales, el ejecutable del instalador se distribuye a través de **GitHub Releases (`v3.8.0`)**.

---

## Operación Rápida y Calibración de Pantalla LED

1. **Calibración Protegida UDES:** Al iniciar por primera vez, el sistema configura automáticamente la salida en **Pantalla 1**, posición `X: 0`, `Y: 250` y resolución física `321×241` con el bloqueo de área activo (`lock_screen_area = 1`) para evitar desplazamientos accidentales frente a la *Sending Card*.
2. **Uso en Pantalla Extendida (`Windows + P`):** Si la controladora LED se conecta como segunda pantalla en modo *Extender*, abra **Configurar Área**, marque **"Permitir cambiar área de pantalla (desbloquear valores calibrados)"**, seleccione el monitor de salida correspondiente y desactive la casilla al terminar.
3. **Resolución de Pantalla Negra en Windows 10 / RustDesk:** Si al conectarse remotamente por RustDesk o en un controlador gráfico heredado el lienzo de vista previa o emisión se observa en negro, abra **Configuración** y active **"Modo compatibilidad gráfica (activar si se ve pantalla negra en Windows 10 o RustDesk)"**. Esta opción conmuta el motor WPF a `RenderMode.SoftwareOnly` de forma inmediata y persiste el ajuste entre reinicios.

---

## Historial de Versiones (Bitácora Técnica)

La evolución completa del sistema, junto con sus pedidos técnicos, informes de cierre y scripts SQL incrementales, está documentada en `docs/bitacora/`:

- **Tramo 1 — Núcleo y Ejecutable ([docs/bitacora/01-nucleo-y-ejecutable/](docs/bitacora/01-nucleo-y-ejecutable/)):** Arquitectura inicial de doble ventana (`MainWindow` + `DisplayWindow`), persistencia en SQLite + JSON, corrección de errores de arranque WPF y primer ejecutable funcional.
- **Tramo 2 — Transiciones y Miniaturas ([docs/bitacora/02-transiciones-y-miniaturas/](docs/bitacora/02-transiciones-y-miniaturas/)):** Telemetría en tiempo real, miniaturas visuales, catálogo de transiciones, recorte/zoom por ítem, modo pausa y ordenamiento por arrastre.
- **Tramo 3 — Identidad UDES y Producción ([docs/bitacora/03-identidad-udes-y-produccion/](docs/bitacora/03-identidad-udes-y-produccion/)):** Extracción de activos desde [docs/referencias/manual-de-marca-udes.pdf](docs/referencias/manual-de-marca-udes.pdf), captura Win32 a 60 FPS, pantalla dividida 50/50, doble transmisión externa, ocultado sin pausar, calibración UDES inmutable, manual de uso integrado e instalador portátil con `AppPayload.zip`.
- **Tramo 4 — Preparación de Repositorio ([docs/bitacora/04-preparacion-repositorio/](docs/bitacora/04-preparacion-repositorio/)):** Reorganización integral del código fuente, creación de [UDES.DisplayControl.sln](UDES.DisplayControl.sln), consolidación de [database/schema.sql](database/schema.sql), script portable de compilación, limpieza de residuos de prueba y documentación para publicación en GitHub.

---

## Autoría, Créditos Académicos y Licencia

- **Autor:** Andrés Felipe Castilla Caselles (`01251151011`)
- **Programa:** Ingeniería en Ciencias de la Computación e Inteligencia Artificial
- **Institución:** Universidad de Santander (UDES) — `CC-Q`
- **Licencia:** Distribuido bajo la licencia **MIT**. Consulte [LICENSE](LICENSE) para más detalles.
