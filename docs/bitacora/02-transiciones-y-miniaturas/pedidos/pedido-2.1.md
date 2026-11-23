# PEDIDO 2.1: Inicio Oculto de Ventana LED, Configuraciones Globales (Tiempo y Proporcional), Drag & Drop Visual Flotante y Transiciones Modernas

## 1. REGLAS ESTRICTAS DE EJECUCIÓN Y FLUJO SQL
1. **Sincronización coherente entre `sql-2.1.sql` y `schema.sql`:**
   - Lee primero `C:\Dev\UDES Pantalla\schema.sql`.
   - Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-2.0-Transiciones-y-Miniaturas\sql\sql-2.1.sql` con el añadido incremental (`ALTER TABLE screen_config ADD COLUMN default_duration_seconds INTEGER NOT NULL DEFAULT 200;` y `ALTER TABLE screen_config ADD COLUMN start_display_hidden INTEGER NOT NULL DEFAULT 1;`).
   - Actualiza también `C:\Dev\UDES Pantalla\schema.sql` integrando esas dos columnas en `CREATE TABLE screen_config` y en el `INSERT OR IGNORE` inicial.
2. **Ediciones directas:** Modifica los archivos en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\` sin usar la terminal.

---

## 2. CORRECCIONES Y MEJORAS DETECTADAS EN PRUEBA DE VIDEO

### 2.1. Ventana LED (`DisplayWindow`) Oculta por Defecto al Iniciar y al Reanudar (`MainWindow.xaml.cs` y `DisplayWindow.xaml.cs`)
- **Problema actual:** Al abrir el `.exe`, se muestra automáticamente `DisplayWindow` tapando la esquina superior izquierda del monitor. Peor aún, si el usuario la oculta y luego presiona `"Reanudar Transmisión"`, `DisplayWindow` vuelve a hacerse visible sola.
- **Solución obligatoria:**
  - `DisplayWindow` debe crearse y renderizar internamente (para que el `VisualBrush` de la **Vista Previa en Vivo** funcione siempre en tiempo real), pero **NO debe mostrarse en el monitor al iniciar** (o mantenerla fuera de vista / oculta por defecto con `_isDisplayWindowVisible = false` y el botón diciendo `"👁 Mostrar Ventana LED"`).
  - Nota técnica clave de WPF para `VisualBrush`: si una `Window` tiene `Visibility.Hidden` o `Collapsed`, WPF deja de pintar su `VisualBrush`. Para que `DisplayWindow` esté **100% oculta para el usuario en pantalla** pero el recuadro `"📺 Vista Previa en Vivo"` siga mostrando todo en tiempo real, cuando esté en modo oculto mueve `DisplayWindow` a coordenadas fuera del monitor (`Left = -10000, Top = -10000`, `ShowActivated = false`, `Topmost = false`) manteniendo su `Width` y `Height` reales; y solo cuando el usuario presione `"👁 Mostrar Ventana LED"`, colócala en `Left = _screenConfig.StartX, Top = _screenConfig.StartY, Topmost = true`.
  - Al presionar `"▶ Reanudar Transmisión"` o `"⏸ Pausar Transmisión"`, **respeta siempre el estado `_isDisplayWindowVisible`** (NUNCA muestres la ventana en `(0,0)` si el usuario la tiene oculta).

### 2.2. Quitar Texto `(640x480)` de la UI, Agrandar Modal `"⚙ Área de Pantalla"` y Ocultar Casilla `Media`
- En `MainWindow.xaml`:
  - Cambia el texto del botón superior de `"⚙ Área de Pantalla (640x480)"` a simplemente **`"⚙ Área de Pantalla"`**.
  - Cambia el título de la tarjeta derecha de `"📺 Vista Previa en Vivo (640×480)"` a simplemente **`"📺 Vista Previa en Vivo"`**.
  - Cambia en el selector de encuadre el texto `"Rellenar 640x480"` por simplemente **`"Rellenar Pantalla"`** (`Fill`), dejando las 3 opciones como: **`"Proporcional"`** (`Uniform`), **`"Rellenar Pantalla"`** (`Fill`) y **`"Recorte Centrado"`** (`UniformToFill`).
  - Oculta/elimina el `CheckBox` `"📁 Copiar archivos a carpeta local segura (Media)"` del panel derecho (deja `AutoCopyMedia = true` siempre activo internamente sin llenar la interfaz de opciones técnicas).
- En `Views/ScreenConfigModal.xaml`:
  - **Problema actual:** La ventana modal es muy pequeña y recorta la parte inferior de los botones `Restaurar`, `Cancelar` y `Aplicar`.
  - **Solución:** Usa `SizeToContent="Height"`, `MinHeight="480"`, `Width="460"`, con `Padding="24"` y suficiente margen inferior para que todos los controles y botones se vean completos y holgados.

### 2.3. Configuraciones Globales (Segundos Totales y Encuadre `Proporcional` Masivo + Persistencia Real)
- **Problema actual:**
  1. Si el usuario sube 5 o 20 imágenes y quiere cambiar los `200` segundos a `10` segundos, o poner todas en `Proporcional`, le toca editar fila por fila.
  2. Cuando el usuario cambia una fila a `Proporcional`, al pasar de imagen o cerrar y reabrir el `.exe`, no se conserva o no se refleja correctamente.
- **Solución obligatoria:**
  1. En `MainWindow.xaml` (barra de acciones rápidas o cabecera de la lista) y también dentro de `ScreenConfigModal.xaml`, agrega una barra limpia de **"Ajustes Globales para Toda la Lista"**:
     - **Espera Global (seg):** `TextBox` numérico (vinculado a `_screenConfig.DefaultDurationSeconds`, por defecto `200`) + botón **`"Aplicar tiempo a todos"`**. Al pulsarlo, cambia `DurationSeconds` en absolutamente todos los ítems de `_playlist`, guarda inmediatamente en SQLite (`udes_pantalla.db`) y JSON, y reinicia el contador actual si está reproduciendo. Además, cualquier imagen nueva que se agregue después nacerá con ese tiempo global configurado.
     - **Encuadre Global:** `ComboBox` (`Proporcional`, `Rellenar Pantalla`, `Recorte Centrado`, vinculado a `_screenConfig.DefaultStretchMode`) + botón **`"Aplicar encuadre a todos"`**. Al pulsarlo, actualiza `StretchMode` en todos los ítems de `_playlist`, refresca de inmediato la imagen actual en `DisplayWindow` y guarda en SQLite y JSON.
  2. **Persistencia garantizada de `Proporcional` (`StretchMode`):**
     - Verifica en `MainWindow.xaml` y `MainWindow.xaml.cs` que cuando el usuario cambie el `ComboBox` de Encuadre (`StretchMode`) en una fila individual (o con el botón global), se actualice `item.StretchMode`, se llame inmediatamente a `_displayWindow.UpdateCurrentItemStretch(item)` para verlo al instante en pantalla, y se ejecute `_dbService.SavePlaylist(_playlist)` guardando la columna `stretch_mode` en SQLite. Al abrir el `.exe`, `LoadPlaylist()` debe restaurar exactamente el `StretchMode` guardado en cada fila.

### 2.4. Drag & Drop Visual con Tarjeta Flotante ("Que se vea que lo estoy agarrando y moviendo")
- **Problema actual:** Al hacer clic y arrastrar una fila en la lista, no hay retroalimentación visual de que la fila está siendo agarrada y movida hasta que se suelta.
- **Solución obligatoria en `MainWindow.xaml` y `MainWindow.xaml.cs`:**
  - Agrega en cada fila un ícono visible de agarre a la izquierda (`"⠿"` con `Cursor="SizeAll"` y `ToolTip="Arrastrar para mover"`), permitiendo también arrastrar desde cualquier parte de la tarjeta (salvo cuando el clic sea sobre un `TextBox`, `ComboBox` o `Button`).
  - Durante el arrastre (`PreviewMouseMove` / `DragOver`):
    - Muestra un **`Popup` o `Canvas` superpuesto (`DragGhostPopup` / `DragGhostBorder`)** con `IsHitTestVisible="False"` y `Opacity="0.88"` que contenga la miniatura y el nombre del archivo arrastrado, **siguiendo en vivo las coordenadas del puntero del ratón** mientras el usuario sube o baja.
    - Atenúa la fila original (`Opacity="0.35"`) y resalta con un borde azul intenso (`#2563EB`, grosor `2.5`) la fila sobre la que está pasando el ratón para que el usuario vea claramente cómo se está moviendo y dónde va a quedar antes de soltar el clic.

