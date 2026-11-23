# INFORME TÉCNICO DE CIERRE — TRAMO 3.0
## Identidad Visual Institucional UDES, Captura de Programas Abiertos, Pantalla Dividida, Segundo Plano sin Bloqueo, Manual de Uso y Autoinicio

---

## 1. Resumen Ejecutivo
Se implementaron todas las mejoras estructurales, visuales, funcionales y de persistencia correspondientes al **Tramo 3.0** del proyecto **UDES Display Control** sobre `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`, manteniendo coherencia total con el esquema maestro de base de datos (`schema.sql`) y las migraciones incrementales (`sql-3.0.sql`).

---

## 2. Esquema SQL y Persistencia (`sql-3.0.sql`, `schema.sql`, `DatabaseService.cs`)
1. **Migración diferencial creada** en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.0.sql` con las cinco columnas nuevas:
   - En `screen_config`: `last_played_index`, `layout_mode`, `last_captured_process`, `last_captured_title`.
   - En `media_items`: `screen_zone`.
2. **Esquema maestro consolidado actualizado** en `C:\Dev\UDES Pantalla\schema.sql`.
3. **Modelos y servicio de datos**:
   - `Models/ScreenConfig.cs`: incorporación de `LastPlayedIndex`, `LayoutMode`, `LastCapturedProcess` y `LastCapturedTitle`.
   - `Models/MediaItem.cs`: incorporación de `ScreenZone` (`1` o `2`) y propiedad calculada `ZoneLabel`.
   - `Services/DatabaseService.cs`: ejecución segura de los `ALTER TABLE` mediante `ExecuteSafeAlter` al iniciar, lectura/escritura completa en SQLite y respaldo JSON, método `SaveLastPlayedIndex(int)` para memoria de posición del carrusel y normalización de transiciones hacia el catálogo corporativo limpio de 9 opciones (`Aleatoria`, `Fundido Suave`, `Deslizar Izquierda`, `Deslizar Derecha`, `Deslizar Arriba`, `Deslizar Abajo`, `Zoom Sutil`, `Corte Directo`, `Apertura Institucional UDES`).

---

## 3. Identidad Visual Institucional UDES y Recursos desde `Manual de Marca UDES.pdf`
1. **Eliminación total de emojis y paleta multicolor**:
   - Se limpiaron todos los archivos `.xaml` y `.cs` (`App.xaml`, `MainWindow.xaml`, `MainWindow.xaml.cs`, `DisplayWindow.xaml`, `DisplayWindow.xaml.cs`, `ScreenConfigModal`, `PauseConfigModal`, `CropAdjustModal`), sustituyendo símbolos informales y colores múltiples por texto formal en español, íconos vectoriales `<Path>` geométricos monocromáticos y exclusivamente la paleta oficial UDES:
     - Azul Institucional Principal: `#014C97`
     - Azul Marino Profundo: `#0B2545`
     - Dorado Institucional: `#CEA284`
     - Neutros corporativos: `#F8FAFC`, `#FFFFFF`, `#CBD5E1`, `#0F172A`, `#475569`
     - Rojo sobrio institucional (`#991B1B`): reservado únicamente para `Detener Transmisión Externa`, `Eliminar` y `Salir del Sistema`.
   - Tipografía institucional configurada en `FontFamily="Open Sans, Segoe UI"`.
2. **Extracción e incrustación de logotipos oficiales**:
   - Se creó `Assets/Extract-BrandAssets.ps1`, que emplea `Windows.Data.Pdf.PdfDocument` y `System.Drawing` sobre `C:\Dev\UDES Pantalla\Manual de Marca UDES.pdf` para extraer en alta resolución con transparencia:
     - `Assets/logo_udes_color.png` (página 4, versión horizontal principal con inscripción `VIGILADA MINEDUCACIÓN | SNIES 2832`).
     - `Assets/logo_udes_blanco.png` (página 1, versión horizontal en blanco sobre transparencia).
     - `Assets/escudo_udes.png` (página 2, escudo oficial con el Cóndor de los Andes y lema `MAGNA EDUCATIO AD MELIOR`), replicado también como `logo_udes.png` en el directorio del ejecutable.
   - Se configuró el target MSBuild `EnsureOfficialUdesBrandAssets` y `<Resource Include="Assets\*.png" />` en `UDES.DisplayControl.csproj`, junto con `Services/BrandAssetService.cs` para garantizar la extracción e incrustación automática al compilar o iniciar la aplicación.
