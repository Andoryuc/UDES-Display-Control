# INFORME TÉCNICO DE CIERRE — TRAMO 3.8
## Estabilidad Total Windows 10 (ZIP en Instalador), Calibración UDES Inmutable (X:0, Y:250 — 321×241) con Check de Desbloqueo, Adaptación a 1024×768, Inserción Debajo del Seleccionado, Auto-Scroll, Doble Transmisión Externa y Ocultado sin Pausar

---

## 1. Resumen Ejecutivo
Se ejecutó de forma integral el **Pedido 3.8** sobre **UDES Display Control** (`C:\Dev\UDES Pantalla\src\UDES.DisplayControl\` y `C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\`), conservando la paleta oficial UDES (`#014C97`, `#0B2545`, `#CEA284`, `#F8FAFC`, `#FFFFFF`, `#1E293B`, `#991B1B`), cero emojis, el lienzo LED `#000000` puro sin logos, el almacenamiento permanente `%LocalAppData%\UDES Display Control\` y los metadatos de autoría **Andrés Felipe Castilla Caselles — Ingeniería en Ciencias de la Computación e Inteligencia Artificial (UDES) | CC-Q**.

---

## 2. Sincronización SQL y Modelos (`sql-3.8.sql`, `schema.sql`, `DatabaseService.cs`, `ScreenConfig.cs`, `MediaItem.cs`)
1. **Migración incremental [sql-3.8.sql](file:///C:/Dev/UDES%20Pantalla/Tramos/Tramo-3.0-Manual-y-Autoinicio/sql/sql-3.8.sql):**
   ```sql
   ALTER TABLE screen_config ADD COLUMN software_render_mode INTEGER NOT NULL DEFAULT 0;
   ALTER TABLE screen_config ADD COLUMN lock_screen_area INTEGER NOT NULL DEFAULT 1;
   ```
2. **Esquema maestro consolidado [schema.sql](file:///C:/Dev/UDES%20Pantalla/schema.sql):**
   - Consolidación de `software_render_mode` (`DEFAULT 0`) y `lock_screen_area` (`DEFAULT 1`) en `CREATE TABLE IF NOT EXISTS screen_config` y en `INSERT OR IGNORE INTO screen_config`.
   - Actualización de los valores iniciales predeterminados a la calibración oficial UDES: `start_x = 0`, `start_y = 250`, `width = 321`, `height = 241`, `lock_screen_area = 1`.
3. **Modelos y persistencia:**
   - [ScreenConfig.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Models/ScreenConfig.cs): constantes `OfficialUdesStartX = 0`, `OfficialUdesStartY = 250`, `OfficialUdesWidth = 321`, `OfficialUdesHeight = 241`, valores por defecto actualizados y propiedades `SoftwareRenderMode` y `LockScreenArea`.
   - [MediaItem.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Models/MediaItem.cs): propiedad reactiva `[JsonIgnore] IsInsertAnchorSelected` para resaltar la fila ancla de inserción sin alterar `IsSelectedForBulkAction` ni `IsCurrentlyPlaying`.
   - [DatabaseService.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/DatabaseService.cs): migraciones individuales mediante `ExecuteSafeAlter` (`try/catch` sin borrar datos existentes), lectura en `ReadScreenConfigInternal` y escritura en `SaveScreenConfig` de `software_render_mode` y `lock_screen_area`.

---

## 3. Estabilidad en Windows 10 / RustDesk e Instalador con `AppPayload.zip`

### 3.1. Solución Definitiva a `FileNotFoundException: UIAutomationProvider`
- **[UDES.DisplayControl.csproj](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/UDES.DisplayControl.csproj):** configurado con `<PublishSingleFile>false</PublishSingleFile>`, `<PublishTrimmed>false</PublishTrimmed>`, `<SelfContained>true</SelfContained>`, `<RuntimeIdentifier>win-x64</RuntimeIdentifier>`, `<DebugType>none</DebugType>` y `<DebugSymbols>false</DebugSymbols>`. La publicación autocontenida genera la carpeta completa con todas las bibliotecas nativas junto al ejecutable, incluyendo `UIAutomationProvider.dll` (`59,216` bytes), eliminando la extracción frágil en `%TEMP%\.net\`.
- **[UDES.DisplayControl.Installer.csproj](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl.Installer/UDES.DisplayControl.Installer.csproj):** mantenido como instalador único portátil para USB (`<PublishSingleFile>true</PublishSingleFile>`, `<IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>`, `<IncludeAllContentForSelfExtract>true</IncludeAllContentForSelfExtract>`, `<PublishTrimmed>false</PublishTrimmed>`), incrustando `<EmbeddedResource Include="AppPayload.zip" LogicalName="AppPayload.zip" />`.
- **[MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl.Installer/MainWindow.xaml.cs) y [App.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl.Installer/App.xaml.cs) del Instalador:**
  - En el Paso 3, detiene instancias activas de `UDES.DisplayControl`, limpia bibliotecas sueltas previas y descomprime `AppPayload.zip` mediante `System.IO.Compression.ZipFile.ExtractToDirectory(..., overwriteFiles: true)` en la carpeta de destino sin tocar `%LocalAppData%\UDES Display Control\udes_pantalla.db` ni `Media\`.
  - Crea accesos directos (Escritorio y Menú Inicio) con `app_icon.ico`, configura el autoinicio si está marcado y registra la versión `3.8.0` bajo `Publisher = "Andrés Felipe Castilla Caselles — UDES / CC-Q"`.

### 3.2. Fin de `NullReferenceException`, `error_log.txt` y Modo Compatibilidad Gráfica (`SoftwareOnly`)
- **[AppPaths.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/AppPaths.cs):** agrega `BaseDataDir`, `ErrorLogPath` (`Path.Combine(AppPaths.BaseDataDir, "error_log.txt")`) y el registro seguro `LogError(string context, Exception? ex, string? extraMessage = null)`.
- **[App.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/App.xaml.cs):** lee `SoftwareRenderMode` al iniciar y aplica `RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly` cuando está activo; registra en `error_log.txt` las excepciones en `OnStartup`, `DispatcherUnhandledException` y `CurrentDomain.UnhandledException`, y restaura todas las ventanas ocultas al salir (`RequestFullExit` y `OnExit`).
- **[MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs) y [DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs):** añaden protección de ciclo de vida (`_isInitializing = true` hasta completar la inicialización y validación explícita de `_dbService`, `_screenConfig`, `_displayWindow`, `_displayWindow.CanvasVisual` y `LivePreviewRectangle` en `InitializeDisplayWindow()`).
- **[SettingsModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/SettingsModal.xaml) y [SettingsModal.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/SettingsModal.xaml.cs):** integran la casilla `"Modo compatibilidad gráfica (activar si se ve pantalla negra en Windows 10 o RustDesk)"` con aplicación inmediata en caliente mediante `App.ApplyRenderMode(...)`.

---

## 4. Calibración Inmutable UDES y Adaptación Total a `1024 × 768`
- **[ScreenConfigModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/ScreenConfigModal.xaml) y [ScreenConfigModal.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/ScreenConfigModal.xaml.cs):**
  - El selector `CmbOutputMonitor`, los cuatro campos (`TxtStartX`, `TxtStartY`, `TxtWidth`, `TxtHeight`) y el botón `Restaurar Calibración UDES (X:0, Y:250 — 321×241)` abren siempre bloqueados (`IsEnabled="False"`) con la etiqueta `"Calibración protegida (inmutable para evitar desajustes en la pantalla LED)"`.
  - La casilla `ChkUnlockScreenArea` (`"Permitir cambiar área de pantalla (desbloquear valores calibrados)"`) inicia siempre desmarcada; solo al marcarla se habilitan esos controles y se muestra `"Permitir mover Ventana LED con el ratón"`.
  - Al cambiar de pantalla en `CmbOutputMonitor_SelectionChanged` (con edición desbloqueada), si se selecciona la Pantalla 1 se conserva `Y = 250` sin reiniciar a `0`, y `BtnRestoreUdesCalibration_Click` suprime temporalmente el evento mientras restablece `Pantalla 1, X=0, Y=250, 321×241`.
- **[DisplayWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml) y [DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs):**
  - `MinWidth="100"`, `MinHeight="100"`, bloqueo estricto de `DragMove()` y de `Window_LocationChanged` mientras `LockScreenArea == true` (`Cursor="Arrow"`), y aplicación física exacta en píxeles mediante `SetWindowPos` y escala DPI real (`TransformToDevice`).
  - Eliminación del botón `"Centrar en (0,0)"` de [MainWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml) y `MainWindow.xaml.cs`.
- **Posicionamiento inteligente y adaptación a `1024 × 768`:**
  - `FitMainWindowToWorkArea()` en [MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs): ubica `MainWindow` (`MinWidth="540"`, `MinHeight="420"`, columna derecha compacta de `225 px` con vista previa proporcional `196×147`) a la derecha del recuadro LED (`~694 px` disponibles cuando la ventana LED está en `X:0, Y:250 — 321×241`), evitando colisiones y manteniendo visibles `_ □ X`; cuando la salida está en pantalla extendida u oculta, abre centrada dentro de `SystemParameters.WorkArea`.
  - [ModalLayoutHelper.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/ModalLayoutHelper.cs) aplicado en los 7 modales (`ScreenConfigModal`, `SettingsModal`, `WindowPickerModal`, `SavedShortcutsModal`, `PauseConfigModal`, `CropAdjustModal`, `UserManualModal`), limitando `MaxHeight` y `MaxWidth` a `WorkArea - 24 px`, con `ScrollViewer` en el cuerpo central y barra de botones inferior fija.

---

## 5. Productividad, Doble Transmisión Externa, Ocultado sin Pausar y Manual
1. **Inserción debajo del ítem seleccionado ([MainWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml) y [MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs)):** clic en cualquier tarjeta para marcarla con borde `#014C97` y fondo `#EFF6FF`, banner `"Los archivos nuevos se insertarán debajo de: #N [Nombre]"` con botón `"✕"`, inserción consecutiva en `selectedIndex + 1`, renumeración de `DisplayOrder`, ajuste de `LastPlayedIndex` y guardado automático en SQLite + JSON.
2. **Auto-scroll suave al arrastrar tarjetas:** `DispatcherTimer` de `20 ms` activado en las zonas de `65 px` superior e inferior de `PlaylistListBox` con velocidad gradual (`4 px` a `11 px` por tick), actualización continua de `IsDropTarget` y detención limpia en `Drop`, `DragLeave` y `QueryContinueDrag`.
3. **Doble transmisión externa simultánea (`50/50`) ([DisplayWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml) y [DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs)):** canales independientes para Zona 1 (`_capturedHwndZone1`) y Zona 2 (`_capturedHwndZone2`) con capas dedicadas (`Zone1LiveCaptureOverlay`, `Zone2LiveCaptureOverlay`), cambio automático a `SplitVertical` al enviar un segundo programa a Zona 2 sin detener Zona 1, intercambio rápido de zonas y botones independientes de detención en el panel derecho.
4. **Ocultar Ventana sin pausar ([WindowCaptureService.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/WindowCaptureService.cs)):**
   - `HideWindowOffScreen(hwnd)` guarda el `RECT` original y mueve la ventana a `(-32000, -32000)` con `SetWindowPos(..., HWND_BOTTOM, ..., SWP_NOACTIVATE | SWP_NOSIZE)` sin minimizarla (`IsIconic == false`), manteniendo la captura fluida vía `PrintWindow`.
   - `RestoreHiddenWindow(hwnd)` y `RestoreAllHiddenWindows()` restauran obligatoriamente cada ventana al pulsar `"Traer Ventana"`, al detener la captura o al salir del sistema.
   - Si el usuario minimiza manualmente una ventana con `_` (`IsWindowMinimized(hwnd) == true`), se muestra el aviso en el panel derecho sin forzar restauración automática en cada fotograma.
5. **Manual de Uso tipo libro ([UserManualModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/UserManualModal.xaml)):** actualizados los 6 capítulos con explicación clara sobre la calibración protegida, desbloqueo opcional, inserción debajo de fila seleccionada, auto-scroll, doble transmisión externa, `"Ocultar Ventana"` y `"Modo compatibilidad gráfica"`.

---

## 6. Compilación, Publicación y Verificación Final
1. **Publicación de `UDES.DisplayControl` (carpeta autocontenida `PublishSingleFile=false`):**
   - Comando: `dotnet publish "C:\Dev\UDES Pantalla\src\UDES.DisplayControl\UDES.DisplayControl.csproj" -c Release -p:UseSharedCompilation=false -m:1 -o ...` -> `Command exited with code 0`.
   - Contenido verificado en `C:\Dev\UDES Pantalla\Ejecutable\`: `249` archivos en raíz más carpetas de recursos/idiomas (`Assets\`, localizaciones), `UDES.DisplayControl.exe` (`170,496` bytes), `UIAutomationProvider.dll` (`59,216` bytes), `0` archivos `.pdb`.
2. **Empaquetado de `AppPayload.zip`:**
   - Ruta: `C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\AppPayload.zip` (`71,314,497` bytes, `469` entradas, incluyendo `UDES.DisplayControl.exe`, `UDES.DisplayControl.dll` y `UIAutomationProvider.dll`, y `0` archivos de `Media\`, `.db` o `.json` de usuario).
3. **Publicación del Instalador único:**
   - Comando: `dotnet publish "C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\UDES.DisplayControl.Installer.csproj" -c Release -p:UseSharedCompilation=false -m:1 -o "C:\Dev\UDES Pantalla\Instalador"` -> `Command exited with code 0`.
   - Archivo único generado en `C:\Dev\UDES Pantalla\Instalador\`: [UDES.DisplayControl.Installer.exe](file:///C:/Dev/UDES%20Pantalla/Instalador/UDES.DisplayControl.Installer.exe) (`233,311,859` bytes).
4. **Verificaciones estáticas:**
   - `DisplayWindow.xaml`: cero ocurrencias de colores institucionales (`#014C97`, `#0B2545`, `#CEA284`), logotipos o `TextBlock`.
   - Cero emojis en todo el código fuente, SQL e informe (únicamente `✕` U+2715 en el botón de limpiar ancla de inserción según lo solicitado).
