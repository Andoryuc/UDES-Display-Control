# PEDIDO 3.7: Lienzo LED 100 % Negro Puro Sin Logos en Todos los Modos, Almacenamiento Permanente (Corrección Temp .NET), Modal de Configuración con Retención de Archivos, Selección Múltiple de Zonas/Eliminación y Cambio Rápido de Zona en Vista Previa

## 1. REGLAS ESTRICTAS DE EJECUCIÓN, ESTÁNDAR FORMAL Y FLUJO SQL
1. **Estándar Institucional en el Panel vs. Pantalla LED 100 % Limpia:**
   - Cero emojis en toda la aplicación.
   - Conserva la paleta institucional únicamente en el panel administrativo (`MainWindow` y modales: `#014C97`, `#0B2545`, `#CEA284`, `#F8FAFC`, `#FFFFFF`, `#1E293B`, `#991B1B`).
   - En la ventana de proyección física (`DisplayWindow`), el fondo y cualquier espacio libre en todos los modos debe ser estrictamente **Negro Puro (`#000000`)**, sin logotipos, escudos, marcas de agua, textos ni marcos.
2. **Sincronización SQL (`sql-3.7.sql` y `schema.sql`):**
   - Lee primero `C:\Dev\UDES Pantalla\schema.sql`.
   - Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.7.sql` con las migraciones incrementales:
     ```sql
     ALTER TABLE screen_config ADD COLUMN media_retention_days INTEGER NOT NULL DEFAULT 0;
     ALTER TABLE screen_config ADD COLUMN auto_compact_on_play INTEGER NOT NULL DEFAULT 0;
     ```
     *(Donde `media_retention_days`: `0` = Permanente, `30` = Cada 30 días, `15` = Cada 15 días, `7` = Cada 7 días).*
   - Actualiza `C:\Dev\UDES Pantalla\schema.sql` integrando esas dos columnas en `CREATE TABLE screen_config` y en el `INSERT OR IGNORE` inicial.
   - En `DatabaseService.cs`, ejecuta ambos `ALTER TABLE` en bloques `try/catch` individuales durante `InitializeDatabase()`.

---

## 2. LIENZO DE TRANSMISIÓN 100 % NEGRO PURO (`#000000`) — CERO LOGOS, MARCOS NI RELLENOS EN LATERALES, PARTE SUPERIOR E INFERIOR (`Views/DisplayWindow.xaml`, `DisplayWindow.xaml.cs`, `MainWindow.xaml.cs`)
- **Requisito estricto en `DisplayWindow` (proyección física en pantalla LED):**
  1. **Cero logos, escudos, textos, degradados o bordes en la pantalla proyectada:** Elimina completamente `ProportionalBrandBackdrop`, cualquier fondo degradado (`#014C97` / `#0B2545`), marcas de agua, escudos, leyendas institucionales y bordes o líneas divisorias doradas (`#CEA284`) dentro de `DisplayWindow.xaml`.
  2. **Laterales, parte superior e inferior en Negro Puro (`#000000`):** Garantiza `Background="#000000"` en la ventana raíz y en todos los contenedores internos para que cualquier franja libre (izquierda, derecha, arriba o abajo) quede 100 % en negro puro (`RGB 0, 0, 0` = LEDs físicos apagados) en todos los casos:
     - **Fotos e imágenes (`.jpg`, `.jpeg`, `.png`) y `.gif` animados** en modo Proporcional (`Uniform`) o con recorte/zoom (`CropAdjust`).
     - **Videos (`.mp4`)** tanto en Pantalla Completa como en Pantalla Dividida.
     - **Transmisiones en vivo de programas abiertos / navegadores (`LiveCaptureOverlay` / `LiveWindowCaptureImage`)**, tanto en Pantalla Completa (100 %) como en Pantalla Dividida (50 %).
     - **Pantalla Dividida (`SplitLayoutGrid`, `Zone1Host`, `Zone2Host`):** Ambas zonas con fondo `#000000` puro y divisor completamente en `#000000` (sin línea dorada ni adornos).
     - **Modo Pausa (`PauseOverlay`):** Sin imagen personalizada debe proyectar únicamente pantalla negra pura `#000000` (sin escudo ni texto). Si el usuario selecciona manualmente una imagen personalizada de pausa en modo Proporcional, sus laterales y bordes superior/inferior también deben ser `#000000` puro.
  3. **Transiciones sin escudos ni logos:** Retira `"Apertura Institucional UDES"` / `"Personalizada (Apertura Escudo UDES)"` tanto del catálogo de transiciones visibles como del sorteo de `"Aleatoria"`, y asegúrate de que si algún ítem guardado tenía esa transición, ejecute `"Fundido Suave"` sobre fondo `#000000` puro.

---

