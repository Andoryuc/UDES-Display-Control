# PEDIDO 3.2: Corrección en Vivo de Pantalla Dividida, Modo Contraído, Captura Fluida 30 FPS, Marca UDES en Lienzo LED y Accesos Guardados Automáticos

## 1. REGLAS ESTRICTAS DE EJECUCIÓN, ESTÁNDAR FORMAL Y FLUJO SQL
1. **Estándar Institucional Formal (Cero Emojis y Paleta UDES):**
   - Mantén estrictamente prohibido el uso de emojis o caracteres pictográficos informales en cualquier archivo `.xaml` o `.cs`.
   - Conserva exclusivamente la paleta oficial de la Universidad de Santander (UDES): Azul Institucional (`#014C97`), Azul Marino Profundo (`#0B2545`), Dorado Institucional (`#CEA284`), neutros corporativos (`#F8FAFC`, `#FFFFFF`, `#CBD5E1`, `#0F172A`, `#475569`) y rojo sobrio (`#991B1B`) únicamente para detención, eliminación o cierre.
2. **Sincronización SQL (`sql-3.2.sql` y `schema.sql`):**
   - Lee primero `C:\Dev\UDES Pantalla\schema.sql`.
   - Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.2.sql` consolidando la tabla `saved_shortcuts` (si no existe) y el índice de orden:
     ```sql
     CREATE TABLE IF NOT EXISTS saved_shortcuts (
         id INTEGER PRIMARY KEY AUTOINCREMENT,
         display_name TEXT NOT NULL,
         browser_or_app TEXT NOT NULL,
         executable_path TEXT DEFAULT '',
         target_url TEXT DEFAULT '',
         created_at DATETIME DEFAULT CURRENT_TIMESTAMP
     );
     ```
   - Actualiza `C:\Dev\UDES Pantalla\schema.sql` integrando `CREATE TABLE IF NOT EXISTS saved_shortcuts (...)` para que el esquema maestro refleje todas las tablas reales del sistema.

---

## 2. CORRECCIÓN CRÍTICA DE PANTALLA DIVIDIDA EN VIVO (`DisplayWindow.xaml` y `.xaml.cs`)
1. **Cambio Instantáneo sin Pausar ni Reanudar:**
   - En `DisplayWindow.xaml.cs`, el método `SetLayoutMode(string mode)` debe aplicar el cambio **en tiempo real e inmediatamente** cada vez que cambie el `ComboBox` `Disposición de Pantalla`:
     - Guarda `_config.LayoutMode = mode`.
     - Detiene y limpia los reproductores y temporizadores activos de `SingleMediaContainer`, `Zone1Host` y `Zone2Host`.
     - Reconfigura `SplitLayoutGrid` de forma limpia:
       - **`Full` (Pantalla Completa):** `SplitLayoutGrid.Visibility = Visibility.Collapsed`, `SingleMediaContainer.Visibility = Visibility.Visible`. Si `!_config.IsPaused`, reproduce de inmediato el elemento actual (`_currentIndex`) recorriendo **todos los elementos activos de la lista en orden sin filtrar `ScreenZone`**.
       - **`SplitVertical` (Izquierda / Derecha):** `SingleMediaContainer.Visibility = Visibility.Collapsed`, `SplitLayoutGrid.Visibility = Visibility.Visible`. Configura `SplitLayoutGrid` con **2 columnas iguales (`*` y `*`)** separadas por un divisor vertical de `2 px` en `#CEA284` (`ColumnDefinitions` activas, `RowDefinitions` limpias a 1 fila `*`). Si `!_config.IsPaused`, arranca de inmediato `Zone 1` y `Zone 2`.
       - **`SplitHorizontal` (Superior / Inferior):** `SingleMediaContainer.Visibility = Visibility.Collapsed`, `SplitLayoutGrid.Visibility = Visibility.Visible`. Configura `SplitLayoutGrid` con **2 filas iguales (`*` y `*`)** separadas por un divisor horizontal de `2 px` en `#CEA284` (`RowDefinitions` activas, `ColumnDefinitions` limpias a 1 columna `*`). Si `!_config.IsPaused`, arranca de inmediato `Zone 1` y `Zone 2`.
2. **Estética Lateral Limpia en División Horizontal (`Superior / Inferior`):**
   - En `MainWindow.xaml`, cuando `Disposición de Pantalla` sea `SplitHorizontal`, ajusta el encabezado/pie informativo de vista previa dividida de forma horizontal (`Orientation="Horizontal"`) para evitar textos apilados verticalmente en espacios estrechos.

---

## 3. CORRECCIÓN DEL MODO BARRA COMPACTA (`MainWindow.xaml` y `.xaml.cs`)
1. **Transición de Altura Atómica sin Recortes:**
   - Implementa `ApplyCompactState(bool isCompact)` en `MainWindow.xaml.cs`:
     - Si `isCompact == true`:
       - `MainContentGrid.Visibility = Visibility.Collapsed;`
       - `FooterBar.Visibility = Visibility.Collapsed;`
       - `this.ResizeMode = ResizeMode.NoResize;`
       - `this.MinHeight = 148; this.MaxHeight = 148; this.Height = 148;`
       - `BtnToggleCompactMode` muestra `"Expandir Panel"`.
     - Si `isCompact == false`:
       - `this.MaxHeight = double.PositiveInfinity; this.MinHeight = 620; this.Height = 750;`
       - `this.ResizeMode = ResizeMode.CanResize;`
       - `MainContentGrid.Visibility = Visibility.Visible;`
       - `FooterBar.Visibility = Visibility.Visible;`
       - `BtnToggleCompactMode` muestra `"Contraer Panel"`.
   - Asegúrate de que al pulsar `"Pausar Transmisión"` o `"Expandir Panel"`, se llame siempre a `ApplyCompactState(false)` **antes** de actualizar el contenido, evitando que `MainContentGrid` quede aplastado dentro de `148 px`.