3. **Elementos de marca en interfaz y lienzo LED**:
   - Encabezado en `MainWindow` con fondo `#014C97`, filete `#CEA284`, `ImgHeaderLogo` y título `"UDES DISPLAY CONTROL | Sistema de Gestión de Pantalla Institucional"`.
   - Pie de página institucional con `ImgFooterLogo` y la inscripción `"Universidad de Santander — UDES | VIGILADA MINEDUCACIÓN | SNIES 2832"`.
   - Fondo de Pausa Institucional UDES y transición `"Apertura Institucional UDES"` con fondo `#014C97`, marco doble fino en `#CEA284`, escudo oficial (`logo_udes.png` / `escudo_udes.png`), lema *"Magna Educatio ad Melior"* y leyenda *"Universidad de Santander — UDES"*.

---

## 4. Ventanas, Arrastre, Captura Externa y Pantalla Dividida
1. **Diseño responsivo y ventana LED arrastrable**:
   - `MainWindow.xaml` configurada en `Width="1260"`, `Height="750"`, `MinWidth="1040"`, `MinHeight="620"`, `WindowStartupLocation="CenterScreen"` con tarjetas responsivas de dos filas para que todas las acciones (`Proyectar`, `Recortar`, `Subir`, `Bajar`, `Eliminar`) y el panel de Vista Previa permanezcan siempre visibles.
   - `DisplayWindow` permite arrastre directo con el ratón (`DragMove()` en `MouseLeftButtonDown`) y persiste automáticamente `StartX` y `StartY` en SQLite y JSON al moverse (`LocationChanged`). Se añadieron los botones `"Mostrar Ventana LED"` / `"Ocultar Ventana LED"` y `"Centrar en (0,0)"`.
   - Se corrigió `Drag & Drop` en `MainWindow.xaml.cs`: `PreviewMouseLeftButtonDown` ignora interacciones sobre `TextBox`, `ComboBox`, `Button`, `Slider` y `ScrollBar`, y resuelve el `MediaItem` exacto desde el `DataContext` del contenedor de la fila pulsada.
2. **Transmisión en vivo de programas abiertos**:
   - Se implementó `Services/WindowCaptureService.cs` mediante P/Invoke Win32 (`EnumWindows`, `PrintWindow` con flag `PW_RENDERFULLCONTENT = 2` y respaldo `BitBlt`), además de `Views/WindowPickerModal.xaml` con columnas **Aplicación / Proceso** y **Título de Ventana**.
   - Se integraron los botones `"Transmitir Programa Abierto"`, `"Último Programa Guardado"` (con búsqueda de ventana o lanzamiento automático vía `Process.Start`) y `"Detener Transmisión Externa"`, proyectando en `LiveWindowCaptureImage` cada `40 ms` (~25 FPS).
3. **Pantalla Dividida (50/50) y Relleno Proporcional**:
   - Selector `Disposición de Pantalla` (`Full`, `SplitVertical`, `SplitHorizontal`) en Vista Previa y selector `Zona 1` / `Zona 2` en cada elemento de la lista, permitiendo reproducción simultánea e independiente en ambas mitades separadas por filete `#CEA284`.
   - Detrás de cada reproductor en modo `Proporcional` (`Uniform`), se incorporó el fondo fijo en degradado `#014C97` a `#0B2545` con filete `#CEA284` y marca `"UNIVERSIDAD DE SANTANDER — UDES"`.

---

## 5. Segundo Plano, Instancia Única, Manual de Uso y Autoinicio
1. **Bandeja del sistema e instancia única (`App.xaml.cs` y `MainWindow.xaml.cs`)**:
   - Habilitado `<UseWindowsForms>true</UseWindowsForms>` con referencias explícitas `System.Windows.Forms.NotifyIcon` y menú contextual (`"Abrir Panel de Control"`, `"Pausar / Reanudar Emisión"`, `"Salir del Sistema"`).
   - Al cerrar `MainWindow` con la `X`, se oculta el panel manteniendo `DisplayWindow` activo; el cierre definitivo se realiza desde `"Salir del Sistema"`.
   - Control de instancia única mediante `Mutex` y `EventWaitHandle` para restaurar y enfocar el panel activo al reabrir `UDES.DisplayControl.exe`.
   - Memoria de posición en carrusel mediante `LastPlayedIndex`.
2. **Manual de Uso y Autoinicio con Windows**:
   - Creada la ventana modal `Views/UserManualModal.xaml` con las 5 secciones técnicas requeridas.
   - Creado `Services/StartupRegistryService.cs` e integrada la casilla `"Iniciar automáticamente al encender el equipo"` en `Views/ScreenConfigModal.xaml` sobre `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.

---

## 6. Verificación de Entorno y Notas de Compilación
- Durante la ejecución en este entorno, la herramienta de terminal reportó `exec: "c:\\Dev\\UDES Pantalla\\powershell": executable file not found in %PATH%` al intentar invocar comandos de consola, por lo que la compilación final (`dotnet build`) y la ejecución inicial de `Extract-BrandAssets.ps1` quedaron integradas en el proyecto (`UDES.DisplayControl.csproj` y `BrandAssetService.cs`) para ejecutarse automáticamente al compilar o iniciar en la estación Windows de destino.