## 3. CORRECCIÓN CRÍTICA DE ALMACENAMIENTO PERMANENTE (`Services/AppPaths.cs`, `DatabaseService.cs`, `MainWindow.xaml.cs`)
- **Causa raíz a corregir:** En aplicaciones `.NET 8` con `PublishSingleFile=true` e `IncludeNativeLibrariesForSelfExtract=true`, `AppDomain.CurrentDomain.BaseDirectory` apunta a una carpeta temporal (`%LocalAppData%\Temp\.net\...`), causando que los archivos copiados a `Media\` desaparezcan al reiniciar o actualizar el `.exe`.
- **Solución obligatoria:**
  1. Crea una clase estática centralizada `Services/AppPaths.cs`:
     - `DataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UDES Display Control");`
     - `MediaDirectory = Path.Combine(DataDirectory, "Media");`
     - `DatabasePath = Path.Combine(DataDirectory, "udes_pantalla.db");`
     - `JsonMirrorPath = Path.Combine(DataDirectory, "playlist_config.json");`
     - Garantiza `Directory.CreateDirectory(DataDirectory)` y `Directory.CreateDirectory(MediaDirectory)` al iniciar.
  2. Reemplaza absolutamente todos los usos de `AppDomain.CurrentDomain.BaseDirectory` para guardar/leer `Media\`, `udes_pantalla.db`, `playlist_config.json` y archivos de pausa por `AppPaths.MediaDirectory`, `AppPaths.DatabasePath` y `AppPaths.JsonMirrorPath`.
  3. **Política de Limpieza / Retención (`Services/MediaRetentionService.cs`):**
     - Implementa `ApplyRetentionPolicy(int retentionDays, ObservableCollection<MediaItem> playlist, DatabaseService db)`:
       - Si `retentionDays <= 0` (**Permanente**), no elimina ningún archivo automáticamente.
       - Si `retentionDays` es `7`, `15` o `30`, revisa los ítems cuya fecha de creación/archivo en `AppPaths.MediaDirectory` supere los `retentionDays` días de antigüedad, elimina sus archivos locales de `Media\` (respetando la imagen de fondo de pausa si está configurada) y depura las entradas vencidas de la lista y la base de datos.
       - Ejecuta esta verificación una vez al arrancar la aplicación (y cuando el usuario pulse `"Limpiar archivos vencidos ahora"` en Configuración).

---

## 4. NUEVO BOTÓN Y MODAL `Configuración` (`Views/SettingsModal.xaml` y `MainWindow.xaml`)
1. **Barra Superior Limpia (`MainWindow.xaml`):**
   - Agrega el botón **`Configuración`** en la barra superior (junto a `Área de Pantalla`, `Fondo de Pausa`, `Manual de Uso`, `Salir del Sistema`).
   - Retira el `CheckBox` suelto `"Contraer al transmitir"` de encima de `Vista Previa en Vivo` para integrarlo dentro del modal `Configuración` (manteniendo visibles y rápidos a la mano los `Ajustes Globales` de tiempo y encuadre encima de la lista).
2. **Contenido de `Views/SettingsModal.xaml` (`Width="520"`, `SizeToContent="Height"`, estética formal UDES):**
   - **Sección 1 — Almacenamiento y Limpieza de Archivos:**
     - `ComboBox` **"Retención de archivos copiados (Media)"** con las 4 opciones exactas:
       - `"Permanente (No eliminar automáticamente)"` (`0`, predeterminado)
       - `"Cada 30 días"` (`30`)
       - `"Cada 15 días"` (`15`)
       - `"Cada 7 días (1 semana)"` (`7`)
     - Muestra la ruta permanente actual (`%LocalAppData%\UDES Display Control\Media`), cantidad de archivos y tamaño total ocupado en MB, más botón `"Abrir carpeta Media"` y botón `"Limpiar archivos vencidos ahora"`.
   - **Sección 2 — Comportamiento del Panel:**
     - `CheckBox` **"Contraer panel automáticamente al iniciar transmisión"** (vinculado a `_screenConfig.AutoCompactOnPlay`).
   - **Sección 3 — Rendimiento y Arranque:**
     - `ComboBox` **"Fluidez de captura de programas en vivo (FPS)"** (`60 FPS`, `30 FPS`, `25 FPS`, sincronizado con `DisplayWindow.SetCaptureFps`).
     - `CheckBox` **"Iniciar automáticamente al encender Windows"** (sincronizado con el registro `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`).
   - Botones inferiores `"Cancelar"` y `"Guardar Configuración"`.

---

## 5. SELECCIÓN MÚLTIPLE CON CASILLAS PARA ZONAS Y ELIMINACIÓN (`MainWindow.xaml`, `MainWindow.xaml.cs`, `MediaItem.cs`)
1. **Limpieza de Tarjetas en `PlaylistListBox`:**
   - Elimina el `ComboBox` individual `Zona 1 / Zona 2` dentro de cada tarjeta de la lista.
   - En su lugar, cuando `LayoutMode != "Full"`, muestra únicamente una etiqueta/píldora compacta de solo lectura (`Zona 1` en azul `#014C97` o `Zona 2` en dorado oscuro `#8B5E3C`) en la tarjeta.
   - Agrega en `MediaItem.cs` la propiedad reactiva `[JsonIgnore] public bool IsSelectedForBulkAction`.