### 2.5. Nuevas Transiciones Modernas y Atractivas (`DisplayWindow.xaml` y `DisplayWindow.xaml.cs`)
- **Problema actual:** Las transiciones simples de subir y bajar se sienten planas y antiguas, y el modo aleatorio repite efectos básicos.
- **Solución obligatoria:**
  - Actualiza la lista de transiciones disponibles (en el modelo, en los `ComboBox` y en `DisplayWindow`) por este catálogo moderno en español:
    1. `Aleatoria` (elige al azar entre las 6 animaciones modernas siguientes, **prohibiendo repetir la misma transición dos veces seguidas**).
    2. `Zoom Cinemático + Blur` (el contenedor entra con `ScaleX/Y` de `1.22` a `1.0`, `Opacity` de `0` a `1` y un `BlurEffect` cuyo `Radius` baja suavemente de `20` a `0` en `CubicEase`).
    3. `Giro 3D (Flip Suave)` (`ScaleTransform.ScaleX` anima desde `0.05` a `1.0` desde el centro `RenderTransformOrigin="0.5,0.5"` con `BackEase` `Amplitude="0.25"` y fundido).
    4. `Entrada Elástica (Pop-In)` (`ScaleX/Y` sube desde `0.75` a `1.0` con `BackEase` `EaseOut` `Amplitude="0.35"` y `Opacity` de `0` a `1`).
    5. `Barrido Diagonal Moderno` (combinación simultánea de `TranslateX` desde `180` a `0`, `TranslateY` desde `120` a `0` y `ScaleX/Y` desde `0.9` a `1.0` con `QuarticEase`).
    6. `Desplazamiento Suave + Escala` (entra lateralmente con curva de desaceleración `QuinticEase` mientras hace zoom de `1.1` a `1.0`).
    7. `Fundido Cruzado Suave` (`Opacity` con `SineEase` y micro-escala `1.04` a `1.0`).
    8. `Corte Directo` (instantáneo).
  - Cuando el usuario cambie manualmente la transición de una fila en la lista, si ese ítem es el que está `"● EN AIRE"`, ejecuta inmediatamente `TriggerTransitionAnimation(item.TransitionType)` en `DisplayWindow` para que el usuario vea de inmediato una demostración del efecto elegido en la Vista Previa.

---

## 3. ENTREGABLES OBLIGATORIOS
1. Código actualizado y compilable sin errores en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.
2. Migración diferencial en `C:\Dev\UDES Pantalla\Tramos\Tramo-2.0-Transiciones-y-Miniaturas\sql\sql-2.1.sql`.
3. Esquema maestro consolidado actualizado en `C:\Dev\UDES Pantalla\schema.sql`.
4. Informe detallado en `C:\Dev\UDES Pantalla\Tramos\Tramo-2.0-Transiciones-y-Miniaturas\informes\informe-2.1.md`.