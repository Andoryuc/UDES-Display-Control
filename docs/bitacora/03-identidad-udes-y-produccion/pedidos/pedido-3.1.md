# PEDIDO 3.1: Corrección de Captura Externa, Pantalla Dividida 50/50, Accesos Web/App Guardados, Barra Compacta y Metadatos de Autoría

## 1. REGLAS ESTRICTAS DE EJECUCIÓN, ESTÁNDAR FORMAL Y FLUJO SQL
1. **Estándar Institucional Formal (Cero Emojis y Cero Paleta Multicolor):**
   - Mantén estrictamente prohibido el uso de emojis o caracteres pictográficos informales en todo el proyecto.
   - Conserva exclusivamente la paleta institucional de la Universidad de Santander (UDES): Azul Institucional (`#014C97`), Azul Marino Profundo (`#0B2545`), Dorado Institucional (`#CEA284`), neutros corporativos (`#F8FAFC`, `#FFFFFF`, `#CBD5E1`, `#0F172A`, `#475569`) y rojo sobrio (`#991B1B`) únicamente para acciones de detención/eliminación/cierre.
   - En todos los controles `<Image>` que muestren logotipos o el escudo de la UDES, usa obligatoriamente `Stretch="Uniform"` para respetar sus proporciones oficiales.
2. **Metadatos de Autoría en el Ejecutable (`UDES.DisplayControl.csproj`):**
   - Agrega en el `<PropertyGroup>` principal de `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\UDES.DisplayControl.csproj`:
     - `<Product>UDES Display Control</Product>`
     - `<Company>Universidad de Santander (UDES)</Company>`
     - `<Authors>Andrés Felipe Castilla Caselles</Authors>`
     - `<Copyright>Andrés Felipe Castilla Caselles — Ingeniería en Ciencias de la Computación e Inteligencia Artificial (UDES)</Copyright>`
     - `<Description>Sistema de Gestión y Transmisión Continua para Pantalla LED Gigante — Universidad de Santander (UDES)</Description>`
3. **Sincronización SQL (`sql-3.1.sql` y `schema.sql`):**
   - Lee primero `C:\Dev\UDES Pantalla\schema.sql`.
   - Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.1.sql` con la nueva tabla para accesos guardados de programas y páginas web:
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
   - Agrega esta misma definición `CREATE TABLE IF NOT EXISTS saved_shortcuts (...)` al archivo maestro `C:\Dev\UDES Pantalla\schema.sql` y en `DatabaseService.cs` dentro de `InitializeDatabase()`.

---

## 2. CORRECCIÓN DE ERRORES DETECTADOS EN PRUEBAS EN VIVO
1. **Arranque Inmediato de Captura de Programa Abierto (`Views/DisplayWindow.xaml.cs` y `Views/MainWindow.xaml.cs`):**
   - Al confirmar una ventana en `WindowPickerModal` y llamar a `StartExternalWindowCapture(IntPtr hwnd, string processName, string title)`:
     - Fuerza `IsPaused = false` (actualizando también el botón de pausa en `MainWindow` a `"Pausar Transmisión"` y el estado a `"TRANSMITIENDO EN VIVO"`).
     - Oculta `PauseOverlay`, `SingleMediaContainer` y `SplitLayoutGrid` (`Visibility.Collapsed`).
     - Muestra `LiveWindowCaptureImage` (`Visibility.Visible`), captura inmediatamente el primer fotograma (`CaptureAndRenderExternalFrame()`) sin esperar al primer tick del temporizador, y arranca `_captureTimer` (`40 ms`).
2. **Restauración Automática del Carrusel al Detener Transmisión Externa:**
   - En `StopExternalWindowCapture()`:
     - Detiene `_captureTimer` y oculta `LiveWindowCaptureImage` (`Visibility.Collapsed`, `Source = null`).
     - Restaura la visibilidad del contenedor correspondiente según `_config.LayoutMode` (`SingleMediaContainer` o `SplitLayoutGrid`) y llama inmediatamente a `ResumeOrPlayCurrentLayout()` para que la lista de reproducción vuelva al aire al instante sin requerir pausar/reanudar ni pulsar `Proyectar` manualmente.
3. **Pantalla Dividida `50/50` Funcional (`SplitVertical` y `SplitHorizontal`) y Continuidad en `Full`:**
   - En `DisplayWindow.xaml` y `DisplayWindow.xaml.cs`:
     - Agrega un contenedor `SplitLayoutGrid` (`Visibility.Collapsed` por defecto) con dos sub-lienzos independientes (`Zone1Host` y `Zone2Host`), cada uno con su propio control `Image`, `MediaElement` (con `LoadedBehavior="Manual"`), fondo institucional proporcional UDES y temporizador independiente (`_zone1Timer` y `_zone2Timer`).
     - Cuando `_config.LayoutMode == "SplitVertical"`: divide `SplitLayoutGrid` en dos columnas iguales (`*` y `*`) separadas por un divisor vertical de `2 px` en color `#CEA284`. `Zone1Host` reproduce en bucle los ítems activos con `ScreenZone == 1` y `Zone2Host` reproduce en bucle los ítems activos con `ScreenZone == 2`.
     - Cuando `_config.LayoutMode == "SplitHorizontal"`: divide `SplitLayoutGrid` en dos filas iguales (`*` y `*`) separadas por un divisor horizontal de `2 px` en color `#CEA284`.
     - **Regla Crítica al volver a Pantalla Completa (`_config.LayoutMode == "Full"`):** Oculta `SplitLayoutGrid`, detiene los temporizadores de zona, muestra `SingleMediaContainer` y reproduce **TODOS los elementos activos de la lista en orden (`display_order`) sin filtrar ni saltar los elementos que tengan `ScreenZone == 2`**.
