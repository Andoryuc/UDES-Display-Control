# INFORME 1.2: Corrección de Excepción `ClipToBounds`, Recuadro de Vista Previa en Vivo y Ajuste de Autoguardado

## 1. Diagnóstico del Error en Prueba Real
Al ejecutar `UDES.DisplayControl.exe`, el sistema de captura de errores implementado en el Pedido 1.1 mostró el mensaje exacto:
`Error al inicializar el lienzo de transmisión: Set property 'System.Windows.UIElement.ClipToBounds' threw an exception.`

**Causa raíz:** En WPF, la clase `System.Windows.Window` no soporta el valor `ClipToBounds="True"` y lanza una `InvalidOperationException` (`Window does not support ClipToBounds`) durante `InitializeComponent()` al parsear el XAML de `DisplayWindow.xaml`.

---

## 2. Cambios Aplicados en `src/UDES.DisplayControl/`

### 2.1. Eliminación de `ClipToBounds` y Exposición del Visual en `Views/DisplayWindow.xaml` y `Views/DisplayWindow.xaml.cs`
- Se eliminaron todas las ocurrencias de `ClipToBounds="True"` en `DisplayWindow.xaml` (tanto en `<Window>` como en `RootCanvas` y `PlaybackContainer`), dejando `<Grid x:Name="RootCanvas" Background="#0F172A">` limpio.
- Se verificaron `MainWindow.xaml`, `ScreenConfigModal.xaml` y `App.xaml` confirmando que no contienen `ClipToBounds`.
- En `DisplayWindow.xaml.cs`, se agregó la propiedad pública `public Visual CanvasVisual => RootCanvas;` para permitir el reflejo en tiempo real mediante `VisualBrush`.

### 2.2. Recuadro de "Vista Previa en Vivo (640×480)" en `Views/MainWindow.xaml` y `Views/MainWindow.xaml.cs`
- En `MainWindow.xaml`, la fila central (`Grid.Row="4"`) se dividió en dos columnas:
  - Columna izquierda (`Width="*"`): Lista de reproducción interactiva con Drag & Drop.
  - Columna derecha (`Width="280"`): Tarjeta blanca con título `"📺 Vista Previa en Vivo (640×480)"`.
- Dentro del panel de vista previa se incluyó:
  1. Un contenedor con relación de aspecto 4:3 (`Width="240" Height="180"`, fondo `#0F172A`) con un `<Rectangle x:Name="LivePreviewRectangle" Width="240" Height="180">` relleno con `<VisualBrush x:Name="LivePreviewBrush" Stretch="Fill"/>` conectado en vivo a `_displayWindow.CanvasVisual`.
  2. La etiqueta `TxtPreviewFileName` que muestra en tiempo real el archivo proyectado o el estado de pausa institucional.
  3. El botón de alternancia `BtnToggleDisplayWindow` (`"👁 Ocultar Ventana LED (Esquina 0,0)"` / `"👁 Mostrar Ventana LED (Esquina 0,0)"`) para ocultar o mostrar físicamente `DisplayWindow` durante pruebas en un único monitor.

### 2.3. Ajuste del Guardado Automático al Pausar/Reanudar (`Views/MainWindow.xaml.cs`)
- En `BtnTogglePause_Click`, al presionar `"⏸ Pausar Transmisión"` o `"▶ Reanudar Transmisión"`, se alterna de inmediato el estado en vivo de `DisplayWindow` (`_displayWindow?.SetPaused(...)`) y el indicador visual superior (`RefreshTopBarStatus()`), **sin** invocar `_dbService.SaveScreenConfig(_screenConfig)` ni actualizar la etiqueta/hora de `"✓ Guardado automático activo (SQLite + JSON)"`.
- El guardado en SQLite + JSON y el aviso de autoguardado se ejecutan exclusivamente al agregar, eliminar o reordenar archivos, cambiar segundos de espera o transición, o modificar la configuración del área de pantalla / imagen de fondo de pausa.

---

## 3. Entregables Generados
- Código actualizado en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.
- Constancia SQL en `C:\Dev\UDES Pantalla\Tramos\Tramo-1.0-MVP-Ejecutable\sql\sql-1.2.sql` (`C:\Dev\UDES Pantalla\schema.sql` intacto).
- Presente informe en `C:\Dev\UDES Pantalla\Tramos\Tramo-1.0-MVP-Ejecutable\informes\informe-1.2.md`.
