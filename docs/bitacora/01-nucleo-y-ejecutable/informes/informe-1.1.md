# INFORME 1.1: Corrección de Cierre Silencioso al Iniciar el .EXE y Blindaje de Arranque WPF

## 1. Diagnóstico de la Causa Raíz
Al ejecutar `UDES.DisplayControl.exe`, la aplicación alcanzaba a instanciar `DatabaseService` y crear tanto `udes_pantalla.db` como `playlist_config.json`, pero se cerraba inmediatamente después debido a tres factores combinados en el ciclo de arranque de WPF:

1. **Secuencia prematura de ventanas con `StartupUri` en `App.xaml`:**
   - `App.xaml` tenía declarado `StartupUri="Views/MainWindow.xaml"`. Durante la ejecución del constructor de `MainWindow` (antes de que WPF pudiera mostrar `MainWindow` y asignarla como `Application.Current.MainWindow`), se creaba e invocaba `_displayWindow.Show()`. Esto provocaba que `DisplayWindow` fuera registrada internamente por WPF como la primera ventana de la aplicación y que se ejecutaran métodos visuales antes de que `MainWindow` terminara su inicialización.
2. **Comportamiento de `MediaElement` (`UnloadedBehavior="Stop"`) en `DisplayWindow.xaml`:**
   - En `DisplayWindow.xaml`, el control `DisplayVideo` (`MediaElement`) tenía `LoadedBehavior="Manual"`, pero `UnloadedBehavior="Stop"` mientras permanecía en estado `Visibility="Collapsed"`. Al llamar a `DisplayVideo.Stop()` dentro de `LoadInitialData()` -> `ApplyScreenConfig()` / `UpdatePlaylist()` antes de que el control tuviera un medio activo o estuviera cargado en el árbol visual, WPF podía disparar `InvalidOperationException` sin control.
3. **Ausencia de manejadores globales de excepciones en `App.xaml.cs`:**
   - Cualquier excepción durante `OnStartup`, `InitializeComponent()` o eventos tempranos de interfaz provocaba la terminación inmediata del proceso sin mostrar diagnóstico en pantalla.

---

## 2. Correcciones Aplicadas en `src/UDES.DisplayControl/`

### 2.1. `App.xaml` y `App.xaml.cs`
- Se eliminó `StartupUri="Views/MainWindow.xaml"` de `App.xaml` y se verificó que todos los `SolidColorBrush` de `Application.Resources` sean recursos puros de WPF sin propiedades inválidas en estilos base.
- En `App.xaml.cs`:
  - Se suscribieron los manejadores globales `DispatcherUnhandledException` (con `e.Handled = true;` y `MessageBox.Show` detallado en español) y `AppDomain.CurrentDomain.UnhandledException`.
  - En `OnStartup`, se configuró explícitamente `ShutdownMode = ShutdownMode.OnMainWindowClose;`, se instanció `MainWindow`, se asignó a `this.MainWindow = mainWindow;` y se invocó `mainWindow.Show();` dentro de un bloque `try/catch`.

### 2.2. `Views/MainWindow.xaml` y `Views/MainWindow.xaml.cs`
- En `MainWindow.xaml` se agregó el evento `Loaded="Window_Loaded"`.
- En el constructor de `MainWindow.xaml.cs`:
  - Se activó la bandera `_isLoadingUi = true;` y se inicializaron `_dbService` y `_screenConfig` **antes** de `InitializeComponent()`, evitando referencias nulas si algún control XAML dispara eventos durante la carga.
  - Se trasladó la creación y apertura de `DisplayWindow` (`new DisplayWindow()`, suscripción a `CurrentItemChanged`, `Show()` y `LoadInitialData()`) al evento `Window_Loaded`, envuelto en un bloque `try/catch`.
  - Se protegieron todos los manejadores de eventos interactivos (`SelectionChanged`, `LostFocus`, botones de acción) validando `if (_isLoadingUi || !IsLoaded || _dbService == null) return;` y usando acceso seguro `_displayWindow?.` en todas las llamadas.

### 2.3. `Views/DisplayWindow.xaml` y `Views/DisplayWindow.xaml.cs`
- En `DisplayWindow.xaml`, se configuró `DisplayVideo` con `LoadedBehavior="Manual"` y `UnloadedBehavior="Manual"`.
- En `DisplayWindow.xaml.cs`:
  - Se encapsuló la detención del video en `SafeStopVideo()` con bloque `try/catch` y limpieza de `Source`, así como `try/catch` al reproducir un archivo de video en `PlayCurrentItem()`.
  - En `ResetTransforms()`, se verificó e inicializó defensivamente el `TransformGroup` con `ScaleTransform` y `TranslateTransform` y se limpiaron las animaciones activas de las transformaciones antes de restablecer sus valores base.

### 2.4. `Services/DatabaseService.cs`
- Se aseguró el uso de `AppDomain.CurrentDomain.BaseDirectory` para `udes_pantalla.db` y `playlist_config.json`.
- En `ResolveSchemaSql()`, se embebió el esquema completo (`CREATE TABLE IF NOT EXISTS screen_config`, `CREATE TABLE IF NOT EXISTS media_items` y `CREATE INDEX IF NOT EXISTS idx_media_items_active_order`) como respaldo autónomo directo en C# cuando `schema.sql` no se encuentre junto al ejecutable.

---

## 3. Entregables Generados
- Código fuente corregido en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.
- Script SQL de constancia en `C:\Dev\UDES Pantalla\Tramos\Tramo-1.0-MVP-Ejecutable\sql\sql-1.1.sql` (`C:\Dev\UDES Pantalla\schema.sql` no fue modificado).
- Presente informe en `C:\Dev\UDES Pantalla\Tramos\Tramo-1.0-MVP-Ejecutable\informes\informe-1.1.md`.
