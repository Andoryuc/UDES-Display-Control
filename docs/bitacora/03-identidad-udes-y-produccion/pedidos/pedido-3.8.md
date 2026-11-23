# PEDIDO 3.8: Estabilidad Total Windows 10 (ZIP en Instalador), Calibración UDES Inmutable (X:0, Y:250 — 321x241) con Check de Desbloqueo, Adaptación a 1024x768, Inserción Debajo del Seleccionado, Auto-Scroll, Doble Transmisión Externa y Ocultado sin Pausar

## 1. REGLAS ESTRICTAS DE EJECUCIÓN Y FLUJO SQL
1. **Estándar Institucional UDES:** Mantener la paleta oficial (`#014C97`, `#0B2545`, `#CEA284`, `#F8FAFC`, `#FFFFFF`, `#1E293B`, `#991B1B`), tipografía limpia y cero emojis.
2. **Sincronización SQL (`sql-3.8.sql` y `schema.sql`):**
   - Lee primero `C:\Dev\UDES Pantalla\schema.sql`.
   - Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.8.sql` añadiendo en `screen_config`:
     - `software_render_mode INTEGER NOT NULL DEFAULT 0` (modo compatibilidad gráfica para Windows 10 / RustDesk).
     - `lock_screen_area INTEGER NOT NULL DEFAULT 1` (`1` = área de pantalla calibrada bloqueada e inmutable por defecto; impide arrastre accidental de `DisplayWindow`).
   - En `C:\Dev\UDES Pantalla\schema.sql`, consolida esas dos columnas y actualiza los valores predeterminados iniciales de `screen_config` (tanto en `CREATE TABLE` como en `INSERT OR IGNORE`) a la calibración oficial verificada en la UDES:
     - `start_x = 0`, `start_y = 250`, `width = 321`, `height = 241`, `lock_screen_area = 1`.
   - En `DatabaseService.cs`, ejecuta las migraciones `ALTER TABLE` dentro de bloques `try/catch` individuales sin borrar datos existentes.
3. **Respeto a lo que ya funciona:** Conserva intactos `%LocalAppData%\UDES Display Control\` (`AppPaths.cs`), el lienzo negro puro `#000000`, la selección masiva con casillas (`Asignar Zona 1`, `Asignar Zona 2`, `Eliminar Varios`), la retención configurable de `Media\` y los metadatos de autoría **Andrés Felipe Castilla Caselles — Ingeniería en Ciencias de la Computación e Inteligencia Artificial (UDES) | CC-Q**.

---

## 2. CORRECCIÓN DEFINITIVA DE LOS 2 ERRORES CRÍTICOS EN WINDOWS 10 / RUSTDESK E INSTALADOR ACTUALIZADO

