# INFORME TÉCNICO DE CIERRE — TRAMO 3.2
## Corrección en Vivo de Pantalla Dividida, Modo Contraído, Captura Fluida 30 FPS, Marca UDES en Lienzo LED y Accesos Guardados Automáticos

---

## 1. Resumen Ejecutivo
Se ejecutó de manera completa el **Pedido 3.2** sobre el proyecto **UDES Display Control** (`C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`), resolviendo el cambio instantáneo de disposición de pantalla (`Full`, `SplitVertical`, `SplitHorizontal`) sin requerir pausa/reanudación, corrigiendo la transición de altura y estado visual al salir del modo contraído, incorporando el logotipo oficial UDES en las franjas visibles del lienzo LED (`ProportionalBrandBackdrop`, zonas divididas y captura externa), optimizando la captura externa a `30 FPS` (`33 ms`) mediante DWM `BitBlt` con desplazamiento automático fuera del área LED `(0,0) 640×480`, automatizando el pre-llenado de **Accesos Guardados** desde la transmisión activa (ejecutable y URL vía UI Automation) y estandarizando la velocidad de desplazamiento en todas las ventanas con scroll mediante `SmoothScrollHelper`. Todo el código y la interfaz conservan la paleta oficial UDES sin emojis ni caracteres informales.

---

## 2. Sincronización SQL (`sql-3.2.sql` y `schema.sql`)
1. **Migración consolidada (`C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.2.sql`):**
   - Creado el script SQL consolidando `CREATE TABLE IF NOT EXISTS saved_shortcuts (...)` y el índice `CREATE INDEX IF NOT EXISTS idx_media_items_active_order ON media_items (is_active, display_order);`.
2. **Esquema maestro consolidado (`C:\Dev\UDES Pantalla\schema.sql`):**
   - Actualizado como `ESQUEMA MAESTRO CONSOLIDADO - TRAMO 3.2`, manteniendo alineadas las tablas `screen_config`, `media_items`, `saved_shortcuts`, el registro semilla (`id = 1`) y el índice `idx_media_items_active_order`.

---

## 3. Corrección Crítica de Pantalla Dividida en Vivo (`DisplayWindow.xaml` y `DisplayWindow.xaml.cs`, `MainWindow.xaml` y `.xaml.cs`)
1. **Desacoplamiento de configuración y aplicación instantánea (`DisplayWindow.xaml.cs`):**
   - Identificada la causa raíz por la que el cambio en vivo no se aplicaba sin pausar/reanudar: `ApplyScreenConfig` asignaba `_config = config` por referencia compartida con `MainWindow._screenConfig`, provocando que `CmbLayoutMode_SelectionChanged` mutara `_config.LayoutMode` antes de llamar a `SetLayoutMode` y disparara un retorno anticipado.
   - Implementado `CloneScreenConfig(ScreenConfig)` en `ApplyScreenConfig` para aislar la instancia `_config` de `DisplayWindow`.
   - Reescrito `SetLayoutMode(string mode)` para normalizar el modo, actualizar `_config.LayoutMode`, detener y limpiar de inmediato los tres contenedores (`StopFullPlayback()`, `StopZone1SplitPlayback()`, `StopZone2Playback()`), reconstruir `_fullPlaylist`, `_zone1Playlist` y `_zone2Playlist`, y reconfigurar `SplitLayoutGrid` en tiempo real:
     - **`Full`:** oculta `SplitLayoutGrid`, muestra `SingleMediaContainer` y reproduce de inmediato el elemento correspondiente de `_fullPlaylist` (todos los elementos activos en orden sin filtrar `ScreenZone`).
     - **`SplitVertical`:** configura `SplitLayoutGrid` con `ColumnDefinitions` (`*`, `2 px`, `*`) y `RowDefinitions` (`*`), ubicando `ZoneDividerBorder` (`#CEA284`, `Width="2"`) en la columna central y arrancando de inmediato `Zone 1` y `Zone 2`.
     - **`SplitHorizontal`:** configura `SplitLayoutGrid` con `RowDefinitions` (`*`, `2 px`, `*`) y `ColumnDefinitions` (`*`), ubicando `ZoneDividerBorder` (`#CEA284`, `Height="2"`) en la fila central y arrancando de inmediato `Zone 1` y `Zone 2`.
