# INFORME DE EJECUCIÓN — PEDIDO 2.2
**Proyecto:** UDES Display Control (Reemplazo de LEDStudio V12.60)  
**Tramo:** 2.0 — Transiciones y Miniaturas (Pedido 2.2)  
**Fecha:** 09 de noviembre de 2026  

---

## 1. Sincronización de Esquema SQL (`sql-2.2.sql` y `schema.sql`)
1. **Migración Incremental (`Tramos/Tramo-2.0-Transiciones-y-Miniaturas/sql/sql-2.2.sql`):**
   - `ALTER TABLE screen_config ADD COLUMN pause_stretch_mode TEXT NOT NULL DEFAULT 'Uniform';`
   - `ALTER TABLE screen_config ADD COLUMN custom_transition_logo_path TEXT DEFAULT '';`
   - `ALTER TABLE media_items ADD COLUMN crop_zoom REAL NOT NULL DEFAULT 1.0;`
   - `ALTER TABLE media_items ADD COLUMN crop_offset_x REAL NOT NULL DEFAULT 0.0;`
   - `ALTER TABLE media_items ADD COLUMN crop_offset_y REAL NOT NULL DEFAULT 0.0;`
2. **Esquema Maestro Consolidado (`schema.sql`):**
   - Se actualizaron las definiciones de `screen_config` y `media_items` integrando las nuevas columnas y ampliando la restricción `CHECK (media_type IN ('IMAGE', 'VIDEO', 'GIF'))`.
   - En `Services/DatabaseService.cs`, `InitializeDatabase()` ejecuta `ExecuteSafeAlter` para todas las columnas nuevas garantizando compatibilidad con bases de datos existentes sin pérdida de datos, y sincroniza el espejo JSON (`playlist_config.json`).

---

## 2. Corrección de Textos y Modal de Configuración del Fondo de Pausa y Escudo
1. **Textos limpios y opción de auto-mostrar ventana LED (`Views/MainWindow.xaml`, `Views/ScreenConfigModal.xaml`):**
   - Verificado el título `"UDES Display Control — Gestión de Pantalla Gigante"` con ortografía limpia en `MainWindow.xaml`.
   - En `ScreenConfigModal.xaml`, se actualizó el encabezado y título a `"Configuración de Área de Pantalla (Sending Card)"` y se incorporó el `CheckBox` `"Mostrar Ventana LED automáticamente al abrir el programa (Activar en el PC de la pantalla UDES)"` vinculado a `!StartDisplayHidden`.
2. **Nueva Ventana Modal `Views/PauseConfigModal.xaml` y `.cs` (`"🖼 Configurar Fondo de Pausa y Escudo"`):**
   - **Archivo de Fondo de Pausa:** Permite seleccionar imágenes o GIFs (`.jpg, .jpeg, .png, .gif`), muestra vista previa en miniatura, nombre del archivo actual y botón `"Restaurar Fondo Azul UDES Predeterminado"`.
   - **Encuadre del Fondo de Pausa (`PauseStretchMode`):** Selector con `"Proporcional"` (`Uniform`), `"Rellenar Pantalla"` (`Fill`) y `"Recorte Centrado"` (`UniformToFill`), actualizando `DisplayWindow` en tiempo real cuando está en modo pausa.
   - **Imagen / Escudo para Transición Personalizada (`CustomTransitionLogoPath`):** Permite elegir un escudo/logo personalizado (`.png, .jpg, .gif`) o restaurar el `"Escudo UDES por Defecto"`.

---

## 3. Soporte Completo para Archivos `.GIF` Animados
- **Ingesta y Miniaturas (`Views/MainWindow.xaml.cs`, `Models/MediaItem.cs`):**
  - Se añadió `.gif` a `SupportedExtensions`, a los filtros de `OpenFileDialog` y al texto guía de Drag & Drop (`"Arrastra el ícono ⠿ para reordenar o suelta archivos (.jpg, .png, .gif, .mp4) aquí"`).
  - `MediaItem.IsGif` detecta archivos `.gif`, muestra la etiqueta `[GIF]` con estilo distintivo morado (`#F3E8FF` / `#7E22CE`) en la lista y extrae el primer fotograma mediante `GifBitmapDecoder` para `ThumbnailSource`.
- **Reproducción Animada Fluida en `Views/DisplayWindow.xaml.cs`:**
  - Se implementó `StartImageOrGifOnControl` con `GifBitmapDecoder` y un `DispatcherTimer` (`_gifTimer` a `80ms`) que recorre en bucle continuo todos los `Frames` congelados (`Freeze()`) del archivo `.gif` tanto en el carrusel activo (`DisplayImage`) como en el fondo de pausa personalizado (`CustomPauseImage`).

---

## 4. Transición `"Personalizada (Apertura Escudo UDES)"` y Transiciones Clásicas de Windows
- Se ampliaron los selectores de transición y el sorteo de `"Aleatoria"` con 3 nuevas opciones:
  1. **`"Personalizada (Apertura Escudo UDES)"`:** Capa superpuesta `CustomShieldTransitionOverlay` en `DisplayWindow.xaml` con dos puertas institucionales (`LeftDoor` y `RightDoor` en `#0F172A` con bordes dorados `#F59E0B` y azules `#1E3A8A`) y emblema central UDES (o el logo configurado en `CustomTransitionLogoPath`). En la primera mitad el escudo emerge con zoom elástico (`BackEase`) y en la segunda mitad las puertas se abren hacia los bordes mientras el escudo se expande (`QuarticEase`) revelando el nuevo anuncio.
  2. **`"Cortina Dividida (Clásica Windows)"`:** Apertura horizontal limpia desde el centro (`ScaleX` de `0.0` a `1.0` con `SineEase`).
  3. **`"Empuje Lateral (Clásica Windows)"`:** Deslizamiento horizontal puro de `-Width` a `0` con `CubicEase`.

---

## 5. Herramienta de Recorte y Zoom por Archivo (`Views/CropAdjustModal.xaml` y `.cs`)
- Se añadió el botón compacto **`"✂"`** al lado del selector de encuadre en cada fila de la lista de reproducción (con resaltado azul automático cuando `HasCustomCrop` es verdadero).
- Al hacer clic en `"✂"`, se abre `CropAdjustModal` con:
  - Vista previa en proporción 4:3 (`320×240` px) con `ClipToBounds="True"` en el contenedor interno `Border`/`Grid`.
  - Controles deslizables (`Slider`) para **Zoom / Recorte (`1.0x` a `2.5x`)**, **Posición Horizontal X (`-200` a `+200`)** y **Posición Vertical Y (`-200` a `+200`)**, con vista previa en vivo en la pantalla LED, botón `"Restablecer (1.0x)"` y `"Guardar Recorte"`.
- En `DisplayWindow.xaml`, el contenedor interno `CropContainer` aplica `CropScale` y `CropTranslate` de forma independiente a las animaciones de transición.

---

## 6. Garantía de Audio en Videos `.MP4`
- En `DisplayWindow.xaml.cs` (`ApplyScreenConfig`, `SetMuteVideos` y `PlayCurrentItem`), se garantiza la asignación simultánea en tiempo real de `DisplayVideo.IsMuted = _config.MuteVideos` y `DisplayVideo.Volume = _config.MuteVideos ? 0.0 : 1.0`.