2. **Barra de Acciones Masivas sobre la Lista (`MainWindow.xaml`):**
   - Debajo de `Ajustes Globales` (o integrada en una fila limpia), incluye:
     - Botones **`Asignar Zona 1`** y **`Asignar Zona 2`** (visibles únicamente cuando `LayoutMode != "Full"`).
     - Botón **`Eliminar Varios`** (siempre visible, en tono rojo sobrio `#991B1B`).
   - **Funcionamiento del Modo Selección (`BulkSelectionMode`):**
     - Al pulsar **`Asignar Zona 1`** o **`Asignar Zona 2`**:
       - Aparece una casilla de verificación (`CheckBox`) a la izquierda de cada tarjeta y un panel contextual claro: `"Selecciona los archivos para Zona 1 (o Zona 2)"` + botones **`Confirmar`** y **`Cancelar`**.
       - Pre-marca las tarjetas que ya pertenecen a esa zona; el usuario puede hacer clic directamente sobre la casilla o tarjeta para marcar/desmarcar múltiples archivos rápidamente y pulsar **`Confirmar`** para actualizar todos de una vez, guardar en SQLite/JSON y refrescar `DisplayWindow` en vivo.
     - Al pulsar **`Eliminar Varios`**:
       - Activa las casillas en todas las tarjetas **marcándolas todas automáticamente por defecto** (`IsSelectedForBulkAction = true`).
       - Muestra el panel contextual con un botón **`Marcar / Desmarcar Todos`** (que al hacer clic o doble clic alterna entre todos seleccionados y ninguno seleccionado), el botón **`Confirmar Eliminación (N)`** y **`Cancelar`**.
       - Al confirmar, elimina todos los elementos seleccionados de la lista, reordena índices, guarda en SQLite/JSON y actualiza `DisplayWindow`.

---

## 6. CAMBIO RÁPIDO DE ZONA DE CAPTURA DESDE LA BARRA DE VISTA PREVIA (`MainWindow.xaml`, `MainWindow.xaml.cs`, `DisplayWindow.xaml.cs`)
1. **Reutilización Inteligente de la Barra Azul de Zonas (Sin Ocupar Espacio Extra):**
   - Reemplaza el texto estático de la barra oscura debajo de `LivePreviewRectangle` (`Zona 1 Izquierda | Zona 2 Derecha` o `Zona 1 Superior | Zona 2 Inferior`) por una rejilla de **2 botones integrados** (`BtnPreviewZone1` y `BtnPreviewZone2`) que ocupan exactamente el mismo espacio:
     - En `SplitVertical`: `"Zona 1: Izquierda"` | `"Zona 2: Derecha"`.
     - En `SplitHorizontal`: `"Zona 1: Superior"` | `"Zona 2: Inferior"`.
   - **Comportamiento al transmitir un programa abierto en pantalla dividida:**
     - Cuando haya captura externa activa y la disposición sea dividida (`SplitVertical` o `SplitHorizontal`), ambos botones se habilitan (`Cursor="Hand"`), resaltando con borde dorado `#CEA284` y texto claro cuál mitad tiene actualmente la transmisión externa (ej. `"Zona 1: Izquierda (En Vivo)"`).
     - Al hacer clic en la otra mitad (`BtnPreviewZone1` o `BtnPreviewZone2`), llama inmediatamente a `_displayWindow.MoveExternalCaptureToZone(targetZone)` para mover en vivo la ventana capturada a esa zona (Izquierda/Derecha o Superior/Inferior) y trasladar automáticamente la publicidad a la zona opuesta.
     - Cuando NO haya transmisión externa activa, los dos botones actúan simplemente como etiquetas informativas de las zonas.

---

## 7. EMPAQUETADO FINAL Y ACTUALIZACIÓN DEL INSTALADOR
1. Asegúrate de mantener en `UDES.DisplayControl.csproj` y `UDES.DisplayControl.Installer.csproj`:
   - `<PublishSingleFile>true</PublishSingleFile>`
   - `<IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>`
   - `<DebugType>none</DebugType>` y `<DebugSymbols>false</DebugSymbols>`
2. Publica primero `UDES.DisplayControl` hacia `C:\Dev\UDES Pantalla\Ejecutable` y **después** publica `UDES.DisplayControl.Installer` hacia `C:\Dev\UDES Pantalla\Instalador` para que el instalador único incruste esta versión 3.7 actualizada.
3. Actualiza el contenido de `UserManualModal.xaml` agregando una mención breve y sencilla al nuevo botón **Configuración** y a la selección rápida de zonas.
4. Genera el informe final en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\informes\informe-3.7.md`.