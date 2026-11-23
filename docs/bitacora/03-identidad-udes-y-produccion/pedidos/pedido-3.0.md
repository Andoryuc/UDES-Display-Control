# PEDIDO 3.0: Identidad Visual Institucional UDES, Captura de Programas Abiertos, Pantalla Dividida, Segundo Plano sin Bloqueo, Manual de Uso y Autoinicio

## 1. REGLAS ESTRICTAS DE EJECUCIÓN, DISEÑO FORMAL Y FLUJO SQL
1. **Estándar Institucional Formal (Cero Emojis y Cero Paleta Multicolor):**
   - Está estrictamente prohibido el uso de emojis o caracteres pictográficos informales en cualquier archivo `.xaml` o `.cs` (botones, títulos, etiquetas, tooltips, mensajes de diálogo, bandeja del sistema o manual).
   - Revisa y limpia todos los archivos existentes (`MainWindow.xaml`, `MainWindow.xaml.cs`, `DisplayWindow.xaml`, `DisplayWindow.xaml.cs`, modales y `App.xaml`) para eliminar cualquier emoji agregado en tramos anteriores, dejando únicamente texto formal en español y, donde sea necesario, íconos vectoriales geométricos monocromáticos (`<Path>` de 12x12 px en blanco `#FFFFFF` o azul `#014C97`).
   - Elimina botones o insignias de colores múltiples. Toda la interfaz debe regirse exclusivamente por la paleta institucional de la Universidad de Santander (UDES).
2. **Sincronización Coherente entre `sql-3.0.sql` y `schema.sql`:**
   - Lee primero `C:\Dev\UDES Pantalla\schema.sql`.
   - Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.0.sql` únicamente con las migraciones incrementales de este tramo:
     - En `screen_config`:
       - `last_played_index INTEGER NOT NULL DEFAULT 0` (índice del último elemento proyectado en el carrusel).
       - `layout_mode TEXT NOT NULL DEFAULT 'Full'` (`'Full'`, `'SplitVertical'`, `'SplitHorizontal'`).
       - `last_captured_process TEXT DEFAULT ''` (nombre del último proceso capturado, p. ej., `chrome`, `brave`, `msedge`).
       - `last_captured_title TEXT DEFAULT ''` (título de referencia de la última ventana capturada).
     - En `media_items`:
       - `screen_zone INTEGER NOT NULL DEFAULT 1` (`1` = Zona Principal / Izquierda / Superior, `2` = Zona Secundaria / Derecha / Inferior).
   - Actualiza también `C:\Dev\UDES Pantalla\schema.sql` incorporando estas columnas para mantener el esquema maestro sincronizado.
   - En `DatabaseService.cs`, ejecuta estos `ALTER TABLE` dentro de bloques `try/catch` individuales al iniciar para actualizar bases de datos existentes sin pérdida de información.
3. **Ediciones Directas y Limpias:** Realiza las modificaciones directamente sobre `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\` sin sobre-analizar.

---

## 2. IDENTIDAD VISUAL OFICIAL UDES (MANUAL DE APLICACIÓN DE MARCA)
Aplica la identidad gráfica institucional de la Universidad de Santander (UDES) en toda la aplicación (`App.xaml`, `MainWindow.xaml`, `DisplayWindow.xaml` y ventanas modales):
1. **Paleta Cromática Institucional:**
   - **Azul Institucional Principal UDES:** `#014C97` (encabezado institucional, botones primarios, bordes activos, barra de progreso y selección).
   - **Azul Marino Profundo:** `#0B2545` (superficie de contraste del lienzo LED y paneles oscuros).
   - **Dorado Institucional UDES:** `#CEA284` (acento fino en filetes divisores, bordes del escudo y resaltados secundarios).
   - **Superficies Neutras Corporativas:** Fondo general `#F8FAFC`, tarjetas blancas `#FFFFFF` con borde `#CBD5E1`, tipografía principal `#0F172A` y secundaria `#475569`.
   - **Color de Detención / Eliminación:** Rojo sobrio `#991B1B` únicamente para `Detener Captura`, `Eliminar` y `Salir del Sistema`.
