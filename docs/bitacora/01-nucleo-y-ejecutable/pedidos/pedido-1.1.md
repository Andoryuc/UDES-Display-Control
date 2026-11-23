# PEDIDO 1.1: Corrección de Cierre Silencioso al Iniciar el .EXE y Blindaje de Arranque WPF

## 1. DIAGNÓSTICO DEL PROBLEMA EN VIVO
Al ejecutar `C:\Dev\UDES Pantalla\Ejecutable\UDES.DisplayControl.exe`, el proceso inicia y llega a crear exitosamente `udes_pantalla.db` (16 KB) y `playlist_config.json` (336 Bytes), pero inmediatamente después se cierra sin mostrar `MainWindow` ni `DisplayWindow`. Esto indica una excepción no controlada durante `App.OnStartup`, `InitializeComponent()` o la carga de `MainWindow.xaml` / `DisplayWindow.xaml`.

## 2. REGLAS ESTRICTAS
1. **NO modifiques `C:\Dev\UDES Pantalla\schema.sql`** (SOLO LECTURA).
2. Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-1.1-Pruebas-y-Ajustes-En-Vivo\sql\sql-1.1.sql` indicando que no se requieren cambios de esquema en este tramo.
3. No intentes usar `powershell` si falla el `%PATH%`; inspecciona y corrige directamente los archivos en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.

## 3. CORRECCIONES OBLIGATORIAS A APLICAR EN `src/UDES.DisplayControl/`
Revisa archivo por archivo y corrige todos los puntos que provocan el cierre al arrancar:

1. **`App.xaml` y `App.xaml.cs` (Conflicto de `StartupUri` y Captura Global de Errores):**
   - Asegúrate de que NO exista conflicto entre `StartupUri` en `App.xaml` y la creación manual de `MainWindow` en `OnStartup`. Usa únicamente `OnStartup` en `App.xaml.cs` (eliminando `StartupUri` de `App.xaml`), instanciando `MainWindow`, asignándola a `this.MainWindow = mainWindow;`, configurando `ShutdownMode = ShutdownMode.OnMainWindowClose;` y llamando a `mainWindow.Show();`.
   - Agrega manejadores globales `DispatcherUnhandledException` y `AppDomain.CurrentDomain.UnhandledException` en `App.xaml.cs` que muestren un `MessageBox.Show` detallado en español y pongan `e.Handled = true;` para que la aplicación NUNCA se cierre silenciosamente.
   - Verifica que todos los `SolidColorBrush` y estilos en `App.xaml` sean válidos en WPF puro (no usar `CornerRadius` directamente en un `<Setter>` de `Button`, `TextBox` o `ComboBox`, ya que en WPF `Control` no tiene propiedad `CornerRadius` salvo dentro de una plantilla `<ControlTemplate>` o `<Style TargetType="Border">`).

2. **`Views/MainWindow.xaml` y `Views/MainWindow.xaml.cs` (Orden de Inicialización y Eventos):**
   - En el constructor de `MainWindow`, asegúrate de inicializar primero las colecciones y servicios (`_dbService`, `PlaylistItems`, `_config`) ANTES de que cualquier evento de XAML (`SelectionChanged`, `TextChanged`, `Checked`) pueda dispararse durante `InitializeComponent()`, o protege todos los manejadores de eventos verificando `if (!IsLoaded || _dbService == null) return;`.
   - Asegúrate de que `DisplayWindow` se cree y muestre de forma segura en el evento `Loaded` de `MainWindow` (envuelto en un bloque `try/catch`).

3. **`Views/DisplayWindow.xaml` y `Views/DisplayWindow.xaml.cs` (`MediaElement` y `Storyboards`):**
   - En `DisplayWindow.xaml`, el control `MediaElement` DEBE tener obligatoriamente `LoadedBehavior="Manual"` y `UnloadedBehavior="Manual"`. Si se llama a `.Stop()` o `.Play()` sin `LoadedBehavior="Manual"`, WPF lanza `InvalidOperationException` y cierra el programa al instante.
   - Verifica que los `Storyboard` y transformaciones (`RenderTransform` con `TransformGroup` conteniendo `ScaleTransform` y `TranslateTransform`) estén correctamente inicializados en el elemento visual antes de ejecutar cualquier animación.

4. **`Services/DatabaseService.cs` (Rutas Relativas Seguras):**
   - Usa `AppDomain.CurrentDomain.BaseDirectory` para ubicar `udes_pantalla.db` y `playlist_config.json`, y crea las tablas directamente con `CREATE TABLE IF NOT EXISTS` embebido en C# en caso de que `schema.sql` no esté en la misma subcarpeta del `.exe`.

## 4. ENTREGABLE FINAL
- Código corregido en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.
- Archivo `C:\Dev\UDES Pantalla\Tramos\Tramo-1.1-Pruebas-y-Ajustes-En-Vivo\sql\sql-1.1.sql`.
- Informe detallado de la causa raíz encontrada y corregida en `C:\Dev\UDES Pantalla\Tramos\Tramo-1.1-Pruebas-y-Ajustes-En-Vivo\informes\informe-1.1.md`.