### 2.1. Fin Definitivo de `FileNotFoundException: UIAutomationProvider, Version=8.0.0.0` (Despliegue ZIP dentro del Instalador Único)
- **Causa raíz:** Compilar `UDES.DisplayControl.exe` con `PublishSingleFile=true` extrae DLLs en `%TEMP%\.net\...`, donde Windows 10 / antivirus / RustDesk pueden bloquear o limpiar `UIAutomationProvider.dll` al construir controles `TextBox`.
- **Solución obligatoria:**
  1. En `src\UDES.DisplayControl\UDES.DisplayControl.csproj`:
     - Configura `<PublishSingleFile>false</PublishSingleFile>`, `<PublishTrimmed>false</PublishTrimmed>`, `<DebugType>none</DebugType>` y `<DebugSymbols>false</DebugSymbols>` para publicar `UDES.DisplayControl` como carpeta autocontenida completa con todas sus DLLs reales (incluida `UIAutomationProvider.dll`) junto al `.exe`, eliminando la dependencia de `%TEMP%\.net\`.
  2. En `src\UDES.DisplayControl.Installer\UDES.DisplayControl.Installer.csproj` y su lógica de instalación:
     - El instalador **sigue siendo un único `.exe` portátil para USB** (`<PublishSingleFile>true</PublishSingleFile>`, `<IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>`, `<IncludeAllContentForSelfExtract>true</IncludeAllContentForSelfExtract>`, `<PublishTrimmed>false</PublishTrimmed>`, `<DebugType>none</DebugType>`, `<DebugSymbols>false</DebugSymbols>`).
     - Reemplaza el recurso incrustado anterior (`UDES.DisplayControl.exe`) por `<EmbeddedResource Include="AppPayload.zip" LogicalName="AppPayload.zip" />` (creado con todo el contenido de `C:\Dev\UDES Pantalla\Ejecutable\`).
     - En el Paso 3 del asistente instalador:
       1. Cierra cualquier instancia previa de `UDES.DisplayControl`.
       2. Descomprime `AppPayload.zip` mediante `System.IO.Compression.ZipFile` en la carpeta elegida por el usuario (sobrescribiendo archivos anteriores sin tocar `%LocalAppData%\UDES Display Control\udes_pantalla.db` ni `Media\`).
       3. Crea el acceso directo en el Escritorio apuntando a `UDES.DisplayControl.exe` con `app_icon.ico`, configura el autoinicio si está marcado y actualiza el registro de desinstalación (`Andrés Felipe Castilla Caselles — UDES / CC-Q`).

### 2.2. Fin de `Error al inicializar el lienzo de transmisión: Object reference not set...` y Pantalla Negra
1. **Protección de ciclo de vida (`MainWindow.xaml.cs` y `DisplayWindow.xaml.cs`):**
   - Añade `private bool _isInitializing = true;` en `MainWindow` y protege **todos** los manejadores de eventos (`SelectionChanged`, `TextChanged`, `Checked`, `Unchecked`, `SizeChanged`) con `if (_isInitializing || !IsLoaded) return;`.
   - En `InitializeDisplayWindow()`, valida explícitamente que `_screenConfig`, `_dbService`, `_displayWindow`, `_displayWindow.CanvasVisual` y `LivePreviewRectangle` no sean `null` antes de asignar el `VisualBrush` o las coordenadas.
2. **Registro de diagnóstico (`error_log.txt`):**
   - Ante cualquier excepción capturada en `App.xaml.cs` o `InitializeDisplayWindow()`, escribe fecha, hora, mensaje y `StackTrace` completo en `Path.Combine(AppPaths.BaseDataDir, "error_log.txt")`.
3. **Modo Compatibilidad Gráfica (Windows 10 / RustDesk):**
   - Agrega en el modal **Configuración** una casilla `"Modo compatibilidad gráfica (activar si se ve pantalla negra en Windows 10 o RustDesk)"` vinculada a `_screenConfig.SoftwareRenderMode`.
   - En `App.xaml.cs` (al iniciar y al cambiar el ajuste), si `SoftwareRenderMode == true`, aplica `System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;`.

---

## 3. CALIBRACIÓN INMUTABLE UDES (`X:0, Y:250 — 321×241`) CON CHECK DE DESBLOQUEO Y ADAPTACIÓN TOTAL A `1024 × 768`

### 3.1. Protección Inmutable del Área de Pantalla (`ScreenConfigModal.xaml`, `ScreenConfig.cs` y `DisplayWindow.xaml.cs`)
- **Regla crítica de operación en la UDES:** Los valores calibrados físicamente mirando la pantalla gigante de la universidad son **inmutables por defecto** para garantizar que la transmisión siempre encaje al píxel y nadie los dañe accidentalmente:
  - **Pantalla:** `Pantalla 1 (Principal)`
  - **Posición X (px):** `0`
  - **Posición Y (px):** `250`
  - **Ancho (Width px):** `321`
  - **Alto (Height px):** `241`
- **Comportamiento obligatorio en `ScreenConfigModal.xaml` y `.xaml.cs`:**
  1. **Valores por defecto del sistema:** En `ScreenConfig.cs` y en instalaciones nuevas, los valores iniciales son `StartX = 0`, `StartY = 250`, `Width = 321`, `Height = 241`, `LockScreenArea = true`.
  2. **Campos bloqueados por defecto cada vez que se abre el modal:**
     - Al abrir `ScreenConfigModal`, el selector **`Pantalla / Monitor de Salida Destino`**, los 4 cuadros numéricos (**`Posición X`**, **`Posición Y`**, **`Ancho`**, **`Alto`**) y el botón de restauración inician **bloqueados (`IsEnabled="False"`)** con una etiqueta de estado clara: `"Calibración protegida (inmutable para evitar desajustes en la pantalla LED)"`.
  3. **Check de Desbloqueo Opcional:**
     - Coloca justo encima de esa sección una casilla **siempre desmarcada al abrir el modal**:
       **`"Permitir cambiar área de pantalla (desbloquear valores calibrados)"`**.
     - **Si NO está marcada:** Nadie puede editar `Pantalla`, `X`, `Y`, `Ancho` ni `Alto`, ni disparar cambios por error al tocar el desplegable de pantallas (los demás ajustes del modal —como Espera Global, Encuadre Global, FPS y Autoinicio— sí siguen editables normalmente).
     - **Si el usuario la marca:** Se habilitan de inmediato el selector de pantalla destino (para poder probar **Pantalla 2 / Extendida**), los 4 campos numéricos y el botón **`"Restaurar Calibración UDES (X:0, Y:250 — 321×241)"`** (que rellena `Pantalla 1`, `X = 0`, `Y = 250`, `Ancho = 321`, `Alto = 241` **sin que el evento `SelectionChanged` del desplegable reinicie `Y` a `0`**).
     - Al pulsar **`Aplicar`** y cerrar el modal, los nuevos valores (si fueron editados) se guardan en SQLite/JSON y la protección vuelve a quedar bloqueada la próxima vez que se abra.
  4. **Inmutabilidad física en `DisplayWindow.xaml.cs` (Sin arrastre accidental + Píxeles físicos exactos):**
     - Mantén una opción opcional solo visible cuando se desbloquea edición (`"Permitir mover Ventana LED con el ratón"`, desmarcada por defecto, `LockScreenArea = true`). Mientras `LockScreenArea == true`, **`DisplayWindow` NO ejecuta `DragMove()`** al hacer clic sobre ella (`Cursor="Arrow"`), impidiendo que la encargada la desplace por accidente ni 1 píxel.
     - Elimina el botón `"Centrar en (0,0)"` de `MainWindow` (o haz que respete la calibración y no mueva una ventana bloqueada a `0,0` rompiendo `Y=250`).
     - Configura `MinWidth="100"` y `MinHeight="100"` en `DisplayWindow` y aplica `StartX`, `StartY`, `Width`, `Height` usando píxeles físicos exactos (`SetWindowPos` Win32 o ajuste por factor DPI `TransformToDevice`), garantizando que `X:0, Y:250, 321×241` nunca se desfase por la escala de Windows 10 (tanto en Pantalla Completa como en Pantalla Dividida `50/50`).

### 3.2. `MainWindow` Ultracompacta y Posicionamiento Inteligente en `1024 × 768` (Cero Choque con la Ventana LED)
- **Problema real en el PC `1024 × 768` de la UDES:** La ventana principal abría demasiado ancha ocultando los botones `_ □ X` fuera de la pantalla y chocando con el área LED `X:0, Y:250, 321×241`.
- **Solución obligatoria (`MainWindow.xaml` y `MainWindow.xaml.cs`):**
  1. Reduce los límites mínimos de `MainWindow` a `MinWidth="540"` y `MinHeight="420"`.
  2. Crea un método `FitMainWindowToWorkArea()` llamado en `MainWindow_Loaded` y al aplicar cambios en `ScreenConfigModal`:
     - Obtiene `workArea = SystemParameters.WorkArea`.
     - **Caso A (Ventana LED en el monitor principal en el costado izquierdo, ej. `X < 100` y `Width <= 420`, como `X:0, Y:250, 321×241`):**
       - Calcula el espacio libre a la derecha de la ventana LED: `freeLeft = Math.Max(workArea.Left, ledRightDiu + 6)` y `availableRightWidth = workArea.Right - freeLeft - 4`.
       - Si `availableRightWidth >= MinWidth` (en `1024 × 768` quedan ~`694 px` libres): posiciona `MainWindow` exactamente a la derecha de la ventana LED (`Left = freeLeft`, `Top = workArea.Top + 4`, `Width = Math.Min(920, availableRightWidth)`, `Height = Math.Max(MinHeight, workArea.Height - 8)`). Así **el recuadro LED en `(0, 250, 321×241)` queda 100 % libre y toda `MainWindow` con sus botones `_ □ X` queda 100 % visible a su derecha**.
     - **Caso B (Ventana LED en Pantalla 2 Extendida u oculta):**
       - Abre centrada dentro de `workArea` con `Width = Math.Max(MinWidth, Math.Min(980, workArea.Width - 36))` y `Height = Math.Max(MinHeight, Math.Min(680, workArea.Height - 36))`, asegurando que jamás se salga de `workArea`.
  3. **Diseño fluido para anchos compactos (`540 px` a `720 px`):**
     - Barra superior con `WrapPanel` compacto para que ningún botón se recorte.
     - Columna derecha (**Vista Previa en Vivo**) compacta (`Width="225"`, `MinWidth="205"`, miniatura proporcional `196×147` en 4:3) para dejar máximo espacio útil a la lista de reproducción incluso a `694 px` de ancho.
     - Tarjetas de lista con controles compactos y `TextTrimming="CharacterEllipsis"`.
  4. **Modales adaptados a `1024 × 768`:**
     - En `ScreenConfigModal`, `SettingsModal`, `WindowPickerModal`, `SavedShortcutsModal`, `PauseConfigModal`, `CropAdjustModal` y `UserManualModal`: limita `MaxHeight` a `SystemParameters.WorkArea.Height - 24` y `MaxWidth` a `SystemParameters.WorkArea.Width - 24`, envolviendo el cuerpo central en `<ScrollViewer VerticalScrollBarVisibility="Auto">` y manteniendo la barra de botones inferior (`Aplicar`, `Cancelar`, `Guardar`) siempre fija y visible.

---

## 4. PRODUCTIVIDAD PARA LISTAS LARGAS (`MainWindow.xaml` y `.cs`)

### 4.1. Insertar Nuevos Archivos Justo Debajo del Ítem Seleccionado
- Permitir hacer clic en cualquier tarjeta de la lista para marcarla como **seleccionada** (borde azul `#014C97` y fondo suave `#EFF6FF`, visualmente distinto al badge `"EN AIRE"`).
- Mostrar una etiqueta discreta encima de la lista cuando haya selección activa: `"Los archivos nuevos se insertarán debajo de: #N [Nombre]"` con botón `"✕"` para limpiar la selección y volver a agregar al final.
- Al agregar uno o varios archivos (botón **Agregar Archivos** o arrastrando desde Windows Explorer):
  - Si hay un ítem seleccionado en `selectedIndex`, insertar los nuevos ítems en `selectedIndex + 1`, renumerar `DisplayOrder`, ajustar `LastPlayedIndex` si fue desplazado y guardar automáticamente en SQLite y JSON.
  - Si no hay selección, añadirlos al final de la lista como siempre.