2. **Tipografía Oficial:**
   - Configura `FontFamily="Open Sans, Segoe UI"` como fuente global en `App.xaml`.
3. **Elementos Institucionales en la Interfaz:**
   - Encabezado superior institucional en `#014C97` con línea inferior fina en `#CEA284` y título formal: `"UDES DISPLAY CONTROL | Sistema de Gestión de Pantalla Institucional"`.
   - Pie de página sobrio en `MainWindow` con la inscripción legal oficial: `"Universidad de Santander — UDES | VIGILADA MINEDUCACIÓN | SNIES 2832"`.
   - En `DisplayWindow`, cuando se active el **Fondo de Pausa Institucional UDES** o la transición **"Apertura Institucional UDES"**, proyectar fondo `#014C97` con marco doble fino en `#CEA284`, el escudo/emblema de la UDES (cargando `logo_udes.png` si existe en la carpeta del ejecutable o dibujando el emblema vectorizado sobrio), el lema *"Magna Educatio ad Melior"* y la leyenda *"Universidad de Santander — UDES"*.
   - En el catálogo de transiciones, mantén únicamente transiciones corporativas limpias (`Aleatoria`, `Fundido Suave`, `Deslizar Izquierda`, `Deslizar Derecha`, `Deslizar Arriba`, `Deslizar Abajo`, `Zoom Sutil`, `Corte Directo`, `Apertura Institucional UDES`), eliminando efectos informales como rebotes elásticos.

