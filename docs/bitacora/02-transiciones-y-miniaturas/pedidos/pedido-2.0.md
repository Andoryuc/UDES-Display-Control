# PEDIDO 2.0: Telemetría en Tiempo Real, Miniaturas Visuales, Motor Completo de Transiciones, Resaltado "EN AIRE" y Blindaje de Archivos Locales

## 1. REGLAS ESTRICTAS DE EJECUCIÓN Y FLUJO SQL
1. **Sincronización coherente entre `sql-2.0.sql` y `schema.sql`:**
   - Primero lee `C:\Dev\UDES Pantalla\schema.sql` para conocer el estado actual de la base de datos.
   - Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-2.0-Transiciones-y-Miniaturas\sql\sql-2.0.sql` escribiendo **únicamente el añadido incremental (migración diferencial)** de este tramo (`ALTER TABLE` para las nuevas columnas de `screen_config` y `media_items`).
   - Luego **actualiza directamente `C:\Dev\UDES Pantalla\schema.sql`** integrando esas mismas columnas nuevas en las definiciones `CREATE TABLE` y en el `INSERT OR IGNORE` inicial, y quitando el comentario de "solo lectura", de modo que `sql-2.0.sql` sea exactamente el diferencial añadido y `schema.sql` quede como el esquema maestro consolidado al día.
2. **Ediciones limpias y directas:** Modifica los archivos de código en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\` sin usar la terminal.
3. **Estabilidad WPF:** No agregues `ClipToBounds="True"` en ninguna etiqueta `<Window>`, y mantén intactos los manejadores de errores globales y el `VisualBrush` de vista previa creados en el Tramo 1.0.

---

## 2. CAMBIOS DE BASE DE DATOS (DIFERENCIAL PARA `sql-2.0.sql` Y CONSOLIDADO EN `schema.sql`)

Las nuevas columnas que se añaden en este Tramo 2.0 son:
- En `screen_config`:
  - `default_stretch_mode TEXT NOT NULL DEFAULT 'Fill'` (ajuste de proporción por defecto en el lienzo 640×480).
  - `auto_copy_media INTEGER NOT NULL DEFAULT 1` (copia automática de seguridad en carpeta local `Media\`).
- En `media_items`:
  - `stretch_mode TEXT NOT NULL DEFAULT 'Fill'` (encuadre individual por archivo: `'Fill'`, `'Uniform'` o `'UniformToFill'`).

*(En `DatabaseService.cs`, ejecuta también estos `ALTER TABLE` dentro de bloques `try/catch` individuales en `InitializeDatabase()` para que la base de datos existente `Ejecutable\udes_pantalla.db` se actualice sola al abrir el `.exe` sin perder los archivos ya cargados).*

---

## 3. ESPECIFICACIONES DETALLADAS A IMPLEMENTAR EN `src/UDES.DisplayControl/`

### 3.1. Evolución de Modelos (`Models/MediaItem.cs` y `Models/ScreenConfig.cs`) y Persistencia (`Services/DatabaseService.cs`)
1. **`MediaItem.cs`:**
   - Propiedad reactiva `StretchMode` (`string`, por defecto `"Fill"`, opciones: `"Fill"` = Rellenar 640×480, `"Uniform"` = Mantener proporción, `"UniformToFill"` = Recorte centrado).
   - Propiedad reactiva `[JsonIgnore] public bool IsCurrentlyPlaying` (indica si este anuncio está saliendo al aire ahora mismo en `DisplayWindow` para resaltarlo en la lista).
   - Propiedad reactiva `[JsonIgnore] public bool FileExistsOnDisk` (evalúa `File.Exists(FilePath)` para alertar visualmente si un archivo fue borrado o movido).
   - Propiedad `[JsonIgnore] public ImageSource? ThumbnailSource` que cargue en memoria (`BitmapImage` con `CacheOption = BitmapCacheOption.OnLoad` y `DecodePixelWidth = 120`) la miniatura real para `.jpg`, `.jpeg` y `.png` sin bloquear el archivo en disco. Para `.mp4` (o si el archivo no existe), devolver `null`.
2. **`ScreenConfig.cs`:**
   - Incluir propiedades `TransitionSpeedMs` (`int`, defecto `800`), `MuteVideos` (`bool`, defecto `true`), `DefaultStretchMode` (`string`, defecto `"Fill"`) y `AutoCopyMedia` (`bool`, defecto `1` / `true`).
3. **`DatabaseService.cs`:**
   - Actualizar `InitializeDatabase()`, `LoadScreenConfig()`, `SaveScreenConfig()`, `LoadPlaylist()` y `SavePlaylist()` para leer y guardar las nuevas columnas tanto en SQLite (`udes_pantalla.db`) como en el espejo `playlist_config.json`.

---

### 3.2. Copia Local Automática en Carpeta `Media\` y Resiliencia 24/7 (`Views/MainWindow.xaml.cs` y `Views/DisplayWindow.xaml.cs`)
1. **Respaldo Local Automático (`Media\`):**
   - Al agregar archivos (por botón o arrastrando desde el Explorador de Windows), si `_screenConfig.AutoCopyMedia` está activo, copiar automáticamente el archivo a `Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Media")` (creando la carpeta si no existe y evitando colisiones de nombre) y usar esa ruta local segura. Así la transmisión nunca fallará aunque borren la imagen original de "Descargas" o retiren una memoria USB.
2. **Tolerancia a Archivos No Encontrados:**
   - En `DisplayWindow`, antes de reproducir cada ítem, verificar `File.Exists(item.FilePath)`. Si no existe, marcar `item.FileExistsOnDisk = false`, actualizar la UI sin mostrar ningún `MessageBox` que bloquee la pantalla gigante, y saltar inmediatamente al siguiente archivo válido.