### 4.2. Auto-Scroll Suave y Controlado al Arrastrar Tarjetas (`Drag & Drop`)
- Durante el arrastre de una tarjeta sobre `PlaylistListBox` (`DragOver`):
  - Detecta la posición vertical del cursor dentro del `ScrollViewer` de la lista.
  - Si entra en los **`65 px` superiores** o en los **`65 px` inferiores**, activa un `DispatcherTimer` (`20 ms`) que desplace `VerticalOffset` hacia arriba o abajo a una **velocidad moderada y controlada** (entre `4 px` y `11 px` por tick según cercanía al borde, evitando saltos bruscos).
  - Detén el timer al salir de esas zonas borde o al soltar/cancelar (`Drop`, `DragLeave`, `QueryContinueDrag`), manteniendo actualizados la tarjeta fantasma y el indicador azul de inserción.

---

## 5. DOBLE TRANSMISIÓN EXTERNA SIMULTÁNEA (`50/50`) Y BOTÓN `"OCULTAR VENTANA SIN PAUSAR"`

### 5.1. Dos Programas Externos Simultáneos en Pantalla Dividida (`DisplayWindow.xaml` y `.cs`)
- Permite proyectar **dos ventanas externas distintas al mismo tiempo** (una en **Zona 1** y otra en **Zona 2**), manteniendo también Programa + Carrusel UDES y Carrusel + Carrusel:
  - Gestiona dos canales de captura independientes en `DisplayWindow`:
    - Canal Zona 1 (`_capturedHwndZone1`, `_capturedTitleZone1`, imagen de Zona 1 / Completa).
    - Canal Zona 2 (`_capturedHwndZone2`, `_capturedTitleZone2`, imagen de Zona 2).
  - Al proyectar un programa desde **Transmitir Programa Abierto** o **Accesos Guardados** eligiendo **Zona 2 (50%)**, NO detengas la transmisión que esté activa en **Zona 1 (50%)** (y viceversa). Si estaba en `Pantalla Completa`, cambia automáticamente a `SplitVertical` para mostrar ambas transmisiones en simultáneo.
  - En el panel de **Vista Previa en Vivo**, muestra qué está activo en Zona 1 y Zona 2 con botones independientes para detener cada zona o intercambiarlas.

