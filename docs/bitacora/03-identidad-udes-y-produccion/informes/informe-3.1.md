# INFORME TÉCNICO DE CIERRE — TRAMO 3.1
## Corrección de Captura Externa, Pantalla Dividida 50/50, Accesos Guardados, Barra Compacta y Metadatos de Autoría

---

## 1. Resumen Ejecutivo
Se ejecutó el **Pedido 3.1** para el proyecto **UDES Display Control** (`C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`), incorporando correcciones en la transmisión externa en vivo, reestructuración real de pantalla dividida `50/50` con continuidad total al retornar a pantalla completa, gestor de accesos directos guardados en SQLite (`saved_shortcuts`), vista previa en vivo en el selector de ventanas, desplazamiento suave con barra de desplazamiento minimalista, insignia flotante discreta de guardado, modo barra compacta al transmitir y metadatos formales de autoría en el ejecutable. Todo el código y la documentación mantienen estrictamente la estética formal institucional de la Universidad de Santander (UDES) sin emojis.

---

## 2. Metadatos de Autoría y Estándar Institucional (`UDES.DisplayControl.csproj`, `App.xaml`)
1. **Metadatos de ensamblado y ejecutable (`src/UDES.DisplayControl/UDES.DisplayControl.csproj`):**
   - Incorporados dentro del `<PropertyGroup>` principal:
     - `<Product>UDES Display Control</Product>`
     - `<Company>Universidad de Santander (UDES)</Company>`
     - `<Authors>Andrés Felipe Castilla Caselles</Authors>`
     - `<Copyright>Andrés Felipe Castilla Caselles — Ingeniería en Ciencias de la Computación e Inteligencia Artificial (UDES)</Copyright>`
     - `<Description>Sistema de Gestión y Transmisión Continua para Pantalla LED Gigante — Universidad de Santander (UDES)</Description>`
2. **Estilo global minimalista de barras de desplazamiento (`src/UDES.DisplayControl/App.xaml`):**
   - Definidos estilos globales para `ScrollBar` vertical (`Width="8"`) y horizontal (`Height="8"`), pista en `#F1F5F9` con `CornerRadius="4"`, barra deslizante (`Thumb` mediante `InstitutionalScrollThumbStyle`) con `CornerRadius="4"` en `#94A3B8` que cambia a `#014C97` al pasar el cursor (`#0B2545` al arrastrar) y sin botones de flecha cuadrados.

---

## 3. Esquema SQL y Persistencia de Accesos Guardados (`sql-3.1.sql`, `schema.sql`, `SavedShortcut.cs`, `DatabaseService.cs`)
1. **Migración incremental (`Tramos/Tramo-3.0-Manual-y-Autoinicio/sql/sql-3.1.sql`):**
   - Creada la tabla `saved_shortcuts` (`id`, `display_name`, `browser_or_app`, `executable_path`, `target_url`, `created_at`).
2. **Esquema maestro consolidado (`C:\Dev\UDES Pantalla\schema.sql`):**
   - Añadida la definición `CREATE TABLE IF NOT EXISTS saved_shortcuts (...)` conservando `screen_config`, `media_items`, el registro semilla e índice existente.
3. **Modelo y capa de datos (`Models/SavedShortcut.cs`, `Services/DatabaseService.cs`):**
   - Creado `Models/SavedShortcut.cs` con las propiedades `Id`, `DisplayName`, `BrowserOrApp`, `ExecutablePath`, `TargetUrl`, `CreatedAt` y `TargetUrlDisplay`.
   - En `DatabaseService.cs`: incluida la creación automática de `saved_shortcuts` dentro de `InitializeDatabase()` y `ResolveSchemaSql()` (iniciando vacía por defecto), implementados los métodos CRUD `GetSavedShortcuts()`, `LoadSavedShortcuts()`, `AddSavedShortcut(SavedShortcut)`, `DeleteSavedShortcut(int)` y `ReadSavedShortcutsInternal`, y sincronizado el respaldo JSON en `SyncJsonMirror()`.

---

## 4. Corrección de Captura Externa, Pantalla Dividida `50/50` y Persistencia de Posición (`DisplayWindow.xaml`, `DisplayWindow.xaml.cs`)
1. **Arranque inmediato y restauración automática de captura externa (`StartExternalWindowCapture` / `StopExternalWindowCapture`):**
   - Al iniciar proyección de una ventana externa en `StartExternalWindowCapture(IntPtr hwnd, string processName, string title)`, se fuerza `_config.IsPaused = false`, se detienen los reproductores internos, se ocultan `PauseOverlay`, `SingleMediaContainer` y `SplitLayoutGrid`, se muestran `LiveCaptureOverlay` y `LiveWindowCaptureImage`, se ejecuta de inmediato `CaptureAndRenderExternalFrame()` sin esperar al primer tick y se inicia `_captureTimer` (`40 ms`).
   - En `MainWindow.RefreshTopBarStatus()`, la barra superior refleja `"Pausar Transmisión"` y `"TRANSMITIENDO EN VIVO"`.
   - Al detener la transmisión externa (`StopExternalWindowCapture()`), se detiene `_captureTimer`, se limpia `LiveWindowCaptureImage.Source = null` y se oculta el overlay, restaurando `SingleMediaContainer` o `SplitLayoutGrid` según `_config.LayoutMode` e invocando inmediatamente `ResumeOrPlayCurrentLayout()` para devolver el carrusel al aire sin acciones manuales adicionales.
