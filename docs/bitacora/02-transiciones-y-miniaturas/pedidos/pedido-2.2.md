# PEDIDO 2.2: Soporte de GIF Animados, Configuración de Encuadre para Fondo de Pausa, Transición Personalizada con Apertura de Escudo y Recorte/Zoom por Ítem

## 1. REGLAS ESTRICTAS DE EJECUCIÓN Y FLUJO SQL
1. **Sincronización coherente entre `sql-2.2.sql` y `schema.sql`:**
   - Lee primero `C:\Dev\UDES Pantalla\schema.sql`.
   - Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-2.0-Transiciones-y-Miniaturas\sql\sql-2.2.sql` con las columnas incrementales de este pedido:
     - En `screen_config`:
       - `pause_stretch_mode TEXT NOT NULL DEFAULT 'Uniform'` (encuadre del fondo de pausa: `'Uniform'`, `'Fill'`, `'UniformToFill'`).
       - `custom_transition_logo_path TEXT DEFAULT ''` (ruta de la imagen/escudo para la transición personalizada).
     - En `media_items`:
       - `crop_zoom REAL NOT NULL DEFAULT 1.0` (nivel de zoom/recorte personalizado de `1.0` a `2.5`).
       - `crop_offset_x REAL NOT NULL DEFAULT 0.0` (desplazamiento horizontal de recorte `-200` a `+200`).
       - `crop_offset_y REAL NOT NULL DEFAULT 0.0` (desplazamiento vertical de recorte `-200` a `+200`).
       - Ampliar compatibilidad de `media_type` para aceptar `'GIF'` además de `'IMAGE'` y `'VIDEO'` (en SQLite y en `DatabaseService.cs`).
   - Actualiza también `C:\Dev\UDES Pantalla\schema.sql` integrando estas columnas para que el esquema maestro quede consolidado.
2. **Ediciones directas:** Modifica los archivos en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\` sin usar la terminal.

---

## 2. ESPECIFICACIONES DETALLADAS A IMPLEMENTAR EN `src/UDES.DisplayControl/`

### 2.1. Corrección de Textos y Modal de Configuración del Fondo de Pausa (`MainWindow.xaml`, `PauseConfigModal.xaml`)
1. **Corrección tipográfica:**
   - En `MainWindow.xaml`, corrige el título `"GestiÓn de Pantalla Gigante"` por **`"Gestión de Pantalla Gigante"`** (con `ó` minúscula correcta).
   - En `ScreenConfigModal.xaml`, reemplaza cualquier carácter corrupto en el título por texto limpio: **`"Configuración de Área de Pantalla (Sending Card)"`**, e incluye dentro de ese modal un `CheckBox` claro: **`"Mostrar Ventana LED automáticamente al abrir el programa (Activar en el PC de la pantalla UDES)"`** vinculado a `!StartDisplayHidden`.
2. **Nueva Ventana Modal `"🖼 Configurar Fondo de Pausa y Escudo"` (`Views/PauseConfigModal.xaml` y `.cs`):**
   - Cuando el usuario haga clic en `"🖼 Configurar Fondo de Pausa"`, abre una ventana modal limpia (`Width="480"`, `SizeToContent="Height"`, `WindowStartupLocation="CenterOwner"`) que permita configurar:
     - **Archivo de Fondo de Pausa:** Botón `"Seleccionar Imagen o GIF (.jpg, .png, .gif)"`, mostrando el nombre del archivo actual, una vista previa en miniatura y un botón `"Restaurar Fondo Azul UDES Predeterminado"`.
     - **Encuadre del Fondo de Pausa (`PauseStretchMode`):** `ComboBox` con las 3 opciones que están en la lista: **`"Proporcional"`** (`Uniform`), **`"Rellenar Pantalla"`** (`Fill`) y **`"Recorte Centrado"`** (`UniformToFill`). Al cambiarlo, si el sistema está en pausa, `DisplayWindow` debe actualizar el encuadre del fondo de pausa en tiempo real.
     - **Imagen / Escudo para Transición Personalizada (`CustomTransitionLogoPath`):** Botón `"Seleccionar Escudo/Logo para Transición Personalizada (.png, .jpg, .gif)"` + botón `"Usar Escudo UDES por Defecto"`.

---

### 2.2. Soporte Completo para Archivos `.GIF` Animados (`MainWindow.xaml.cs`, `DisplayWindow.xaml.cs`, `MediaItem.cs`)
- En todos los `OpenFileDialog` y en el `Drop` de archivos desde el Explorador de Windows, acepta la extensión **`.gif`** (`*.jpg;*.jpeg;*.png;*.gif;*.mp4`). Actualiza el texto guía de la lista a `"Arrastra el ícono ⠿ para reordenar o suelta archivos (.jpg, .png, .gif, .mp4) aquí"`.
- Cuando se agregue un `.gif`:
  - `MediaType` puede guardarse como `"IMAGE"` (para compatibilidad con restricciones `CHECK` previas en bases de datos ya creadas) pero detectando por extensión `.gif` en `MediaItem.TypeBadge` para mostrar el badge **`"[GIF]"`** en color morado/azul y cargar su miniatura del primer fotograma en `ThumbnailSource`.
- **Reproducción animada real de `.GIF` en `DisplayWindow`:**
  - En WPF un control `<Image>` estático no anima los `.gif` por sí solo. Para que los `.gif` se muevan con total fluidez tanto en el carrusel como en el Fondo de Pausa, decodifica el archivo `.gif` con `GifBitmapDecoder` (`System.Windows.Media.Imaging.GifBitmapDecoder`) y anima sus `Frames` mediante un `DispatcherTimer` ligero (cada `70ms` - `90ms` en bucle continuo mientras dure el tiempo de espera `DurationSeconds` del ítem), o reprodúcelo en bucle limpio.

---

### 2.3. Transición "Personalizada (Apertura con Escudo UDES)" y Transiciones Clásicas de Windows (`DisplayWindow.xaml` y `.cs`)
1. Amplía el catálogo de transiciones en todos los selectores (`MainWindow` y `DisplayWindow`) agregando estas 3 nuevas opciones:
   - **`"Personalizada (Apertura Escudo UDES)"`**
   - **`"Cortina Dividida (Clásica Windows)"`**
   - **`"Empuje Lateral (Clásica Windows)"`**
2. **Cómo debe verse `"Personalizada (Apertura Escudo UDES)"` en `DisplayWindow`:**
   - Agrega en `DisplayWindow.xaml` una capa superpuesta de transición (`<Grid x:Name="CustomShieldTransitionOverlay" Visibility="Collapsed" IsHitTestVisible="False">`) sobre el contenedor multimedia.
   - Esta capa tiene dos paneles tipo puertas/cortinas (`LeftDoor` y `RightDoor` con fondo institucional `#0F172A` y borde dorado/azul) y en el centro un círculo/emblema con el **Escudo de la UDES** (o la imagen configurada en `CustomTransitionLogoPath`).
   - Al activarse la transición:
     - **Fase 1 (Primera mitad de la duración):** El escudo central aparece con un zoom elástico mientras las cortinas muestran el emblema institucional, cubriendo el cambio de imagen.
     - **Fase 2 (Segunda mitad de la duración):** El escudo y las puertas se abren hacia los bordes (`TranslateTransform` hacia izquierda y derecha + `ScaleTransform` expandiéndose con `QuarticEase`), revelando de forma espectacular la nueva imagen o video detrás.
