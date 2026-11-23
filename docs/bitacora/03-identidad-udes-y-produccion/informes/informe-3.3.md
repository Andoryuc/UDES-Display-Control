# INFORME TÉCNICO DE CIERRE — TRAMO 3.3
## Corrección de Captura Aislada de Ventana, Z-Index de Marca UDES, Vista Dividida Limpia y Altura de Barra Compacta

---

## 1. Resumen Ejecutivo
Se ejecutó de manera completa el **Pedido 3.3** sobre **UDES Display Control** (`C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`), mediante ediciones directas y limpias por archivo sin alterar el funcionamiento existente de `SmoothScrollHelper`, la vista previa en `WindowPickerModal`, el pre-llenado automático en `SavedShortcutsModal`, la persistencia SQLite/JSON ni la estética institucional formal UDES.

---

## 2. Sincronización SQL (`sql-3.3.sql`)
- Creado el archivo `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.3.sql` indicando explícitamente `-- Sin cambios de esquema en Tramo 3.3`, conservando sin modificaciones el esquema maestro vigente en `udes_pantalla.db` y `schema.sql`.

---

## 3. Captura Aislada de Ventana y Apertura Sin Redimensionamiento Brusco
1. **`Services/WindowCaptureService.cs`:**
   - Agregado `using System.Windows.Media;` y declarados los P/Invoke `GetClientRect` (`user32.dll`) y `GetDeviceCaps` (`gdi32.dll`).
   - En `CaptureWindow(IntPtr hwnd, ...)`:
     - Valida el manejador con `IsHandleValid(hwnd)` y restaura la ventana únicamente si está minimizada mediante `RestoreIfMinimized(hwnd)` (`IsIconic(hwnd)` -> `ShowWindow(hwnd, SW_RESTORE)`).
     - Utiliza **siempre como método principal** `CaptureViaPrintWindow(hwnd)` invocando `PrintWindow(hwnd, hdcMem, PW_RENDERFULLCONTENT)` (`PW_RENDERFULLCONTENT = 2`, con respaldo `0`) sobre un bitmap del tamaño obtenido con `GetWindowRect` (y respaldo `GetClientRect`), extrayendo exclusivamente la superficie de la ventana objetivo sin capturar el escritorio.
     - Implementado `IsBitmapCompletelyBlack(BitmapSource)` para verificar mediante muestreo de filas y columnas si todos los píxeles RGB son `0`.
     - **Solo si** el resultado de `PrintWindow` es nulo o completamente negro, ejecuta el respaldo `CaptureScreenRegionBitBlt(hwnd)` aplicando el factor DPI real obtenido desde `VisualTreeHelper.GetDpi(Application.Current.MainWindow)` (`GetMainWindowDpiScale()`) cuando existe virtualización GDI entre `HORZRES`/`VERTRES` y `DESKTOPHORZRES`/`DESKTOPVERTRES`.
   - Actualizado `PositionWindowOutsideLedArea(...)` para delegar en `RestoreIfMinimized(hwnd)`, eliminando las llamadas a `IsZoomed` y `SetWindowPos` que des-maximizaban o movían bruscamente ventanas ya abiertas.
2. **`Views/SavedShortcutsModal.xaml.cs`:**
   - En `BtnProjectShortcut_Click`, reemplazadas las llamadas a `PositionWindowOutsideLedArea(...)` por `WindowCaptureService.RestoreIfMinimized(...)` antes de `FocusWindow(...)`, evitando redimensionamientos o desplazamientos bruscos cuando el navegador ya se encuentra abierto.

---

## 4. Z-Index Estricto de Marca UDES y Pantalla Dividida `50/50` Limpia (`Views/DisplayWindow.xaml` y `Views/DisplayWindow.xaml.cs`)
1. **`SingleMediaContainer` (`Views/DisplayWindow.xaml`):**
   - Asignado `Panel.ZIndex="0"` a `ProportionalBrandBackdrop`, `Panel.ZIndex="10"` a `PlaybackContainer`, `DisplayImage` y `DisplayVideo`, y `Panel.ZIndex="20"` a `EmptyPlaylistOverlay`.
   - Eliminadas las franjas de texto superior e inferior y el logotipo central de `ProportionalBrandBackdrop`; se dejó exclusivamente el degradado institucional `#014C97` → `#0B2545`, un filete interior fino de `1 px` en `#CEA284` y la marca de agua discreta `ImgFullBackdropLogo` en la esquina inferior derecha (`Height="18"`, `Opacity="0.45"`, `Margin="0,0,10,8"`).