2. **Pantalla Dividida `50/50` real y continuidad en `Full`:**
   - Reestructurado `DisplayWindow.xaml` separando `SingleMediaContainer` (modo `Full`) y `SplitLayoutGrid` (`Visibility="Collapsed"` por defecto) con dos sub-lienzos independientes (`Zone1Host` y `Zone2Host`), cada uno con su propio control `Image`, `MediaElement` (`LoadedBehavior="Manual"`), fondo institucional proporcional UDES y temporizadores independientes (`_zone1Timer`, `_zone1GifTimer`, `_zone2Timer`, `_zone2GifTimer`), divididos por un filete `ZoneDividerBorder` de `2 px` en `#CEA284`.
   - En `SplitVertical` divide en dos columnas iguales (`*` y `*`); en `SplitHorizontal` divide en dos filas iguales (`*` y `*`), reproduciendo en bucle los elementos activos con `ScreenZone == 1` en `Zone1Host` y `ScreenZone == 2` en `Zone2Host`.
   - Al regresar a `Full`, `ResumeOrPlayCurrentLayout()` y `UpdatePlaylist()` ocultan `SplitLayoutGrid`, detienen los temporizadores y medios de ambas zonas, muestran `SingleMediaContainer` y reproducen **todos los elementos activos de la lista en orden (`display_order`) sin filtrar ni omitir los ítems con `ScreenZone == 2`**.
3. **Persistencia exacta del último anuncio (`LastPlayedIndex`):**
   - Expuesta `CurrentPlayingIndex` en `DisplayWindow` y preservado `preservedLastPlayedIndex` en `MainWindow.LoadInitialData()` (bloqueando sobrescrituras en `OnDisplayLastPlayedIndexChanged` mientras `_isLoadingUi` está activo).
   - Al confirmar `"Salir del Sistema"` (`BtnExitSystem_Click`, `CloseForSystemExit`, `Window_Closing`), `PersistCurrentPlaybackPositionOnExit()` guarda el índice actual en `screen_config` mediante `SaveLastPlayedIndex()` y `SaveScreenConfig()`.

---

## 5. Vista Previa en Vivo, Accesos Guardados, Scroll Suave, Insignia de Guardado y Barra Compacta
1. **Vista Previa en Vivo en el Selector de Ventanas (`Views/WindowPickerModal.xaml`, `Views/WindowPickerModal.xaml.cs`):**
   - Ventana ampliada a `820×500` y dividida en dos columnas: lista izquierda (`*`) de ventanas activas con desplazamiento suave (`ScrollViewer.CanContentScroll="False"` y `PreviewMouseWheel` con factor `0.35`) y panel derecho (`310 px`) con marco de `280×180` (`#0B2545`, borde `#CEA284`) actualizado cada `200 ms` mediante `DispatcherTimer` con `WindowCaptureService.CaptureWindow(selected.Handle)`.
2. **Gestor de Accesos Guardados (`Views/SavedShortcutsModal.xaml`, `Views/SavedShortcutsModal.xaml.cs`, `Services/WindowCaptureService.cs`):**
   - Reemplazado el botón `"Último Programa Guardado"` por `"Accesos Guardados"` en `MainWindow.xaml`.
   - Implementada la detección automática de navegadores instalados en `WindowCaptureService.DetectInstalledBrowsers()` (`Google Chrome`, `Brave`, `Opera`, `Microsoft Edge`, `Mozilla Firefox` y opción de ejecutable personalizado), además de `FocusWindow()` y `FindWindowForShortcut()`.
   - El modal incluye el formulario `"Agregar Acceso Directo"` (`Nombre del Acceso`, `Navegador / Aplicación`, `Enlace Web (URL opcional)`, `"Guardar Acceso"`) y la lista con acciones `"Proyectar Ahora"` (`#014C97`) y `"Eliminar"` (`#991B1B`). Al proyectar, reutiliza una ventana abierta coincidente o lanza el programa/navegador esperando hasta `2.5 s` para iniciar la captura en vivo.
3. **Scroll suave e insignia flotante de guardado (`Views/MainWindow.xaml`, `Views/MainWindow.xaml.cs`):**
   - Configurado desplazamiento suave en `PlaylistListBox` (`ScrollViewer.CanContentScroll="False"` y `PlaylistListBox_PreviewMouseWheel`).
   - Eliminada la etiqueta con reloj de la barra superior y añadida la insignia flotante `SavedToastBadge` (`"Cambios guardados"`, borde `#CEA284`, texto `#014C97`) en la esquina inferior derecha de la lista con aparición y desvanecimiento de `2 segundos`.
4. **Modo Barra Compacta al transmitir (`Views/MainWindow.xaml`, `Views/MainWindow.xaml.cs`):**
   - Incorporados el botón `"Contraer Panel"` / `"Expandir Panel"` (`BtnToggleCompactMode`) y el selector `"Contraer al transmitir"` (`ChkCompactOnTransmit`).
   - Al contraer, se ocultan `MainContentGrid` y `FooterBar`, ajustando `Height = 158`, `MinHeight = 158` y `ResizeMode = CanMinimize`. Al pulsar `"Pausar Transmisión"` o `"Expandir Panel"`, se restaura `Height = 750`, `MinHeight = 620`, `ResizeMode = CanResize` y se muestran nuevamente la lista de reproducción y el panel de vista previa.

---

## 6. Verificación de Entorno y Notas de Compilación
- Al intentar ejecutar `dotnet build` mediante `run_command`, la herramienta de terminal del entorno devolvió `exec: "c:\\Dev\\UDES Pantalla\\powershell": executable file not found in %PATH%`.
- Todos los archivos creados y editados (`.csproj`, `.sql`, `.cs`, `.xaml`, `.md`) fueron revisados directamente tras su escritura para confirmar consistencia de nombres XAML/C#, firmas de métodos, paleta institucional UDES, `Stretch="Uniform"` en logotipos/escudos y ausencia total de emojis. La compilación final (`dotnet build`) debe ejecutarse directamente en la estación Windows de destino.
