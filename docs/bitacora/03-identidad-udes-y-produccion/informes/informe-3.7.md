# INFORME TÉCNICO DE CIERRE — TRAMO 3.7
## Lienzo LED 100 % Negro Puro Sin Logos, Almacenamiento Permanente (.NET SingleFile), Modal de Configuración, Selección Múltiple y Cambio Rápido de Zona en Vista Previa

---

## 1. Resumen Ejecutivo
Se completó el **Pedido 3.7** sobre la solución **UDES Display Control** (`C:\Dev\UDES Pantalla\src\UDES.DisplayControl\` y `C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\`), cumpliendo los requisitos solicitados:
1. **Sincronización SQL y Modelos:** Migración incremental en [sql-3.7.sql](file:///C:/Dev/UDES%20Pantalla/Tramos/Tramo-3.0-Manual-y-Autoinicio/sql/sql-3.7.sql), actualización de [schema.sql](file:///C:/Dev/UDES%20Pantalla/schema.sql) y soporte en [DatabaseService.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/DatabaseService.cs), [ScreenConfig.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Models/ScreenConfig.cs) y [MediaItem.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Models/MediaItem.cs).
2. **Lienzo LED 100 % Negro Puro (`#000000`):** Eliminación total de logotipos, escudos, fondos institucionales, texto de relleno y transiciones con escudo en [DisplayWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml) y [DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs), junto con el retiro de `"Apertura Institucional UDES"` de las opciones visibles y del sorteo `"Aleatoria"`.
3. **Almacenamiento Permanente y Política de Retención:** Centralización de rutas permanentes en `%LocalAppData%\UDES Display Control` mediante [AppPaths.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/AppPaths.cs) y limpieza configurable de archivos vencidos mediante [MediaRetentionService.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/MediaRetentionService.cs).
4. **Nuevo Botón y Modal `Configuración`:** Integración del botón **`Configuración`** en la barra superior de [MainWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml) y creación de [SettingsModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/SettingsModal.xaml) / [SettingsModal.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/SettingsModal.xaml.cs), moviendo allí el ajuste `"Contraer panel automáticamente al iniciar transmisión"`.
5. **Selección Múltiple de Zonas y Eliminación:** Retiro del `ComboBox` de zona por tarjeta en `PlaylistListBox`, reemplazo por píldora compacta de solo lectura (`Zona 1` en `#014C97` / `Zona 2` en `#8B5E3C`) e incorporación de la barra **`Acciones Masivas`** (`Asignar Zona 1`, `Asignar Zona 2`, `Eliminar Varios`) con casillas de selección múltiple en [MainWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml) y [MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs).
6. **Cambio Rápido de Zona en Vista Previa:** Reemplazo de la barra inferior de `LivePreviewRectangle` por dos botones interactivos (`BtnPreviewZone1` y `BtnPreviewZone2`) conectados a `MoveExternalCaptureToZone(int targetZone)` en [DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs#L597-L622).
7. **Actualización del Manual y Empaquetado Único:** Actualización de [UserManualModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/UserManualModal.xaml) y publicación ordenada en un solo ejecutable autocontenido para la aplicación y el instalador.

---

## 2. Sincronización SQL (`sql-3.7.sql`, `schema.sql`, `DatabaseService.cs`)
- Creado [sql-3.7.sql](file:///C:/Dev/UDES%20Pantalla/Tramos/Tramo-3.0-Manual-y-Autoinicio/sql/sql-3.7.sql):
  ```sql
  ALTER TABLE screen_config ADD COLUMN media_retention_days INTEGER NOT NULL DEFAULT 0;
  ALTER TABLE screen_config ADD COLUMN auto_compact_on_play INTEGER NOT NULL DEFAULT 0;
  ```
- Actualizado [schema.sql](file:///C:/Dev/UDES%20Pantalla/schema.sql#L7-L64) integrando `media_retention_days INTEGER NOT NULL DEFAULT 0` y `auto_compact_on_play INTEGER NOT NULL DEFAULT 0` en `CREATE TABLE IF NOT EXISTS screen_config` y en `INSERT OR IGNORE INTO screen_config`.
- Actualizado [DatabaseService.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/DatabaseService.cs):
  - Ejecución segura de ambos `ALTER TABLE` en `InitializeDatabase()` mediante `ExecuteSafeAlter` (`try/catch` individual) ([DatabaseService.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/DatabaseService.cs#L48-L49)).
  - Lectura, normalización (`NormalizeRetentionDays`) y persistencia de `media_retention_days` y `auto_compact_on_play` en `ReadScreenConfigInternal` y `SaveScreenConfig`.
  - Adición de `DeleteMediaItems(IEnumerable<int> ids)` transaccional con reordenamiento automático y sincronización JSON única ([DatabaseService.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/DatabaseService.cs#L417-L452)).
  - Mapeo en `NormalizeTransitionType` de `"Apertura Institucional UDES"` y `"Personalizada (Apertura Escudo UDES)"` hacia `"Fundido Suave"` ([DatabaseService.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/DatabaseService.cs#L602)).

---

## 3. Lienzo de Transmisión 100 % Negro Puro (`#000000`)
- **[DisplayWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml#L1-L208):**
  - Configurado `Background="#000000"` en `<Window>`, `RootCanvas`, `SingleMediaContainer`, `PlaybackContainer`, `CropContainer`, `EmptyPlaylistOverlay`, `SplitLayoutGrid`, `Zone1Host`, `Zone1PlaybackContainer`, `Zone1CropContainer`, `Zone1EmptyOverlay`, `Zone2Host`, `Zone2PlaybackContainer`, `Zone2CropContainer`, `Zone2EmptyOverlay`, `ZoneDividerBorder`, `LiveCaptureOverlay`, `PauseOverlay` y `DefaultInstitutionalPause`.
  - Eliminados `ProportionalBrandBackdrop`, `Zone1ProportionalBackdrop`, `Zone2ProportionalBackdrop`, `TxtEmptyZoneMessage` y todo el bloque `CustomShieldTransitionOverlay` (puertas, elipses, `ImgTransitionEscudo`, leyendas y `CustomShieldLogoHost`).
  - Verificado mediante búsqueda que `DisplayWindow.xaml` tiene cero ocurrencias de `#014C97`, `#0B2545`, `#CEA284`, `ProportionalBrandBackdrop`, `CustomShieldTransitionOverlay`, `ImgTransitionEscudo` o `<TextBlock`.
- **[DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs#L76-L85):**
  - Retirada `"Apertura Institucional UDES"` de `DynamicTransitions`, dejando las 6 transiciones limpias (`Fundido Suave`, `Deslizar Izquierda`, `Deslizar Derecha`, `Deslizar Arriba`, `Deslizar Abajo`, `Zoom Sutil`).
  - Eliminados `LoadOfficialBrandLogos()` y `StartCustomShieldTransitionAnimation(...)`.
- **[MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs#L56-L65):**
  - Retirada `"Apertura Institucional UDES"` de `TransitionOptions`.
- **[PauseConfigModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/PauseConfigModal.xaml) y [PauseConfigModal.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/PauseConfigModal.xaml.cs):**
  - Retirada la sección de escudo de transición y actualizada la vista previa predeterminada de pausa a `Pantalla Negra Pura (#000000)`.

---

## 4. Almacenamiento Permanente y Retención de Archivos (`AppPaths.cs`, `MediaRetentionService.cs`)
- **[AppPaths.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/AppPaths.cs):**
  - Define las rutas permanentes en `%LocalAppData%\UDES Display Control`:
    - `DataDirectory`: `%LocalAppData%\UDES Display Control`
    - `MediaDirectory`: `%LocalAppData%\UDES Display Control\Media`
    - `DatabasePath`: `%LocalAppData%\UDES Display Control\udes_pantalla.db`
    - `JsonMirrorPath`: `%LocalAppData%\UDES Display Control\playlist_config.json`
    - `EnsureDirectories()` invocado en `App.OnStartup`, `DatabaseService`, `MainWindow.EnsureLocalMediaCopyIfEnabled` y `SettingsModal`.
  - Sustituidos los usos de `AppDomain.CurrentDomain.BaseDirectory` para base de datos, espejo JSON, esquema SQL y copias de `Media\` en [DatabaseService.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/DatabaseService.cs#L16-L20) y [MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs#L477-L482).
- **[MediaRetentionService.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/MediaRetentionService.cs):**
  - Implementa `GetMediaFolderStats()` y `ApplyRetentionPolicy(int retentionDays, ObservableCollection<MediaItem> playlist, DatabaseService db, Action? beforeFileDelete = null)`.
  - Si `retentionDays <= 0` (`Permanente`), no elimina archivos. Si es `7`, `15` o `30`, evalúa la fecha de incorporación/creación (`CreatedAt` / `CreationTimeUtc`), protege la imagen configurada en `PauseImagePath`, depura los ítems vencidos de la lista y SQLite, y elimina los archivos locales vencidos de `Media\`.
  - Se ejecuta al iniciar en [MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs#L198-L205) y de forma manual desde `Configuración`.

---

## 5. Modal `Configuración`, Selección Múltiple y Cambio Rápido de Zona
1. **Botón y Modal `Configuración` ([MainWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml#L160-L173), [SettingsModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/SettingsModal.xaml), [SettingsModal.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/SettingsModal.xaml.cs)):**
   - Integrado botón `Configuración` en la barra superior y retirado el `CheckBox` suelto `ChkCompactOnTransmit` de la barra de acciones.
   - Modal `SettingsModal` (`Width="520"`, `SizeToContent="Height"`) con:
     - **Sección 1 — Almacenamiento y Limpieza de Archivos:** ComboBox de retención (`Permanente (No eliminar automáticamente)`, `Cada 30 días`, `Cada 15 días`, `Cada 7 días (1 semana)`), ruta permanente, conteo y tamaño en MB, botón `Abrir carpeta Media` y botón `Limpiar archivos vencidos ahora`.
     - **Sección 2 — Comportamiento del Panel:** `CheckBox` `Contraer panel automáticamente al iniciar transmisión` vinculado a `_screenConfig.AutoCompactOnPlay`.
     - **Sección 3 — Rendimiento y Arranque:** ComboBox de fluidez (`60 FPS`, `30 FPS`, `25 FPS`) conectado a `DisplayWindow.SetCaptureFps` y `CheckBox` `Iniciar automáticamente al encender Windows` conectado a `StartupRegistryService`.
2. **Selección Múltiple de Zonas y Eliminación ([MediaItem.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Models/MediaItem.cs#L186-L231), [MainWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml#L448-L620), [MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs#L1188-L1349)):**
   - Retirado el `ComboBox` de zona por tarjeta y agregada píldora compacta de solo lectura (`Zona 1` en `#014C97` o `Zona 2` en `#8B5E3C`).
   - Agregada propiedad reactiva `[JsonIgnore] public bool IsSelectedForBulkAction` en `MediaItem.cs`.
   - Barra `Acciones Masivas` con `Asignar Zona 1`, `Asignar Zona 2` (visibles cuando `LayoutMode != "Full"`) y `Eliminar Varios` (siempre visible en `#991B1B`), junto con `BulkSelectionPanel`, casillas por tarjeta, botón `Marcar / Desmarcar Todos`, `Confirmar` / `Confirmar Eliminación (N)` y `Cancelar`.
3. **Cambio Rápido de Zona en Vista Previa ([MainWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml#L1009-L1065), [MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs#L1351-L1446), [DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs#L597-L622)):**
   - Reemplazada la barra inferior de `LivePreviewRectangle` por `BtnPreviewZone1` y `BtnPreviewZone2`.
   - Cuando hay captura externa activa en modo dividido, ambos botones quedan habilitados (`Cursor="Hand"`), resaltan con borde `#CEA284` y sufijo `(En Vivo)` la mitad activa, y al pulsar la mitad opuesta invocan `_displayWindow.MoveExternalCaptureToZone(targetZone)` moviendo en vivo la captura externa y la publicidad a la zona contraria.
4. **Manual de Uso ([UserManualModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/UserManualModal.xaml#L211-L480)):**
   - Actualizadas las páginas 1, 4 y 5 con mención breve a `Configuración`, asignación masiva de zonas y cambio rápido de zona desde la Vista Previa.

---

## 6. Empaquetado Final y Verificación de Publicación (`dotnet` `8.0.427`)
Se verificó `<PublishSingleFile>true</PublishSingleFile>`, `<IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>`, `<DebugType>none</DebugType>` y `<DebugSymbols>false</DebugSymbols>` en [UDES.DisplayControl.csproj](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/UDES.DisplayControl.csproj#L19-L25) y [UDES.DisplayControl.Installer.csproj](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl.Installer/UDES.DisplayControl.Installer.csproj#L19-L25).

1. **Publicación de `UDES.DisplayControl`:**
   ```powershell
   & "C:\Program Files\dotnet\dotnet.exe" publish "C:\Dev\UDES Pantalla\src\UDES.DisplayControl\UDES.DisplayControl.csproj" -c Release -o "C:\Dev\UDES Pantalla\Ejecutable"
   ```
   - Resultado: `Command exited with code 0`.
   - Salida generada: `C:\Dev\UDES Pantalla\Ejecutable\UDES.DisplayControl.exe` (`164,221,013` bytes, `11/19/2026 8:10:50 AM`).
2. **Publicación de `UDES.DisplayControl.Installer`:**
   ```powershell
   & "C:\Program Files\dotnet\dotnet.exe" publish "C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\UDES.DisplayControl.Installer.csproj" -c Release -o "C:\Dev\UDES Pantalla\Instalador"
   ```
   - Resultado: `Command exited with code 0`.
   - Salida generada: `C:\Dev\UDES Pantalla\Instalador\UDES.DisplayControl.Installer.exe` (`326,217,331` bytes, `11/19/2026 8:11:15 AM`), único archivo en `Instalador\` incrustando la compilación 3.7 de `UDES.DisplayControl.exe`.
3. **Verificaciones posteriores:**
   - Cero emojis detectados en archivos `.cs`, `.xaml` y `.sql`.
   - Verificado que en `DisplayWindow.xaml` no existen colores institucionales, escudos, textos ni bordes.
   - Verificado que `AppPaths.cs` centraliza `MediaDirectory`, `DatabasePath` y `JsonMirrorPath` bajo `%LocalAppData%\UDES Display Control`.