4. **Scroll Suave y Barra de Desplazamiento Redondeada (`App.xaml` y `MainWindow.xaml`):**
   - En `PlaylistListBox` (y en el `DataGrid` de ventanas), configura `ScrollViewer.CanContentScroll="False"` y maneja `PreviewMouseWheel` desplazando suavemente en incrementos controlados (`scrollViewer.ScrollToVerticalOffset(scrollViewer.VerticalOffset - (e.Delta * 0.35))`).
   - Define en `App.xaml` un estilo global minimalista para `ScrollBar` vertical y horizontal (`Width="8"`, pista transparente `#F1F5F9`, barra deslizante redondeada `CornerRadius="4"` en `#94A3B8` que cambia a `#014C97` al pasar el cursor, sin botones de flecha cuadrados).
5. **Persistencia Exacta del Último Anuncio (`LastPlayedIndex`):**
   - Asegúrate de que durante la carga inicial de `MainWindow` no se sobreescriba `LastPlayedIndex` con `0`, y que al cerrar por `Salir del Sistema` se guarde el índice actual en `screen_config` para reanudar exactamente en ese anuncio al abrir nuevamente el `.exe`.

---

## 3. NUEVAS FUNCIONALIDADES Y MEJORAS DE EXPERIENCIA DE USUARIO
1. **Vista Previa en Vivo estilo Discord en el Selector de Ventanas (`Views/WindowPickerModal.xaml`):**
   - Divide `WindowPickerModal` (`Width="820"`, `Height="500"`) en dos columnas:
     - **Izquierda (`*`):** Lista limpia de ventanas abiertas (`Aplicación / Proceso` y `Título de Ventana`) con scroll suave.
     - **Derecha (`310 px`):** Panel de **Vista Previa de Ventana** (`280×180` en fondo `#0B2545` con borde `#CEA284`) alimentado por un `DispatcherTimer` cada `200 ms` que captura en vivo la ventana seleccionada en la lista mediante `WindowCaptureService.CaptureWindow(selected.Handle)` para que el operador verifique visualmente la ventana antes de proyectarla.
