# INFORME TÉCNICO DE CIERRE — TRAMO 3.4
## Prioridad Visual de Modales, Programa Abierto en Pantalla Dividida 50/50, Selector de Pantalla de Salida, Ícono Oficial y Asistente Instalador USB

---

## 1. Resumen Ejecutivo
Se ejecutó de manera completa el **Pedido 3.4** sobre el proyecto principal **UDES Display Control** (`C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`) y se creó el proyecto instalador nativo paso a paso **UDES Display Control Installer** (`C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\`), conservando la estética institucional formal de la Universidad de Santander (UDES) (`#014C97`, `#0B2545`, `#CEA284`, `#F8FAFC`, `#FFFFFF`, `#1E293B` y `#991B1B`), sin emojis y sin conflictos de espacios de nombres entre WPF (`System.Windows`) y WindowsForms / GDI+ (`System.Windows.Forms` / `System.Drawing`).

---

## 2. Sincronización SQL (`sql-3.4.sql`)
- Creado el archivo [sql-3.4.sql](file:///C:/Dev/UDES%20Pantalla/Tramos/Tramo-3.0-Manual-y-Autoinicio/sql/sql-3.4.sql) indicando explícitamente `-- Sin cambios de esquema en Tramo 3.4`.

---

## 3. Metadatos Institucionales y Generación de Ícono Oficial (`.ico`)
1. **[UDES.DisplayControl.csproj](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/UDES.DisplayControl.csproj):**
   - Configurados los metadatos de autoría y corporación:
     - `<Company>Universidad de Santander (UDES) — CCQ</Company>`
     - `<Authors>Andrés Felipe Castilla Caselles — CCQ</Authors>`
     - `<Copyright>Andrés Felipe Castilla Caselles | Ingeniería en Ciencias de la Computación e Inteligencia Artificial (UDES) | CCQ</Copyright>`
   - Configurado `<ApplicationIcon>Assets\app_icon.ico</ApplicationIcon>`, agregado `<Resource Include="Assets\*.ico" />` y actualizada la condición del target `EnsureOfficialUdesBrandAssets` para validar la existencia de `Assets\app_icon.ico`.
   - Conservados `<Using Remove="System.Windows.Forms" />` y `<Using Remove="System.Drawing" />` para prevenir colisiones globales de tipos con WPF.
2. **[Extract-BrandAssets.ps1](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Assets/Extract-BrandAssets.ps1):**
   - Ampliado `UdesBitmapProcessor` con `SaveMultiResIcon(Bitmap shieldSource, string icoOutputPath)` para generar `Assets\app_icon.ico` multi-resolución (`32×32`, `64×64` y `128×128`) sobre fondo azul institucional `#014C97` con borde dorado `#CEA284` a partir de `Assets\escudo_udes.png`, replicándolo también en `$AppOutputDir\Assets\app_icon.ico`.
3. **[BrandAssetService.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/BrandAssetService.cs):**
   - Agregados `EnsureOfficialAppIconFile(...)` y `WriteMultiResolutionIco(...)` (con los tamaños `32×32`, `64×64` y `128×128` sobre `#014C97` y borde `#CEA284`), invocados desde `EnsureAssetsAvailable()`.
   - Actualizado `CreateInstitutionalTrayIcon()` para priorizar la carga de `Assets\app_icon.ico` cuando está disponible o generar el ícono con borde `#CEA284` y fondo `#014C97`.

---

## 4. Corrección de Prioridad Visual de Ventanas Modales
1. **[DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs):**
   - Implementado el método público `SetTemporaryBehindModals(bool behind)` junto al estado interno `_isBehindModals`:
     - Cuando `behind == true`, desactiva `this.Topmost = false;`.
     - Cuando `behind == false`, restablece `this.Topmost = true;` si `this.IsVisible && _isMonitorVisible`.
   - En `ApplyWindowCoordinates()`, `Topmost` se asigna como `!_isBehindModals` para evitar que actualizaciones en vivo desde modales devuelvan la ventana LED al frente mientras el diálogo permanece abierto.
2. **[MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs):**
   - Implementado el helper `ShowModalSafely(Window modal)` que invoca `_displayWindow?.SetTemporaryBehindModals(true)` antes de `modal.ShowDialog()` y `_displayWindow?.SetTemporaryBehindModals(false)` en un bloque `finally`.
   - Aplicado `ShowModalSafely(modal)` en las aperturas de `ScreenConfigModal`, `PauseConfigModal`, `WindowPickerModal`, `SavedShortcutsModal`, `UserManualModal` y `CropAdjustModal`.

---

## 5. Programa Abierto en Pantalla Dividida 50/50
1. **[DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs):**
   - Actualizados `StartLiveWindowCapture(...)` y `StartExternalWindowCapture(IntPtr hwnd, string processName, string title, int targetZone = 0)` con el parámetro `targetZone` (`0` = Pantalla Completa 100%, `1` = Zona 1 50%, `2` = Zona 2 50%).
   - Cuando `targetZone == 0`, `LiveCaptureOverlay` se acopla en `RootCanvas` ocupando el 100% del lienzo.
   - Cuando `targetZone == 1` o `targetZone == 2`:
     - Se activa `SplitLayoutGrid` (usando `SplitVertical` si `_config.LayoutMode == "Full"`, o manteniendo la orientación dividida configurada).
     - Se reubica `LiveCaptureOverlay` mediante `AttachLiveCaptureOverlayTo(...)` dentro de `Zone1Host` o `Zone2Host` según corresponda, mientras la otra mitad continúa reproduciendo en bucle la lista institucional de anuncios UDES (con respaldo hacia `_allPlaylist` si la zona publicitaria no tenía elementos asignados explícitamente).
   - Añadido `SetCaptureTargetZone(int targetZone)` para cambiar dinámicamente la zona de captura externa en vivo, y ajustadas `StopExternalWindowCapture(...)`, `UpdatePlaylist(...)`, `NextItem()`, `PlayPrevious()`, `MarkPlayingItems()`, `UpdatePauseVisuals()` y `GetTelemetry()` para soportar operación mixta 50/50.
2. **[WindowPickerModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/WindowPickerModal.xaml) y [WindowPickerModal.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/WindowPickerModal.xaml.cs):**
   - Agregado el selector `Proyectar captura en:` (`CmbCaptureTargetZone`) con las opciones:
     - `"Pantalla Completa (100%)"` (`0`)
     - `"Zona 1 — Mitad Izquierda / Superior (50%)"` (`1`)
     - `"Zona 2 — Mitad Derecha / Inferior (50%)"` (`2`)
   - Expuesta la propiedad `SelectedTargetZone` y parámetro inicial en el constructor.
3. **[MainWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml) y [MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs):**
   - Agregado el selector `Proyectar captura en:` (`CmbCaptureTargetZone`) en el panel derecho debajo de `Disposición de Pantalla:`, sincronizado con `WindowPickerModal`, `SavedShortcutsModal` y con cambio en tiempo real mediante `CmbCaptureTargetZone_SelectionChanged`.

---

## 6. Selector de Pantalla / Monitor de Salida Destino
1. **[ScreenConfigModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/ScreenConfigModal.xaml):**
   - Incorporado en la parte superior el selector `Pantalla / Monitor de Salida Destino` (`CmbOutputMonitor`) antes de las coordenadas manuales X/Y.
2. **[ScreenConfigModal.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/ScreenConfigModal.xaml.cs):**
   - Implementados `MonitorOutputOption`, `LoadConnectedMonitors()` y `CmbOutputMonitor_SelectionChanged(...)` usando calificación explícita `System.Windows.Forms.Screen.AllScreens` (sin `using System.Windows.Forms;` global para evitar conflictos con WPF).
   - Lista cada pantalla detectada como `Pantalla 1 (Principal)` o `Pantalla N (Salida Externa / LED)` junto a su resolución y coordenadas (`Bounds.Width × Bounds.Height`, `X, Y`), rellenando automáticamente `TxtStartX` (`Bounds.Left`) y `TxtStartY` (`Bounds.Top`) al seleccionarla.

---

## 7. Proyecto Instalador Nativo Paso a Paso (`UDES.DisplayControl.Installer`)
Creado el proyecto WPF .NET 8 en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\`:
- **[UDES.DisplayControl.Installer.csproj](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl.Installer/UDES.DisplayControl.Installer.csproj):**
  - Configurado con `<OutputType>WinExe</OutputType>`, `<TargetFramework>net8.0-windows</TargetFramework>`, `<UseWPF>true</UseWPF>`, `<UseWindowsForms>true</UseWindowsForms>`, `<ApplicationIcon>..\UDES.DisplayControl\Assets\app_icon.ico</ApplicationIcon>`, `<Using Remove="System.Windows.Forms" />`, `<Using Remove="System.Drawing" />` y metadatos oficiales UDES / CCQ.
  - Empaqueta `..\..\Ejecutable\UDES.DisplayControl.exe` (`LogicalName="UDES.DisplayControl.exe"`), `app_icon.ico` (`LogicalName="app_icon.ico"`) y los recursos visuales UDES (`escudo_udes.png`, `logo_udes_blanco.png`, `logo_udes_color.png`).
- **[App.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl.Installer/App.xaml) y [App.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl.Installer/App.xaml.cs):**
  - Estilos institucionales UDES y soporte para desinstalación mediante el argumento `--uninstall`.
- **[MainWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl.Installer/MainWindow.xaml) y [MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl.Installer/MainWindow.xaml.cs):**
  - **Paso 1 — Bienvenida y Autoría:** Presentación formal de **UDES Display Control**, escudo institucional y créditos completos de **Andrés Felipe Castilla Caselles — Ingeniería en Ciencias de la Computación e Inteligencia Artificial (Universidad de Santander - UDES) | CCQ**.
  - **Paso 2 — Destino y Opciones del Sistema:** Ruta editable (por defecto `%LocalAppData%\UDES Display Control`, con botones para `%LocalAppData%`, `C:\Program Files\UDES Display Control` y selector de carpeta mediante `System.Windows.Forms.FolderBrowserDialog`), y casillas marcadas por defecto para `"Crear acceso directo en el Escritorio"` y `"Configurar inicio automático al encender Windows"`.
  - **Paso 3 — Instalación en Progreso:** Barra de progreso y registro de acciones extrayendo `UDES.DisplayControl.exe` y `app_icon.ico`, creando accesos directos `.lnk` con `WScript.Shell` COM (`Type.GetTypeFromProgID("WScript.Shell")`), configurando `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` y registrando la aplicación en `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\UDESDisplayControl` (`DisplayName`, `Publisher = "Andrés Felipe Castilla Caselles — UDES / CCQ"`, `InstallLocation`, `DisplayIcon`, `UninstallString`).
  - **Paso 4 — Finalización:** Resumen de instalación, casilla marcada `"Iniciar UDES Display Control ahora"` y botón `"Finalizar"`.

---

## 8. Verificación de Espacios de Nombres y Estado de Compilación
- **Revisión estática de conflictos WPF vs WindowsForms / System.Drawing:**
  - Verificado que tanto `UDES.DisplayControl.csproj` como `UDES.DisplayControl.Installer.csproj` mantienen `<Using Remove="System.Windows.Forms" />` y `<Using Remove="System.Drawing" />`.
  - Verificado que `ScreenConfigModal.xaml.cs` califica explícitamente `System.Windows.Forms.Screen` y `System.Windows.Controls.SelectionChangedEventArgs`; que `UDES.DisplayControl.Installer\MainWindow.xaml.cs` califica `System.Windows.Forms.FolderBrowserDialog`, `System.Windows.Forms.DialogResult`, `System.Windows.Controls.Border` y `System.Windows.Controls.TextBlock`; y que `BrandAssetService.cs` califica explícitamente `System.Drawing.Color`, `System.Drawing.Pen`, `System.Drawing.FontStyle`, `System.Drawing.Imaging.*` y `System.Windows.Application`.
- **Estado de ejecución en terminal:**
  - Al intentar ejecutar comandos en consola mediante `run_command` (`dotnet --version`), el entorno devolvió `exec: "c:\\Dev\\UDES Pantalla\\powershell": executable file not found in %PATH%` tanto en modo sandbox como con bypass, por lo que no fue posible ejecutar `dotnet build` / `dotnet publish` ni `Extract-BrandAssets.ps1` dentro de esta sesión automatizada.
  - Para generar `app_icon.ico`, actualizar `Ejecutable\UDES.DisplayControl.exe` y compilar ambos ejecutables en una terminal local de Windows:
    1. Compilar y publicar `src\UDES.DisplayControl\UDES.DisplayControl.csproj` (el target `EnsureOfficialUdesBrandAssets` ejecutará `Extract-BrandAssets.ps1` para generar `Assets\app_icon.ico`) y copiar el ejecutable resultante a `C:\Dev\UDES Pantalla\Ejecutable\UDES.DisplayControl.exe`.
    2. Compilar y publicar `src\UDES.DisplayControl.Installer\UDES.DisplayControl.Installer.csproj` como autocontenido (`--self-contained`) para empaquetar `UDES.DisplayControl.exe` y `app_icon.ico` en el instalador USB.