### 5.2. Botón `"Ocultar Ventana sin Pausar"` (Alternativa Real a Minimizar Navegadores)
- Agrega junto a cada transmisión externa activa un botón **`"Ocultar Ventana"`** que alterna a **`"Traer Ventana"`**.
- **Implementación en `Services/WindowCaptureService.cs`:**
  - Al pulsar **"Ocultar Ventana"**, guarda el `RECT` original (`GetWindowRect`) del `hwnd` y mueve la ventana fuera del escritorio visible mediante `SetWindowPos(hwnd, HWND_BOTTOM, -32000, -32000, width, height, SWP_NOACTIVATE | SWP_NOSIZE)` **sin minimizarla** (`IsIconic` sigue siendo `false`), logrando que desaparezca del monitor de la encargada mientras el video sigue capturándose fluido.
  - Al pulsar **"Traer Ventana"**, al detener la transmisión externa o al cerrar `UDES Display Control` (`Salir del Sistema`), **restaura obligatoriamente** cada `hwnd` oculto a sus coordenadas originales (`SetWindowPos` + `SW_RESTORE`) para que ningún navegador quede fuera de pantalla.
  - Si el usuario minimiza manualmente la ventana con `_` (`IsIconic(hwnd) == true`), muestra un aviso discreto en el panel derecho: `"Ventana minimizada por Windows: usa 'Ocultar Ventana' en lugar de minimizar para que el video no se congele"`.