4. **Extracción e Incrustación Oficial del Logotipo desde `Manual de Marca UDES.pdf`:**
   - Prohibido recrear tipográficamente el logotipo de la UDES.
   - Localiza el archivo `C:\Dev\UDES Pantalla\Manual de Marca UDES.pdf` y extrae en alta resolución (mediante una rutina temporal en C# usando `Windows.Data.Pdf.PdfDocument` y `System.Drawing` o script local) los recursos gráficos oficiales de las páginas de identidad visual y versiones cromáticas:
     - `Assets/logo_udes_color.png` (versión horizontal principal a color con fondo transparente, incluyendo la leyenda `VIGILADA MINEDUCACIÓN | SNIES 2832`).
     - `Assets/logo_udes_blanco.png` (versión horizontal principal en blanco con fondo transparente para superficies `#014C97` y `#0B2545`).
     - `Assets/escudo_udes.png` (escudo institucional oficial con el Cóndor de los Andes y el lema `MAGNA EDUCATIO AD MELIOR` con fondo transparente).
   - Registra `<Resource Include="Assets\*.png" />` en `UDES.DisplayControl.csproj` para que los logotipos queden embebidos dentro del binario `UDES.DisplayControl.exe` y se muestren en el encabezado de `MainWindow`, el Fondo de Pausa Institucional, el relleno del modo Proporcional y la transición `Apertura Institucional UDES`.
   
---

## 3. CORRECCIONES DE VENTANAS Y ARRASTRE (`MainWindow` y `DisplayWindow`)
1. **Dimensiones Iniciales y Diseño Responsivo (`MainWindow.xaml`):**
   - Configura `Width="1260"`, `Height="750"`, `MinWidth="1040"`, `MinHeight="620"` y `WindowStartupLocation="CenterScreen"` para que la interfaz nunca aparezca recortada ni oculte la Vista Previa ni los controles de acción de cada fila (`Proyectar`, `Recortar`, `Subir`, `Bajar`, `Eliminar`) al redimensionar.
   - Utiliza etiquetas formales y limpias sin emojis en todos los botones (`Agregar Archivos`, `Pausar Transmisión`, `Reanudar Transmisión`, `Área de Pantalla`, `Fondo de Pausa`, `Manual de Uso`, `Salir del Sistema`).
2. **Ventana LED (`DisplayWindow`) Arrastrable con el Ratón:**
   - Permite que, cuando `DisplayWindow` esté visible, el operador pueda hacer clic sostenido sobre cualquier punto de ella y arrastrarla libremente en el monitor (`this.DragMove()` en `MouseLeftButtonDown`).
   - Al soltarla (`LocationChanged`), actualiza automáticamente `StartX` e `StartY` en `_screenConfig` y persístelo en SQLite y JSON.
   - En el panel derecho de vista previa, incluye el botón `"Mostrar Ventana LED"` / `"Ocultar Ventana LED"` junto con el botón `"Centrar en (0,0)"` para restituirla de inmediato a las coordenadas de captura de la tarjeta enviadora.
3. **Corrección del Reordenamiento por Arrastre (`Drag & Drop` en `MainWindow.xaml.cs`):**
   - En `PreviewMouseLeftButtonDown` de la lista de reproducción, ignora el inicio de arrastre si `e.OriginalSource` proviene de un `TextBox`, `ComboBox`, `Button` o `Slider`.
   - Obtén el elemento arrastrado directamente desde el `DataContext` de la tarjeta (`Border` o `Grid` contenedor de fila) que recibió el clic, garantizando que siempre se desplace la fila exacta seleccionada y nunca el primer ítem de la lista por error.

---

## 4. TRANSMISIÓN EN VIVO DE PROGRAMAS ABIERTOS (NAVEGADORES Y REPRODUCTORES)
Implementa `Services/WindowCaptureService.cs` mediante P/Invoke Win32 (`user32.dll` y `gdi32.dll`):
1. **Controles Formales en la Barra Superior de `MainWindow`:**
   - `"Transmitir Programa Abierto"` (estilo primario institucional `#014C97`).
   - `"Último Programa Guardado"` (estilo secundario institucional con borde `#014C97` y acento `#CEA284`).
   - `"Detener Transmisión Externa"` (estilo `#991B1B`, visible únicamente mientras se proyecta una ventana externa).
2. **Selector Modal de Ventanas Activas (`Views/WindowPickerModal.xaml`):**
   - Enumera mediante `EnumWindows` todas las ventanas visibles con título no vacío y dimensiones válidas (excluyendo la propia aplicación), presentándolas en una tabla sobria con las columnas: **Aplicación / Proceso** (`chrome`, `brave`, `msedge`, `vlc`, etc.) y **Título de Ventana**.
   - Incluye los botones `"Actualizar Lista"`, `"Cancelar"` y `"Proyectar en Pantalla LED"`.
3. **Captura en Tiempo Real dentro del Lienzo `640x480` (`DisplayWindow`):**
   - Al seleccionar una ventana (`IntPtr hwnd`), `DisplayWindow` activa el modo de captura en vivo mediante un `DispatcherTimer` cada `40 ms` (~25 FPS) usando `PrintWindow(hwnd, hdc, 2)` (`PW_RENDERFULLCONTENT`, compatible con navegadores acelerados por hardware como Chrome, Brave y Edge) con respaldo `BitBlt`, renderizando la imagen en un control `<Image x:Name="LiveWindowCaptureImage"/>` ajustado al área `640x480`.
   - Guarda `LastCapturedProcess` y `LastCapturedTitle` en SQLite y JSON.
   - Al presionar `"Último Programa Guardado"`, el sistema busca si existe una ventana abierta de ese proceso; si está cerrada, inicia el ejecutable correspondiente mediante `Process.Start` y comienza su proyección automáticamente.

---

## 5. PANTALLA DIVIDIDA (50/50) Y FONDO INSTITUCIONAL EN MODO PROPORCIONAL
1. **División de Pantalla en Dos Zonas (`LayoutMode`):**
   - En el panel derecho de `MainWindow` (*Vista Previa en Vivo*), agrega el selector **Disposición de Pantalla**:
     - `"Pantalla Completa (Zona Única)"` (`Full`)
     - `"División Vertical (Izquierda / Derecha)"` (`SplitVertical`)
     - `"División Horizontal (Superior / Inferior)"` (`SplitHorizontal`)
   - En cada fila de la lista de reproducción, habilita el selector `"Zona 1"` / `"Zona 2"` (visible cuando se elija una disposición dividida) para que cada mitad del lienzo `640x480` reproduzca de forma independiente y simultánea su propia secuencia de contenidos.
2. **Relleno Institucional UDES en Modo Proporcional:**
   - En `DisplayWindow.xaml`, detrás del contenido multimedia configurado en modo `"Proporcional"` (`Uniform`), incorpora un fondo institucional fijo en degradado sobrio `#014C97` a `#0B2545` con filete fino en `#CEA284` y marca institucional `"UNIVERSIDAD DE SANTANDER — UDES"`, sustituyendo por completo las franjas negras vacías.

---

## 6. EJECUCIÓN EN SEGUNDO PLANO, INSTANCIA ÚNICA Y MEMORIA DE POSICIÓN
1. **Bandeja del Sistema sin Bloqueo (`App.xaml.cs` y `MainWindow.xaml.cs`):**
   - Habilita `<UseWindowsForms>true</UseWindowsForms>` en `UDES.DisplayControl.csproj` (utilizando referencias explícitas `System.Windows.Forms.NotifyIcon` para evitar ambigüedad con WPF) y registra un ícono institucional en la bandeja del sistema con menú contextual formal: `"Abrir Panel de Control"`, `"Pausar / Reanudar Emisión"` y `"Salir del Sistema"`.
   - Al cerrar la ventana administrativa con la `X`, oculta únicamente el panel (`e.Cancel = true; this.Hide();`) manteniendo `DisplayWindow` transmitiendo en vivo en segundo plano.
   - Incluye el botón explícito `"Salir del Sistema"` en la barra superior de `MainWindow` para el cierre completo del proceso.
2. **Control de Instancia Única con Recuperación de Ventana:**
   - Implementa un `Mutex` global combinado con `EventWaitHandle` en `App.xaml.cs`: si el programa ya se encuentra en ejecución (visible o minimizado en la bandeja del sistema) y el operador abre nuevamente `UDES.DisplayControl.exe`, la instancia activa restaura y enfoca `MainWindow` de inmediato sin errores ni bloqueos.
3. **Persistencia del Último Anuncio Emitido (`LastPlayedIndex`):**
   - Registra `LastPlayedIndex` en `screen_config` cada vez que avanza el carrusel en `DisplayWindow`, de modo que al reiniciar la aplicación reanude exactamente en el mismo anuncio.

---

## 7. MANUAL DE USO INSTITUCIONAL Y AUTOINICIO CON WINDOWS
1. **Ventana Modal `"Manual de Uso"` (`Views/UserManualModal.xaml`):**
   - Botón `"Manual de Uso"` en la barra superior de `MainWindow` que despliega una guía técnica formal y estructurada en español dividida en 5 secciones:
     1. *Arquitectura de Doble Ventana y Área de Captura (640x480 px).*
     2. *Gestión de Contenidos Multimedia, Encuadre y Guardado Automático.*
     3. *Ordenamiento de Lista, Tiempos de Exposición y Pantalla Dividida.*
     4. *Transmisión en Vivo de Aplicaciones Externas y Modo Pausa Institucional.*
     5. *Operación Continua en Segundo Plano, Cierre Remoto (RustDesk) y Autoinicio.*
2. **Arranque Automático con Windows (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`):**
   - Incorpora en la ventana `Área de Pantalla` la opción `"Iniciar automáticamente al encender el equipo"` para registrar o eliminar la ruta de `UDES.DisplayControl.exe` en el registro de Windows, garantizando la reanudación autónoma tras cortes de suministro eléctrico.

---

## 8. ENTREGABLES OBLIGATORIOS
1. Código fuente actualizado, limpio de emojis y compilable sin errores en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.
2. Migración SQL diferencial en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.0.sql`.
3. Esquema maestro consolidado actualizado en `C:\Dev\UDES Pantalla\schema.sql`.
4. Informe técnico de cierre en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\informes\informe-3.0.md`.