2. **`SplitLayoutGrid` y `LiveCaptureOverlay` (`Views/DisplayWindow.xaml`):**
   - En `Zone1ProportionalBackdrop` y `Zone2ProportionalBackdrop`, eliminados los textos y logotipos duplicados de cada mitad; dejado únicamente el fondo limpio `#0B2545` con `Panel.ZIndex="0"`.
   - Asignado `Panel.ZIndex="10"` a `Zone1PlaybackContainer`, `Zone1DisplayImage`, `Zone1DisplayVideo`, `Zone2PlaybackContainer`, `Zone2DisplayImage` y `Zone2DisplayVideo`; `Panel.ZIndex="15"` a `ZoneDividerBorder` (`#CEA284`, `2 px`); y `Panel.ZIndex="20"` a `Zone1EmptyOverlay` y `Zone2EmptyOverlay`.
   - En `LiveCaptureOverlay`, asignado `Panel.ZIndex="0"` a las barras de fondo y `Panel.ZIndex="10"` a `LiveWindowCaptureImage`.
3. **`Views/DisplayWindow.xaml.cs`:**
   - Actualizado `LoadOfficialBrandLogos()` eliminando las asignaciones de los controles suprimidos (`ImgFullBackdropLogoBottom`, `ImgZone1BackdropLogo`, `ImgZone1BackdropLogoBottom`, `ImgZone2BackdropLogo`, `ImgZone2BackdropLogoBottom`), manteniendo `ImgFullBackdropLogo`, los escudos institucionales y los logotipos de `LiveCaptureOverlay`.

---

## 5. Ocultamiento del Selector de Zona en `Full`, Altura Compacta Completa y Centrado Inicial
1. **`Models/MediaItem.cs`:**
   - Añadida la propiedad `[JsonIgnore] public bool ShowZoneSelector` con notificación `OnPropertyChanged()` para controlar la visibilidad por tarjeta del selector `Zona 1 / Zona 2`.
2. **`Views/MainWindow.xaml`:**
   - Vinculada la visibilidad del contenedor del selector `Zona:` dentro de `PlaylistListBox.ItemTemplate` a `{Binding ShowZoneSelector, Converter={StaticResource BoolToVis}}`.
   - Ajustados sutilmente los márgenes verticales de las filas superiores (`Padding="18,7"` en el encabezado y `Margin="14,5,14,4"`, `Padding="10,4"` en la barra de acciones) para asegurar que ambas filas del `WrapPanel` entren holgadamente al contraer.
3. **`Views/MainWindow.xaml.cs`:**
   - Implementado `SyncMediaItemsZoneSelectorVisibility()` e invocado en `LoadInitialData()`, `AddFilesToPlaylist(...)` y `CmbLayoutMode_SelectionChanged(...)` para ocultar el selector `Zona:` en modo `"Pantalla Completa (Zona Única)"` (`Full`) y mostrarlo únicamente en `SplitVertical` o `SplitHorizontal`.
   - Actualizado `ApplyCompactState(bool isCompact)` para fijar `MinHeight = 195`, `MaxHeight = 195` y `Height = 195` cuando `isCompact == true`, dejando visibles al 100% las dos filas de botones (`Agregar Archivos`, `Accesos Guardados`, `Detener Transmisión Externa`, etc.).
   - Actualizado `Window_Loaded(...)` para centrar exactamente la ventana dentro de `SystemParameters.WorkArea` (`Left = Math.Max(workArea.Left, workArea.Left + (workArea.Width - currentWidth) / 2.0)` y `Top = Math.Max(workArea.Top, workArea.Top + (workArea.Height - currentHeight) / 2.0)`).

---

## 6. Verificación y Estado de Compilación
- Al intentar ejecutar comandos de terminal mediante `run_command` (`dotnet --version`), el entorno devolvió el error de infraestructura: `exec: "c:\\Dev\\UDES Pantalla\\powershell": executable file not found in %PATH%`, impidiendo ejecutar `dotnet build` dentro de esta sesión.
- Todos los archivos `.sql`, `.cs` y `.xaml` modificados fueron revisados íntegramente en disco confirmando consistencia de nombres `x:Name`, enlaces de datos (`Binding`), firmas P/Invoke (`user32.dll` / `gdi32.dll` / `dwmapi.dll`), referencias de tipos (`System.Windows.Media.VisualTreeHelper`, `FormatConvertedBitmap`) y preservación intacta de `SmoothScrollHelper`, `WindowPickerModal`, pre-llenado de `SavedShortcutsModal`, persistencia SQLite/JSON y estilo UDES.
