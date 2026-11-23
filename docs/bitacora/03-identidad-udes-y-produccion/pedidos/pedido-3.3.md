# PEDIDO 3.3: Corrección de Captura Aislada de Ventana, Z-Index de Marca UDES, Vista Dividida Limpia y Altura de Barra Compacta

## 1. REGLAS ESTRICTAS DE EJECUCIÓN
1. **No modificar lo que ya funciona correctamente:** Conserva intactos el scroll suave (`SmoothScrollHelper`), la vista previa en `WindowPickerModal`, el pre-llenado de `SavedShortcutsModal`, la persistencia SQLite/JSON y el estilo formal UDES sin emojis.
2. **Sincronización SQL (`sql-3.3.sql`):** Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.3.sql` indicando que no se requieren cambios de esquema en este ajuste (`-- Sin cambios de esquema en Tramo 3.3`).

---

## 2. CORRECCIONES OBLIGATORIAS EN `src/UDES.DisplayControl/`

### 2.1. Captura Aislada de Ventana (Sin Capturar Todo el Monitor) (`Services/WindowCaptureService.cs`)
- **Causa del error en video:** El uso prioritario de `BitBlt` sobre el escritorio (`GetDC(IntPtr.Zero)`) con escalado DPI de Windows capturaba toda la pantalla del monitor en lugar de la ventana seleccionada.
- **Corrección:**
  1. En `CaptureWindow(...)`, utiliza **siempre como método principal** `PrintWindow(hwnd, hdcMem, 2)` (`PW_RENDERFULLCONTENT = 2`) sobre un bitmap del tamaño exacto de `GetClientRect` / `GetWindowRect` de la ventana objetivo. Esto extrae **exclusivamente** el contenido de esa ventana (Opera, Chrome, Explorer, etc.) sin capturar el fondo del escritorio ni depender del escalado DPI del monitor.
  2. Solo si el frame resultante de `PrintWindow` resulta completamente negro (píxeles RGB = 0), aplica el respaldo `BitBlt` ajustando las coordenadas físicas con el factor DPI real (`VisualTreeHelper.GetDpi`).
  3. Al lanzar una URL desde `SavedShortcutsModal`, no fuerces cambios de tamaño bruscos si el navegador ya está abierto; únicamente asegúrate de que no esté minimizado (`ShowWindow(hwnd, SW_RESTORE)` solo si `IsIconic(hwnd)`).

### 2.2. Logotipo UDES Estricto Detrás del Contenido (Sin Tapar Videos ni Imágenes) (`Views/DisplayWindow.xaml`)
- **Causa del error en video:** Los encabezados y logotipos de `ProportionalBrandBackdrop` se dibujaban encima o invadiendo las franjas visibles del video/imagen.
- **Corrección:**
  1. En `SingleMediaContainer` (`DisplayWindow.xaml`), asigna `Panel.ZIndex="0"` a `ProportionalBrandBackdrop` y `Panel.ZIndex="10"` a `DisplayImage` y `DisplayVideo` para que el contenido multimedia siempre esté por encima.
  2. Dentro de `ProportionalBrandBackdrop`, elimina las barras de texto invasivas superior e inferior; deja únicamente el degradado institucional `#014C97` → `#0B2545`, un filete interior fino de `1 px` en `#CEA284` y una marca de agua institucional discreta en la esquina inferior derecha (`Height="18"`, `Opacity="0.45"`) que jamás cubra el área central del video o imagen.

### 2.3. Pantalla Dividida `50/50` Limpia y Ocultamiento de Selector de Zona en `Full` (`DisplayWindow.xaml` y `MainWindow.xaml`)
- **Corrección en `DisplayWindow.xaml`:**
  - En `Zone1ProportionalBackdrop` y `Zone2ProportionalBackdrop` dentro de `SplitLayoutGrid`, elimina los textos y logotipos duplicados dentro de cada mitad; deja únicamente el fondo limpio `#0B2545` detrás de cada reproductor (`Panel.ZIndex="0"`, reproductores en `Panel.ZIndex="10"`) y la línea divisoria dorada `#CEA284` de `2 px` entre ambas zonas.
- **Corrección en `MainWindow.xaml` y `MainWindow.xaml.cs`:**
  - Oculta el selector `Zona 1 / Zona 2` en cada tarjeta de `PlaylistListBox` cuando `Disposición de Pantalla` esté en `"Pantalla Completa (Zona Única)"` (`Full`), mostrándolo únicamente cuando se seleccione `SplitVertical` o `SplitHorizontal`.

### 2.4. Altura Completa del Modo `Contraer Panel` y Centrado Inicial (`MainWindow.xaml` y `.xaml.cs`)
- **Corrección de `ApplyCompactState(bool isCompact)`:**
  - En `MainWindow.xaml`, evita que la barra de herramientas (`WrapPanel`) se corte al contraer: cuando `isCompact == true`, ajusta `MinHeight = 195`, `MaxHeight = 195`, `Height = 195` (o usa `SizeToContent.Height`) para que ambas filas de botones (`Agregar Archivos`, `Accesos Guardados`, `Detener Transmisión Externa`, etc.) queden **100% visibles sin recortes**.
- **Centrado exacto en área de trabajo:**
  - En `MainWindow_Loaded`, centra la ventana dentro de `SystemParameters.WorkArea` (`Left = WorkArea.Left + (WorkArea.Width - Width) / 2`, `Top = WorkArea.Top + (WorkArea.Height - Height) / 2`) para que nunca aparezca pegada o recortada en los bordes al iniciar.

---

## 3. ENTREGABLES OBLIGATORIOS
1. Código fuente corregido y compilable en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.
2. Archivo `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.3.sql`.
3. Informe de cierre en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\informes\informe-3.3.md`.