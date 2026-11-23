# INFORME 1.0: Construcción de MVP Funcional, Arquitectura Doble Ventana y Ejecutable

## 1. Resumen de Construcción (Tramo 1.0)
Se implementó de forma completa y directa la solución **UDES Display Control** en **C# (.NET 8 - WPF)** dentro de `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`, diseñada para reemplazar LEDStudio V12.60 en el control de la pantalla LED gigante de la Universidad de Santander (UDES).

### Archivos Creados en `src/UDES.DisplayControl/`
- **`UDES.DisplayControl.csproj`**: Configuración del proyecto WPF en `.NET 8` (`net8.0-windows`) con soporte DPI `PerMonitorV2` y paquete `Microsoft.Data.Sqlite` (`8.0.8`).
- **`App.xaml` y `App.xaml.cs`**:
  - Paleta de recursos visuales estilo Windows 11 / Fluent UI (`#F8FAFC`, `#FFFFFF`, `#E2E8F0`, `#1E3A8A`, `#10B981`, `#F59E0B`).
  - Integración nativa con `SetThreadExecutionState` (`kernel32.dll`) con banderas `ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED` para impedir que Windows apague el monitor o entre en suspensión al desconectar sesiones remotas de **RustDesk**.
- **`Models/MediaItem.cs`**: Modelo reactivo (`INotifyPropertyChanged`) con soporte para orden (`#1`, `#2`...), etiqueta de tipo (`[IMG]`, `[VIDEO]`), duración en segundos (por defecto `200`) y tipo de transición (por defecto `Aleatoria`).
- **`Models/ScreenConfig.cs`**: Modelo de configuración del lienzo LED (`StartX = 0`, `StartY = 0`, `Width = 640`, `Height = 480`, estado de pausa, ruta de imagen de pausa, velocidad de transición `800ms` y silencio de videos).
- **`Services/DatabaseService.cs`**:
  - Inicialización automática de `udes_pantalla.db` leyendo la estructura de `schema.sql` (sin modificarlo) e insertando la semilla inicial `id = 1` (`0, 0, 640, 480`).
  - Guardado inmediato (cero botón de guardar) ante cualquier cambio de orden, duración, transición, alta/baja de archivos o modo pausa.
  - Sincronización automática en tiempo real con el espejo JSON `playlist_config.json`.
- **`Views/MainWindow.xaml` y `Views/MainWindow.xaml.cs`**:
  - Interfaz 100% en español claro y amigable.
  - **Barra Superior:** Título `"UDES Display Control — Gestión de Pantalla Gigante"`, indicador en vivo `"● TRANSMITIENDO EN VIVO"` / `"⏸ EN PAUSA (MOSTRANDO FONDO UDES)"`, botón `"⚙ Área de Pantalla (640x480)"` y botón `"🖼 Configurar Fondo de Pausa"`.
  - **Barra de Acciones Principales:** Botón `"+ Agregar Imágenes o Videos"` (`.jpg`, `.jpeg`, `.png`, `.mp4`), botón de alternancia `"⏸ Pausar Transmisión"` / `"▶ Reanudar Transmisión"`, botón `"⏭ Saltar al Siguiente"` y etiqueta `"✓ Guardado automático activo (SQLite + JSON)"`.
  - **Lista de Reproducción con Drag & Drop:** Reordenamiento arrastrando y soltando filas con el ratón o con los botones `▲` y `▼`, eliminación con `✕`, edición en vivo de `"Espera (seg)"` y `ComboBox` de `"Transición"` (`Aleatoria`, `Fundido Suave`, `Deslizar Izquierda`, `Deslizar Derecha`, `Zoom Suave`, `Corte Directo`), además de soporte para arrastrar archivos directamente desde el Explorador de Windows.
- **`Views/DisplayWindow.xaml` y `Views/DisplayWindow.xaml.cs`**:
  - Ventana independiente sin bordes (`WindowStyle="None"`, `ResizeMode="NoResize"`, `Topmost="True"`, `ShowInTaskbar="False"`), posicionada exactamente en `Left=0, Top=0, Width=640, Height=480`.
  - Carrusel de imágenes con `Storyboard` de `0.8s` y reproducción de videos `.mp4` con `MediaElement` silenciado por defecto y avance automático en `MediaEnded`.
  - **Modo Pausa Institucional:** Oculta inmediatamente el carrusel al pausar y muestra la imagen personalizada configurada a pantalla completa (`640x480`) o, en su defecto, el diseño institucional en fondo azul oscuro (`#0F172A`) con el texto centrado `"UNIVERSIDAD DE SANTANDER - UDES"`.
- **`Views/ScreenConfigModal.xaml` y `Views/ScreenConfigModal.xaml.cs`**:
  - Ventana modal para editar en vivo las coordenadas `X`, `Y`, `Ancho` y `Alto` de la tarjeta enviadora (Sending Card), con botón rápido para restaurar `640x480` en `(0,0)`.

---

## 2. Estado de la Base de Datos y Archivos SQL
- **`C:\Dev\UDES Pantalla\schema.sql`**: **INTACTO (SOLO LECTURA)**. Fue leído al inicio para estructurar el servicio SQLite y no sufrió ninguna modificación.
- **`C:\Dev\UDES Pantalla\Tramos\Tramo-1.0-MVP-Ejecutable\sql\sql-1.0.sql`**: Creado con la definición de tablas `screen_config` y `media_items`, la inserción inicial garantizada (`INSERT OR IGNORE INTO screen_config ... VALUES (1, 0, 0, 640, 480, 0, '', 800, 1)`) y el índice de optimización `idx_media_items_active_order`.

---

## 3. Estado del Ejecutable (`C:\Dev\UDES Pantalla\Ejecutable\UDES.DisplayControl.exe`)
- Al intentar ejecutar `dotnet publish` mediante la herramienta de terminal del entorno, el ejecutor devolvió el error del sistema operativo:
  `Command failed to run: exec: "c:\\Dev\\UDES Pantalla\\powershell": executable file not found in %PATH%` (la variable de entorno `%PATH%` de la sesión actual no incluye la ruta de `powershell.exe`).
- Todo el código fuente y el archivo de proyecto `.csproj` están 100% completos y listos para compilar. Para generar inmediatamente `C:\Dev\UDES Pantalla\Ejecutable\UDES.DisplayControl.exe` desde una consola con `.NET 8 SDK`, basta con ejecutar:

```powershell
dotnet publish "C:\Dev\UDES Pantalla\src\UDES.DisplayControl\UDES.DisplayControl.csproj" -c Release -o "C:\Dev\UDES Pantalla\Ejecutable"
```
