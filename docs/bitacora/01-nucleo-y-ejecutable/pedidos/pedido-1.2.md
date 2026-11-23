# PEDIDO 1.2: Corrección de Excepción ClipToBounds en DisplayWindow, Recuadro de Vista Previa en Vivo y Ajuste de Autoguardado

## 1. PROBLEMAS DETECTADOS EN PRUEBA REAL DEL .EXE
1. Al abrir `UDES.DisplayControl.exe`, aparece un MessageBox con el error:
   `Error al inicializar el lienzo de transmisión: Set property 'System.Windows.UIElement.ClipToBounds' threw an exception.`
2. Se requiere ver dentro de `MainWindow` un **recuadro pequeño de Vista Previa en Vivo (Espejo de la Pantalla Gigante)** que muestre en tiempo real lo que está proyectando `DisplayWindow` (640x480), además de un botón para mostrar/ocultar la ventana física `DisplayWindow` en el monitor.
3. Al presionar `"Pausar Transmisión"` / `"Reanudar Transmisión"`, se dispara innecesariamente el aviso de `"Guardado automático activo (SQLite + JSON)"`.

## 2. REGLAS ESTRICTAS
1. **NO modifiques `C:\Dev\UDES Pantalla\schema.sql`** (SOLO LECTURA).
2. Todo se mantiene dentro de la carpeta `C:\Dev\UDES Pantalla\Tramos\Tramo-1.0-MVP-Ejecutable\`.
3. Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-1.0-MVP-Ejecutable\sql\sql-1.2.sql` indicando que no hay cambios de esquema SQL en este pedido.

## 3. CAMBIOS EXACTOS A APLICAR EN `src/UDES.DisplayControl/`

### 3.1. Eliminar el error `ClipToBounds` en `Views/DisplayWindow.xaml` y `Views/MainWindow.xaml`
- Busca todas las ocurrencias de `ClipToBounds` en `DisplayWindow.xaml`, `MainWindow.xaml`, `ScreenConfigModal.xaml` y `App.xaml`.
- **Elimina `ClipToBounds="True"`** de la etiqueta `<Window>` y de cualquier `<Border>` o control que lance excepción en XAML. Si necesitas recorte visual en `DisplayWindow`, usa únicamente un `<Grid x:Name="RootCanvas" Background="#0F172A">` limpio sin propiedades que fallen al parsear XAML.
- Asegúrate de que `RootCanvas` en `DisplayWindow.xaml` sea `public` o tenga una propiedad pública `Visual CanvasVisual => RootCanvas;` en `DisplayWindow.xaml.cs` para poder reflejarlo en vivo en `MainWindow`.

### 3.2. Agregar Recuadro de "Vista Previa en Vivo" en `Views/MainWindow.xaml`
- En `MainWindow.xaml`, divide la zona central en 2 columnas (`Grid.ColumnDefinitions`: `*` para la Lista de Reproducción a la izquierda, y `280` px a la derecha para el panel de **Vista Previa en Vivo**).
- En la columna derecha (`280` px), crea una tarjeta blanca limpia con título `"📺 Vista Previa en Vivo (640×480)"` que contenga:
  1. Un recuadro con proporción exacta 4:3 (`Width="240" Height="180"`, fondo `#0F172A`, borde redondeado) que muestre en tiempo real exactamente lo que está ocurriendo en `DisplayWindow` (usando un `<Rectangle Width="240" Height="180">` relleno con un `VisualBrush` cuyo `Visual` apunte a `RootCanvas` de `DisplayWindow`). Así se verá en vivo tanto el carrusel de imágenes/videos como el Fondo Institucional de la UDES cuando esté en pausa.
  2. Debajo del recuadro de vista previa, muestra el nombre del archivo actual en proyección y un botón de alternancia `"👁 Ocultar Ventana LED (Esquina 0,0)"` / `"👁 Mostrar Ventana LED (Esquina 0,0)"` para que el usuario pueda ocultar o mostrar la ventana flotante de 640x480 cuando hace pruebas en una sola pantalla.

### 3.3. Corregir el comportamiento del Guardado Automático al Pausar (`Views/MainWindow.xaml.cs`)
- Cuando el usuario haga clic en `"⏸ Pausar Transmisión"` o `"▶ Reanudar Transmisión"`, cambia inmediatamente el estado en vivo de `DisplayWindow` (mostrando el Fondo Institucional de Pausa o reanudando el carrusel), pero **NO llames a `SaveConfig()` ni actualices el texto/hora de `"✓ Guardado automático activo"`**.
- El guardado en SQLite/JSON y la actualización de la etiqueta `"✓ Guardado automático activo"` solo deben ejecutarse cuando el usuario:
  - Agregue, elimine o reordene archivos en la lista.
  - Cambie los segundos de espera o el tipo de transición de un archivo.
  - Cambie la imagen personalizada de Fondo de Pausa o las coordenadas X, Y, Ancho, Alto.

## 4. ENTREGABLES
1. Código actualizado y sin errores en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.
2. Archivo `C:\Dev\UDES Pantalla\Tramos\Tramo-1.0-MVP-Ejecutable\sql\sql-1.2.sql`.
3. Informe detallado en `C:\Dev\UDES Pantalla\Tramos\Tramo-1.0-MVP-Ejecutable\informes\informe-1.2.md`.