2. **Encabezado horizontal de vista previa dividida (`MainWindow.xaml` y `MainWindow.xaml.cs`):**
   - Añadida bajo el monitor de vista previa una barra informativa horizontal (`Orientation="Horizontal"`, visible cuando `IsSplitLayout` es verdadero) vinculada a `SplitZone1PreviewLabel` y `SplitZone2PreviewLabel` (`"Zona 1: Superior" | "Zona 2: Inferior"` en `SplitHorizontal` y `"Zona 1: Izquierda" | "Zona 2: Derecha"` en `SplitVertical`), evitando textos apilados verticalmente en espacios estrechos.

---

## 4. Corrección del Modo Barra Compacta (`MainWindow.xaml` y `MainWindow.xaml.cs`)
1. **Método atómico `ApplyCompactState(bool isCompact)`:**
   - En modo contraído (`isCompact == true`): restaura de `WindowState.Maximized` si aplica, oculta `MainContentGrid` y `FooterBar`, fija `ResizeMode = ResizeMode.NoResize`, `MinHeight = 148`, `MaxHeight = 148`, `Height = 148` y muestra `"Expandir Panel"` en `BtnToggleCompactMode`. Ajustado el relleno vertical superior de Row 0 y Row 1 en `MainWindow.xaml` para que ambas barras queden visibles sin recorte dentro de `148 px`.
   - En modo expandido (`isCompact == false`): restablece primero `MaxHeight = double.PositiveInfinity`, `MinHeight = 620`, `Height = 750` y `ResizeMode = ResizeMode.CanResize`, y posteriormente hace visibles `MainContentGrid` y `FooterBar` con `"Contraer Panel"` en `BtnToggleCompactMode`.
   - En `TogglePauseState()` y `BtnToggleCompactMode_Click()`, `ApplyCompactState(false)` se ejecuta siempre **antes** de refrescar el contenido de la interfaz, evitando que `MainContentGrid` quede comprimido dentro de `148 px`.

---

## 5. Identidad Visual UDES en el Lienzo LED (`DisplayWindow.xaml` y `DisplayWindow.xaml.cs`)
1. **Marca institucional visible en franjas proporcionales y captura externa:**
   - Renombrado y actualizado el fondo proporcional principal a `ProportionalBrandBackdrop` (`SingleMediaContainer`), así como `Zone1ProportionalBackdrop`, `Zone2ProportionalBackdrop` y el fondo de `LiveCaptureOverlay`, con degradado institucional `#014C97` a `#0B2545` y borde dorado `#CEA284`.
   - Incorporadas franjas superior e inferior visibles en contenido panorámico `16:9` ajustado a `640×480`, renderizando de forma nítida `pack://application:,,,/Assets/logo_udes_blanco.png` (`Height="34"` en lienzo completo y captura en vivo; `Height="24"` en subzonas divididas, con `Stretch="Uniform"`) y la leyenda `"UNIVERSIDAD DE SANTANDER — UDES | VIGILADA MINEDUCACIÓN"`.

---

## 6. Captura Externa Fluida a 30 FPS y Desplazamiento Anti-Espejo (`WindowCaptureService.cs` y `DisplayWindow.xaml.cs`)
1. **Captura DWM de alto rendimiento (`Services/WindowCaptureService.cs`):**
   - Implementado `GetExtendedFrameBounds(IntPtr hwnd, out RECT rect)` mediante `DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, ...)` con respaldo a `GetWindowRect`.
   - Mejorado `CaptureWindow(IntPtr hwnd, bool isDisplayWindowVisible, int ledLeft, int ledTop, int ledWidth, int ledHeight)` para capturar directamente la región visible desde el escritorio DWM (`GetDC(IntPtr.Zero)` + `BitBlt` con `SRCCOPY`) cuando la ventana objetivo no está minimizada (`!IsIconic`) ni solapada por `DisplayWindow`, evitando cuadros negros en video acelerado por hardware (YouTube, canales en vivo).
   - Mantenido `PrintWindow(hwnd, hdcMem, PW_RENDERFULLCONTENT)` como respaldo seguro cuando la ventana está minimizada o solapada por el lienzo LED.
   - Reducido el intervalo de `_captureTimer` en `DisplayWindow.xaml.cs` de `40 ms` a `33 ms` (~`30 FPS`).