---

### 3.3. Telemetría en Vivo y Cuenta Regresiva en el Panel Derecho (`Views/MainWindow.xaml` y `Views/MainWindow.xaml.cs`)
Amplía la tarjeta derecha `"📺 Vista Previa en Vivo (640×480)"` (`Width="310"`) debajo del recuadro `LivePreviewRectangle` (`240×180`) para mostrar:
1. **Información de Emisión Actual:**
   - Nombre del archivo en aire (`TxtPreviewFileName`) e indicador de posición (`"Anuncio #1 de N"`).
   - Etiqueta con la transición aplicada en el cambio actual (ej. `"Transición: Aleatoria (Zoom Suave)"`).
2. **Barra de Progreso y Contador Regresivo en Tiempo Real:**
   - `<ProgressBar x:Name="PlaybackProgressBar" Height="8" Minimum="0" Maximum="100" Foreground="#1E3A8A" Background="#E2E8F0"/>`.
   - Etiqueta `TxtCountdownTimer` sincronizada desde `DisplayWindow` cada `250ms`:
     - En **Imágenes**: `"⏱ Restan 185 s de 200 s"`.
     - En **Videos MP4**: `"🎬 Video en curso: 00:14 / 00:45"` (usando `MediaElement.Position` y `NaturalDuration`).
     - En **Modo Pausa**: `"⏸ En Pausa (Proyectando Fondo UDES)"`.
3. **Controles Globales Rápidos:**
   - Botones `"⏮ Anterior"` y `"⏭ Siguiente"` en una misma fila.
   - `ComboBox` de **Velocidad de Transición**: `Rápida (0.4 s)` (`400` ms), `Normal (0.8 s)` (`800` ms), `Suave (1.5 s)` (`1500` ms).
   - `CheckBox` `"🔇 Silenciar audio de videos (.mp4)"` conectado en vivo con `DisplayWindow`.
   - `CheckBox` `"📁 Copiar archivos a carpeta local segura (Media)"` conectado a `_screenConfig.AutoCopyMedia`.
   - Botón `"👁 Ocultar/Mostrar Ventana LED (Esquina 0,0)"`.

---

### 3.4. Miniaturas Reales (`64×48`), Badge `"● EN AIRE"` y Botón `"▶ Proyectar Ahora"` en la Lista (`Views/MainWindow.xaml`)
Actualiza cada tarjeta de la lista de reproducción para mostrar:
1. **Orden y Estado Activo:** Número `#1`, `#2`... más un badge verde `"● EN AIRE"` visible cuando `IsCurrentlyPlaying == true` (resaltando el borde de la fila activa en azul `#1E3A8A` y fondo `#EFF6FF`).
2. **Miniatura Visual (`64×48` px):** Recuadro oscuro (`#0F172A`, `Width="64" Height="48"`, `CornerRadius="6"`) que muestre `<Image Source="{Binding ThumbnailSource}" Stretch="UniformToFill"/>` para imágenes, o un badge `"🎬 MP4"` para videos.
3. **Nombre y Estado del Archivo:** Nombre del archivo, etiqueta `[IMAGEN]` / `[VIDEO MP4]` y alerta en rojo `"⚠ Archivo no encontrado en disco"` si `FileExistsOnDisk == false`.
4. **Espera (seg):** `TextBox` numérico editable (defecto `200`).
5. **Selector de Transición (8 opciones en español):**
   - `Aleatoria`, `Fundido Suave`, `Deslizar Izquierda`, `Deslizar Derecha`, `Deslizar Arriba`, `Deslizar Abajo`, `Zoom Suave`, `Corte Directo`.
6. **Selector de Encuadre (`StretchMode`):**
   - `Rellenar 640x480` (`Fill`), `Proporcional` (`Uniform`), `Recorte Centrado` (`UniformToFill`).
7. **Acciones Rápidas por Fila:**
   - Botón `"▶"` (`ToolTip="Proyectar este anuncio ahora mismo"`) para saltar inmediatamente a ese ítem en `DisplayWindow`.
   - Botones `"▲"`, `"▼"` y `"✕"`, conservando el reordenamiento por **Drag & Drop** con el ratón.

---

### 3.5. Motor Completo de 8 Transiciones en `Views/DisplayWindow.xaml.cs`
- Implementar las animaciones `Fundido Suave`, `Deslizar Izquierda`, `Deslizar Derecha`, `Deslizar Arriba`, `Deslizar Abajo`, `Zoom Suave` y `Corte Directo` usando la duración configurada en `_config.TransitionSpeedMs` (`400`, `800` o `1500` ms).
- Cuando el ítem tenga `"Aleatoria"`, elegir al azar una de las 6 animaciones dinámicas y notificar a `MainWindow` cuál se eligió.
- Aplicar el `Stretch` del ítem (`Fill`, `Uniform`, `UniformToFill`) al control `Image` y al `MediaElement`.
- Exponer `PlaySpecificItem(int index)` y `PlayPrevious()` para los botones de control directo.

---

## 4. ENTREGABLES OBLIGATORIOS
1. Código actualizado en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.
2. Script diferencial en `C:\Dev\UDES Pantalla\Tramos\Tramo-2.0-Transiciones-y-Miniaturas\sql\sql-2.0.sql` (solo los añadidos de este tramo).
3. Esquema maestro consolidado actualizado en `C:\Dev\UDES Pantalla\schema.sql` (integrando los añadidos de `sql-2.0.sql`).
4. Informe detallado en `C:\Dev\UDES Pantalla\Tramos\Tramo-2.0-Transiciones-y-Miniaturas\informes\informe-2.0.md`.