3. **Cómo deben verse las transiciones clásicas de Windows:**
   - **`"Cortina Dividida (Clásica Windows)"`:** Apertura limpia desde el centro horizontal (`ScaleX` de `0.0` a `1.0` con `SineEase` sin inclinación ni blur).
   - **`"Empuje Lateral (Clásica Windows)"`:** Deslizamiento horizontal puro de `-Width` a `0` a velocidad uniforme/suave (`CubicEase`).
4. Incluye también estas nuevas transiciones dentro del sorteo de `"Aleatoria"`.

---

### 2.4. Herramienta de Recorte / Encuadre Fino por Archivo (`CropModal.xaml` o Popover de Recorte)
- En cada fila de la lista de reproducción (al lado del selector de `Encuadre`), agrega un botón compacto **`"✂"`** (`ToolTip="Recortar o ajustar zoom y posición de este archivo"`).
- Al hacer clic en **`"✂"`**, abre una pequeña ventana modal **`Views/CropAdjustModal.xaml`** (`"✂ Ajustar Recorte y Zoom del Anuncio"`) que muestre:
  - Una vista previa en proporción 4:3 (`320×240` px con recorte activo `ClipToBounds="True"` en el contenedor interno `Border`/`Grid`, NUNCA en `<Window>`) donde se vea cómo queda la imagen.
  - Control deslizable (`Slider`) de **Zoom / Recorte (`1.0x` a `2.5x`)** vinculado a `item.CropZoom`.
  - Controles deslizables (`Slider`) de **Posición Horizontal X (`-200` a `+200`)** y **Posición Vertical Y (`-200` a `+200`)** vinculados a `item.CropOffsetX` e `item.CropOffsetY`.
  - Botón `"Restablecer (1.0x)"` y botón `"Guardar Recorte"`.
- En `DisplayWindow.xaml.cs`, aplica `item.CropZoom`, `item.CropOffsetX` e `item.CropOffsetY` sobre el contenido multimedia para que en la pantalla LED se vea exactamente el recorte configurado sin bordes sobrantes.

---

### 2.5. Garantía de Audio en Videos `.MP4`
- Mantén el `CheckBox` `"🔇 Silenciar audio de videos (.mp4)"` en el panel derecho.
- Verifica en `DisplayWindow.xaml.cs` que cuando `_config.MuteVideos == false`, `DisplayVideo.IsMuted = false;` y `DisplayVideo.Volume = 1.0;` se apliquen en tiempo real incluso si el video ya se está reproduciendo.

---

## 3. ENTREGABLES OBLIGATORIOS
1. Código fuente actualizado y compilable sin errores en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.
2. Migración diferencial en `C:\Dev\UDES Pantalla\Tramos\Tramo-2.0-Transiciones-y-Miniaturas\sql\sql-2.2.sql`.
3. Esquema maestro consolidado actualizado en `C:\Dev\UDES Pantalla\schema.sql`.
4. Informe detallado en `C:\Dev\UDES Pantalla\Tramos\Tramo-2.0-Transiciones-y-Miniaturas\informes\informe-2.2.md`.