---

## 4. IDENTIDAD VISUAL UDES VISIBLE EN EL LIENZO LED (`DisplayWindow.xaml`)
1. **Marca Institucional en Modo Proporcional y Captura Externa:**
   - En `DisplayWindow.xaml`, dentro de `ProportionalBrandBackdrop` (visible detrás del reproductor en modo `Proporcional` / `Uniform`), renderiza de forma nítida:
     - Degradado institucional `#014C97` a `#0B2545` con borde fino `#CEA284`.
     - En la franja superior e inferior (visibles cuando un video o página panorámica `16:9` se ajusta dentro de `640×480` dejando bandas arriba y abajo), coloca el logotipo oficial `pack://application:,,,/Assets/logo_udes_blanco.png` (`Height="34"`, `Stretch="Uniform"`) y la leyenda institucional `"UNIVERSIDAD DE SANTANDER — UDES | VIGILADA MINEDUCACIÓN"`, de modo que la identidad de la universidad sea siempre visible en la pantalla gigante.

---

## 5. CAPTURA EXTERNA FLUIDA (30 FPS SIN PANTALLA NEGRA NI EFECTO ESPEJO)
1. **Captura DWM de Alto Rendimiento (`Services/WindowCaptureService.cs`):**
   - Obtén los límites exactos de la ventana objetivo mediante `DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, ...)` (con respaldo `GetWindowRect`).
   - Si la ventana objetivo no está minimizada (`!IsIconic(hwnd)`) y no está solapada por `DisplayWindow` (o cuando `DisplayWindow` está oculta / en monitor secundario), captura directamente la región de pantalla mediante `Graphics.CopyFromScreen` / `BitBlt` (`SRCCOPY`) sobre el escritorio DWM. Esto captura videos acelerados por hardware (YouTube, Caracol, RCN, fútbol en directo) de forma fluida (`33 ms` / `30 FPS`) y sin cuadros negros por overlays de GPU.
   - Si la ventana objetivo está minimizada u oculta detrás de `DisplayWindow`, usa `PrintWindow(hwnd, hdc, 2)` (`PW_RENDERFULLCONTENT`) como respaldo seguro.
   - Incluye un método `PositionWindowOutsideLedArea(IntPtr hwnd)` que, si la ventana capturada está sobre la esquina `(0,0)` donde vive el lienzo `640×480`, la desplace automáticamente a `Left=650, Top=0` para evitar cualquier efecto espejo recursivo.

---

## 6. ACCESOS GUARDADOS AUTOMÁTICOS (`Views/SavedShortcutsModal.xaml` y `.xaml.cs`)
1. **Eliminación del Desplegable Fijo y Detección Automática desde la Transmisión Activa:**
   - Elimina el `ComboBox` con nombres estáticos de navegadores.
   - Reemplázalo por un campo de texto claro **`Aplicación / Navegador (.exe)`** acompañado del botón **`Examinar (.exe)...`** (que abre por defecto en `Environment.SpecialFolder.ProgramFiles`).
   - Agrega un método `WindowCaptureService.GetActiveCaptureInfo()` que exponga el proceso actual en transmisión (`ProcessId`, `ProcessName`, `ExecutablePath` vía `Process.MainModule.FileName`, `WindowTitle` y extracción automática de la URL activa de la barra de direcciones mediante `System.Windows.Automation.AutomationElement` para navegadores Chromium/Opera/Edge/Brave/Firefox).
   - **Pre-llenado Automático al Abrir `SavedShortcutsModal`:**
     - Si actualmente hay un programa externo en transmisión (`IsExternalCaptureActive`), al abrir `SavedShortcutsModal` se rellenan **automáticamente**:
       - `Nombre del Acceso`: el título limpio de la ventana en transmisión (editable).
       - `Aplicación / Navegador (.exe)`: la ruta real del ejecutable en transmisión.
       - `Enlace Web (URL)`: la URL detectada automáticamente de la pestaña activa (o lista para pegar si no se pudo leer).
     - Si no hay transmisión externa activa, permite pulsar `Examinar (.exe)...` (o seleccionar de los ejecutables realmente detectados en `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths`).
   - Al pulsar **`Proyectar Ahora`** en un acceso guardado, lanza el ejecutable con la URL, lo posiciona fuera del área `640×480` (`Left=650, Top=0`) y comienza su captura en vivo de inmediato.

---

## 7. VELOCIDAD DE SCROLL UNIFORME EN TODA LA APLICACIÓN
1. **Desplazamiento Suave Estandarizado:**
   - Aplica un manejador unificado `SmoothScrollHelper` (`CanContentScroll="False"` y `PreviewMouseWheel` con `e.Delta * 0.85`) en todos los controles con scroll de la aplicación (`MainWindow`, `UserManualModal`, `WindowPickerModal`, `SavedShortcutsModal`, `ScreenConfigModal` y `PauseConfigModal`) para que todos tengan exactamente la misma velocidad y suavidad.

---

## 8. ENTREGABLES OBLIGATORIOS
1. Código fuente actualizado y compilable sin errores en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.
2. Migración SQL en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.2.sql`.
3. Esquema maestro consolidado actualizado en `C:\Dev\UDES Pantalla\schema.sql`.
4. Informe técnico de cierre en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\informes\informe-3.2.md`.