---

## 6. ACTUALIZACIÓN DEL MANUAL DE USO ("TIPO LIBRO")
- Actualiza `Views/UserManualModal.xaml` conservando su formato visual tipo libro ilustrado (lenguaje sencillo sin tecnicismos) explicando:
  1. Que la **calibración oficial UDES (`X:0, Y:250 — 321×241`) está protegida por defecto** para evitar desajustes y cómo usar la casilla de desbloqueo si alguna vez soporte técnico requiere recalibrar o pasar a Pantalla Extendida (`Windows + P`).
  2. Cómo hacer clic en una fila para **insertar archivos justo debajo** y usar el **auto-scroll suave** al arrastrar tarjetas.
  3. Cómo transmitir **dos programas abiertos a la vez** en pantalla dividida (`50/50`).
  4. Cómo usar **"Ocultar Ventana"** en lugar de minimizar el navegador para trabajar sin que estorbe y sin congelar el video.
  5. Cuándo activar el **Modo Compatibilidad Gráfica** en Configuración si un PC con Windows 10 muestra pantalla negra.

---

## 7. ENTREGABLES OBLIGATORIOS
1. Código fuente actualizado y compilable sin errores en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\` y `C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\`.
2. Migración en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.8.sql` y esquema actualizado en `C:\Dev\UDES Pantalla\schema.sql`.
3. Publicación de `UDES.DisplayControl` en `C:\Dev\UDES Pantalla\Ejecutable\`, empaquetado de `AppPayload.zip` y actualización completa del instalador único `C:\Dev\UDES Pantalla\Instalador\UDES.DisplayControl.Installer.exe`.
4. Informe detallado en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\informes\informe-3.8.md`.