2. **Gestor de Accesos Guardados (Navegador + Página Web + Nombre Personalizado) (`Views/SavedShortcutsModal.xaml`):**
   - Reemplaza el botón `"Último Programa Guardado"` de la barra superior por **`"Accesos Guardados"`**.
   - Crea `Models/SavedShortcut.cs` (`Id`, `DisplayName`, `BrowserOrApp`, `ExecutablePath`, `TargetUrl`) y métodos CRUD en `DatabaseService.cs` (SQLite + JSON). La tabla debe iniciar **vacía** por defecto.
   - Al abrir `SavedShortcutsModal`:
     - **Formulario Superior ("Agregar Acceso Directo"):**
       - Campo de texto **Nombre del Acceso** (ej. *TeleUDES*, *Caracol TV*, *Canal RCN*, *YouTube*).
       - Selector **Navegador / Aplicación** que detecta automáticamente los instalados en el equipo (`Google Chrome`, `Brave`, `Opera`, `Microsoft Edge`, `Mozilla Firefox` o ruta personalizada).
       - Campo de texto **Enlace Web (URL opcional)** (ej. `https://...`).
       - Botón `"Guardar Acceso"`.
     - **Lista de Accesos Guardados:** Muestra cada acceso con su nombre, navegador y URL, junto con los botones `"Proyectar Ahora"` (estilo `#014C97`) y `"Eliminar"` (estilo `#991B1B`).
     - **Acción `"Proyectar Ahora"`:** Si el navegador/programa ya tiene una ventana abierta con esa página, la enfoca y proyecta; si no está abierto, ejecuta `Process.Start(new ProcessStartInfo { FileName = executablePath, Arguments = targetUrl, UseShellExecute = true })`, espera hasta `2.5 s` localizando su `IntPtr` principal y activa la transmisión en vivo en `DisplayWindow`.
3. **Aviso Discreto de Guardado (`MainWindow.xaml`):**
   - Elimina la etiqueta con reloj `"Guardado automático activo (SQLite + JSON) - HH:mm:ss"` de la barra de acciones superior.
   - Coloca una insignia flotante discreta en la esquina inferior derecha de la lista (`"Cambios guardados"` con borde `#CEA284` y texto `#014C97`, inicialmente `Opacity="0"`) que aparezca suavemente durante `2 segundos` cada vez que se guarde un cambio en base de datos y vuelva a ocultarse.
4. **Modo Barra Compacta al Transmitir (`MainWindow.xaml` y `MainWindow.xaml.cs`):**
   - Agrega en la barra de acciones superior el botón **`"Contraer Panel"`** (y un `CheckBox` discreto `"Contraer al transmitir"` en el encabezado o panel de ajustes).
   - Cuando se activa el modo compacto (o automáticamente al pulsar `"Reanudar Transmisión"` si la opción está marcada):
     - Se colapsa el área inferior (`MainContentGrid.Visibility = Visibility.Collapsed` y `FooterBar.Visibility = Visibility.Collapsed`) y se ajusta `MainWindow.Height = 158` (`MinHeight = 158`, `ResizeMode="CanMinimize"`), dejando visible únicamente el encabezado institucional UDES y la barra de botones de control rápido (`Agregar Archivos`, `Pausar Transmisión`, `Anterior`, `Siguiente`, `Transmitir Programa Abierto`, `Accesos Guardados`, `Expandir Panel`, `Salir del Sistema`).
     - Al pulsar `"Pausar Transmisión"` o `"Expandir Panel"`, `MainWindow` restaura automáticamente su tamaño completo (`Height = 750`, `MinHeight = 620`, `ResizeMode="CanResize"`) y muestra nuevamente toda la lista de reproducción y la vista previa.

---

## 4. ENTREGABLES OBLIGATORIOS
1. Código fuente actualizado, compilable sin errores y sin emojis en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.
2. Migración SQL incremental en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.1.sql`.
3. Esquema maestro consolidado actualizado en `C:\Dev\UDES Pantalla\schema.sql`.
4. Informe técnico detallado en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\informes\informe-3.1.md`.