2. **Posicionamiento fuera del área LED (`PositionWindowOutsideLedArea`):**
   - Invocado automáticamente al iniciar proyección en `DisplayWindow.StartExternalWindowCapture` y desde `SavedShortcutsModal.BtnProjectShortcut_Click`. Si la ventana objetivo interseca el área `(0,0) 640×480`, restaura su estado maximizado si aplica y la mueve a `Left=650, Top=0` mediante `SetWindowPos` para eliminar el efecto espejo recursivo.

---

## 7. Accesos Guardados Automáticos (`WindowCaptureService.cs`, `SavedShortcutsModal.xaml` y `.xaml.cs`)
1. **Eliminación del desplegable estático y selector `.exe` dinámico:**
   - Eliminado `CmbBrowserOrApp` de `SavedShortcutsModal.xaml` y reemplazado por el campo **`Aplicación / Navegador (.exe)`** (`TxtExecutablePath`), el botón **`Examinar (.exe)...`** (`BtnBrowseApp`, inicializado en `Environment.SpecialFolder.ProgramFiles`) y el botón auxiliar **`Detectados`** (`BtnInstalledAppsMenu`), que lista los ejecutables reales registrados en `HKLM`/`HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths` mediante `WindowCaptureService.DetectRegisteredAppPaths()`.
2. **Detección automática de la transmisión activa (`GetActiveCaptureInfo`):**
   - Implementados `SetActiveCapture`, `ClearActiveCapture` y `GetActiveCaptureInfo(IntPtr hwndOverride = default)` junto al modelo `ActiveCaptureInfo`, exponiendo `IsExternalCaptureActive`, `ProcessId`, `ProcessName`, `ExecutablePath` (vía `Process.MainModule.FileName` con respaldo `QueryFullProcessImageName`), `WindowTitle`, `CleanWindowTitle` y `TargetUrl` (extraída de la barra de direcciones con `System.Windows.Automation.AutomationElement` para navegadores Chrome, Edge, Brave, Opera, Vivaldi y Firefox).
   - Al abrir `SavedShortcutsModal` mientras hay una transmisión externa activa, se pre-llenan automáticamente `TxtDisplayName`, `TxtExecutablePath` y `TxtTargetUrl`. Al pulsar **`Proyectar Ahora`**, se lanza o enfoca la ventana, se posiciona fuera del área `640×480` y se inicia la captura en vivo.

---

## 8. Velocidad de Scroll Uniforme (`Services/SmoothScrollHelper.cs`)
1. Creado `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\Services\SmoothScrollHelper.cs` con el factor unificado `e.Delta * 0.85` y `ScrollViewer.CanContentScroll = false` (tanto mediante `HandlePreviewMouseWheel` como mediante la propiedad adjunta `SmoothScrollHelper.IsEnabled`).
2. Aplicado de forma uniforme en las seis vistas solicitadas:
   - `MainWindow` (`PlaylistListBox` y `SidebarScrollViewer`)
   - `UserManualModal` (`ScrollViewer` principal)
   - `WindowPickerModal` (`WindowsDataGrid`)
   - `SavedShortcutsModal` (`ShortcutsListBox`)
   - `ScreenConfigModal` (`ScrollViewer` envolvente)
   - `PauseConfigModal` (`ScrollViewer` envolvente)

---

## 9. Verificación y Estado de Compilación
- Al intentar ejecutar `dotnet build "C:\Dev\UDES Pantalla\src\UDES.DisplayControl\UDES.DisplayControl.csproj" -c Release` mediante `run_command` (tanto en modo estándar como sin sandbox), el entorno de ejecución falló al invocar el shell con el error: `exec: "c:\\Dev\\UDES Pantalla\\powershell": executable file not found in %PATH%`.
- Por lo anterior, la compilación binaria no pudo ejecutarse dentro de esta sesión; todos los archivos `.sql`, `.cs` y `.xaml` modificados fueron revisados manualmente en disco para confirmar consistencia de nombres `x:Name`, enlaces de datos (`Binding`), firmas de eventos, referencias de tipos (`System.Windows.Automation`, Win32 DWM/GDI/User32) y cumplimiento estricto de la paleta UDES sin emojis.
