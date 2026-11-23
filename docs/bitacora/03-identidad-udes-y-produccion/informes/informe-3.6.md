# INFORME TÉCNICO DE CIERRE — TRAMO 3.6
## Lienzo LED Negro Puro (#000000), Pantalla Dividida en Captura Externa, Manual Tipo Libro Amigable e Instalador Autocontenido Real

---

## 1. Resumen Ejecutivo
Se completó el **Pedido 3.6** sobre la solución **UDES Display Control** (`C:\Dev\UDES Pantalla\src\UDES.DisplayControl\` y `C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\`), cumpliendo los cuatro objetivos solicitados:
1. Lienzo de transmisión (`DisplayWindow`) **100 % negro puro (`#000000`)** sin fondos azules, bordes dorados ni logotipos institucionales por defecto.
2. Compatibilidad completa de **Pantalla Dividida (`50/50`)** tanto en reproducción normal como durante la captura en vivo de un programa externo (`_isCapturingExternalWindow`).
3. Rediseño integral del manual en formato **libro ilustrado amigable** (`880×580`), libre de jerga técnica y organizado en 6 capítulos navegables página por página.
4. Empaquetado real autocontenido en un único `.exe` para la aplicación y el instalador (`IncludeNativeLibrariesForSelfExtract=true` y `IncludeAllContentForSelfExtract=true`), verificado mediante publicación exitosa con el SDK de .NET `8.0.427`.

---

## 2. Sincronización SQL (`sql-3.6.sql`)
- Creado [sql-3.6.sql](file:///C:/Dev/UDES%20Pantalla/Tramos/Tramo-3.0-Manual-y-Autoinicio/sql/sql-3.6.sql) con el contenido:
  ```sql
  -- Sin cambios de esquema en Tramo 3.6
  ```

---

## 3. Lienzo de Transmisión 100 % Negro Puro (`#000000`)
1. **[DisplayWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml#L1-L310):**
   - Establecido `Background="#000000"` en `<Window>`, `RootCanvas`, `SingleMediaContainer`, `SplitLayoutGrid`, `Zone1Host` y `Zone2Host` ([DisplayWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml#L15-L140)).
   - Reemplazado `ProportionalBrandBackdrop` por un simple `<Border x:Name="ProportionalBrandBackdrop" Background="#000000" Panel.ZIndex="0" />` sin degradado azul, sin borde dorado ni `ImgFullBackdropLogo` ([DisplayWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml#L23-L25)).
   - Limpiados `EmptyPlaylistOverlay`, `Zone1EmptyOverlay` y `Zone2EmptyOverlay` a lienzos `#000000` sin escudos, textos ni bordes dorados ([DisplayWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml#L67-L180)).
   - Configurados `Zone1ProportionalBackdrop`, `Zone2ProportionalBackdrop` y `ZoneDividerBorder` (`Width="1"` / `Height="1"`) en `#000000` ([DisplayWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml#L89-L191)).
   - Simplificado `LiveCaptureOverlay` a fondo `#000000` sin barras ni logotipos superiores/inferiores alrededor de `LiveWindowCaptureImage` ([DisplayWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml#L195-L208)).
   - Actualizado `CustomShieldTransitionOverlay` para usar puertas en `#000000` (`BorderBrush="#222222"`) y elipse `#000000`, conservando `ImgTransitionEscudo` únicamente para la transición explícita *Apertura Institucional UDES* ([DisplayWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml#L211-L297)).
   - Actualizado `PauseOverlay` con `Background="#000000"` y `DefaultInstitutionalPause` en negro puro `#000000` (sin escudos, textos ni bordes), manteniendo `CustomPauseImage` sobre fondo `#000000` cuando se configura una imagen o GIF en *Fondo de Pausa* ([DisplayWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml#L300-L308)).
2. **[DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs#L134-L137):**
   - Ajustado `LoadOfficialBrandLogos()` para asignar únicamente `ImgTransitionEscudo.Source`.

---

## 4. Pantalla Dividida (`50/50`) Funcional con Captura de Programa Abierto
1. **[DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs#L71-L620):**
   - Agregados `_isCapturingExternalWindow` y `_preferredCaptureSplitZone` (`IsLiveCapturing => _isCapturingExternalWindow && _capturedHwnd != IntPtr.Zero`) ([DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs#L71-L95)).
   - Implementado `ApplyActiveExternalCaptureLayout()` ([DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs#L534-L596)):
     - Si el modo es `"Full"` (o `_capturedTargetZone == 0` en modo `Full`), oculta `SplitLayoutGrid` y `SingleMediaContainer`, y adjunta `LiveCaptureOverlay` / `LiveWindowCaptureImage` ocupando el 100 % de `RootCanvas`.
     - Si el modo es `"SplitVertical"` o `"SplitHorizontal"`, muestra `SplitLayoutGrid` al `50% / 50%` (con divisor de `1 px`), ubica `LiveCaptureOverlay` / `LiveWindowCaptureImage` dentro de `Zone1Host` (por defecto) o `Zone2Host` (si se eligió Zona 2) con `Visibility.Visible`, y ejecuta el ciclo multimedia en la mitad opuesta preservando el elemento en curso cuando se alterna entre `SplitVertical` y `SplitHorizontal`.
   - Actualizado `SetLayoutMode(string mode)` ([DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs#L290-L353)) para que al cambiar *Disposición de Pantalla LED* con captura externa activa actualice de inmediato entre `Full`, `SplitVertical` y `SplitHorizontal` mediante `ApplyActiveExternalCaptureLayout()`, y en modo normal actualice la reproducción multimedia en vivo.
   - Actualizados `StartExternalWindowCapture`, `SetCaptureTargetZone` y `StopExternalWindowCapture` ([DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs#L481-L660)).
2. **[MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs#L669-L764):**
   - En `BtnCaptureProgram_Click` y `BtnSavedShortcuts_Click`, la zona inicial propuesta respeta si el panel está en modo dividido (`IsSplitLayout ? 1 : 0`) cuando no hay captura activa.
   - En `ActivateExternalWindowCapture`, se sincroniza `_screenConfig.LayoutMode`, `CmbLayoutMode`, `ShowZoneSelector` y las propiedades enlazadas según el destino seleccionado (`Pantalla Completa 100%`, `Zona 1 — Mitad 50%` o `Zona 2 — Mitad 50%`).

---

## 5. Manual de Uso Interactivo "Tipo Libro" Amigable
1. **[UserManualModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/UserManualModal.xaml#L1-L613) y [UserManualModal.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/UserManualModal.xaml.cs#L1-L208):**
   - Ventana configurada en `Width="880"` y `Height="580"` con diseño de libro abierto:
     - **Columna izquierda (`230 px`, `#F1ECE1`, borde derecho `#D6CFC2`):** Portada *"Guía Práctica de Uso"* — *"Pantalla Institucional UDES"* con los 6 capítulos clicables (`BtnChapter1` a `BtnChapter6`).
     - **Página derecha (`*`, `#FFFDF9`, borde `#E2DDD5`):** Muestra una sola página a la vez (`Page1Content` a `Page6Content`) con encabezado de capítulo, indicador `"Página X de 6"`, esquema visual XAML de los controles reales, carga automática opcional de imágenes en `Assets/Manual/pagina1_inicio.png` ... `pagina6_cierre.png`, explicación sencilla sin tecnicismos y cuadro `"Consejo práctico"`.
     - **Navegación inferior:** Botones **`"◀ Página Anterior"`**, indicador **`"Página X de 6"`**, **`"Página Siguiente ▶"`** y **`"Cerrar"`**.
   - Verificado mediante búsqueda en `UserManualModal.xaml` que no existen menciones a términos técnicos (*SQLite*, *JSON*, *Sending Card*, *FPS*, *ms*, *arquitectura*, *buffers*, *instancia única* ni *RustDesk*).

---

## 6. Instalador Autocontenido Real en un Solo `.EXE` y Publicación Verificada
1. **[UDES.DisplayControl.csproj](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/UDES.DisplayControl.csproj#L19-L25) y [UDES.DisplayControl.Installer.csproj](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl.Installer/UDES.DisplayControl.Installer.csproj#L19-L25):**
   - Agregadas las propiedades de publicación autocontenida en ambos `.csproj`:
     - `<PublishSingleFile>true</PublishSingleFile>`
     - `<SelfContained>true</SelfContained>`
     - `<RuntimeIdentifier>win-x64</RuntimeIdentifier>`
     - `<IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>`
     - `<IncludeAllContentForSelfExtract>true</IncludeAllContentForSelfExtract>`
     - `<DebugType>none</DebugType>` y `<DebugSymbols>false</DebugSymbols>`
   - Verificada la incrustación de `..\..\Ejecutable\UDES.DisplayControl.exe` y `..\UDES.DisplayControl\Assets\app_icon.ico` como `<EmbeddedResource>` en `UDES.DisplayControl.Installer.csproj`.
2. **[MainWindow.xaml.cs (Instalador)](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl.Installer/MainWindow.xaml.cs#L211-L407):**
   - En `RunInstallationAsync`, se crea la subcarpeta vacía `Media\`, se limpia cualquier archivo `.dll`, `.pdb`, `.deps.json` o `.runtimeconfig.json` residual en la carpeta destino mediante `CleanLooseRuntimeFiles(targetDir)`, y se extraen únicamente `UDES.DisplayControl.exe` y `app_icon.ico` junto con los accesos directos en Escritorio y Menú Inicio con `WorkingDirectory` en la carpeta instalada.
   - En `BtnNext_Click` (Paso 4 — `Finalizar`), al estar marcada la casilla de inicio inmediato, se lanza `UDES.DisplayControl.exe` con `WorkingDirectory = installDir` y `UseShellExecute = true`.
3. **Resultados de compilación y publicación (`dotnet.exe` `8.0.427`):**
   - Publicación de aplicación:
     ```powershell
     & "C:\Program Files\dotnet\dotnet.exe" publish "C:\Dev\UDES Pantalla\src\UDES.DisplayControl\UDES.DisplayControl.csproj" -c Release -o "C:\Dev\UDES Pantalla\Ejecutable"
     ```
     Salida exitosa (`exit code 0`), generando `C:\Dev\UDES Pantalla\Ejecutable\UDES.DisplayControl.exe` (`164,200,533` bytes) sin archivos `.dll` ni `.pdb` sueltos.
   - Publicación de instalador:
     ```powershell
     & "C:\Program Files\dotnet\dotnet.exe" publish "C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\UDES.DisplayControl.Installer.csproj" -c Release -o "C:\Dev\UDES Pantalla\Instalador"
     ```
     Salida exitosa (`exit code 0`), generando `C:\Dev\UDES Pantalla\Instalador\UDES.DisplayControl.Installer.exe` (`326,196,851` bytes) como único archivo autocontenido sin dependencias `.dll` ni `.pdb` externas.
