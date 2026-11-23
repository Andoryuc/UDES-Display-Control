# PEDIDO 3.6: Lienzo LED Negro Puro (#000000), Pantalla Dividida en Captura Externa, Manual Tipo Libro Amigable e Instalador Autocontenido Real

## 1. REGLAS ESTRICTAS DE EJECUCIÓN
1. **Conservar estética formal en `MainWindow` y eliminar fondos/logos en `DisplayWindow`:** Mantén la interfaz administrativa (`MainWindow`) limpia y sin emojis, pero deja la ventana de transmisión (`DisplayWindow`) completamente limpia en negro puro (`#000000`).
2. **Sincronización SQL (`sql-3.6.sql`):** Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.6.sql` indicando `-- Sin cambios de esquema en Tramo 3.6`.

---

## 2. LIENZO DE TRANSMISIÓN 100% NEGRO PURO (`Views/DisplayWindow.xaml` y `.xaml.cs`)
1. **Eliminar por completo fondos institucionales, bordes dorados y logotipos de la pantalla LED:**
   - En `DisplayWindow.xaml`:
     - Establece `Background="#000000"` en `<Window>` y en `RootCanvas`.
     - En `SingleMediaContainer`: cambia `ProportionalBrandBackdrop` a un simple `<Border Background="#000000" Panel.ZIndex="0" />` sin degradados azules, sin líneas doradas y sin logotipos/marcas de agua de la UDES.
     - En `SplitLayoutGrid` (`Zone1Host` y `Zone2Host`): establece `Background="#000000"` en ambos contenedores y en el divisor central (`Background="#000000"` o `1 px` `#111111`), sin logos ni encabezados UDES.
     - En `PauseOverlay`: si `_config.PauseImagePath` está vacío (Fondo de Pausa predeterminado), muestra únicamente un lienzo **100 % negro puro (`#000000`)** sin escudos, sin textos y sin bordes. Si el usuario configuró una imagen/GIF personalizada en *Fondo de Pausa*, muéstrala sobre fondo `#000000`.
     - En `CustomShieldTransitionOverlay`: usa paneles en negro `#000000` (y el escudo solo si el usuario eligió explícitamente esa transición en una fila).

---

## 3. PANTALLA DIVIDIDA (`50/50`) FUNCIONAL CON CAPTURA DE PROGRAMA ABIERTO (`Views/DisplayWindow.xaml.cs` y `MainWindow.xaml.cs`)
1. **Compatibilidad total entre `LayoutMode` y Captura Externa (`_isCapturingExternalWindow`):**
   - Cuando `_isCapturingExternalWindow == true` y el usuario cambie `Disposición de Pantalla LED` en `MainWindow` (o elija destino al proyectar):
     - Si `LayoutMode == "Full"`: oculta `SplitLayoutGrid`, muestra `LiveWindowCaptureImage` ocupando el 100 % de `RootCanvas`.
     - Si `LayoutMode == "SplitVertical"` o `"SplitHorizontal"`: muestra `SplitLayoutGrid` en dos mitades iguales (`50% / 50%`), ubica `LiveWindowCaptureImage` dentro de la zona elegida (`Zone1Host` por defecto si no se especificó `Zone2`, o `Zone2Host` si se eligió Zona 2) con `Visibility.Visible`, y ejecuta normalmente el ciclo multimedia en la otra mitad (`Zone2` o `Zone1`).
   - Verifica también que en modo normal (sin captura externa), cambiar entre `Full`, `SplitVertical` y `SplitHorizontal` actualice `DisplayWindow` inmediatamente en vivo.

---

## 4. MANUAL DE USO INTERACTIVO "TIPO LIBRO" AMIGABLE (`Views/UserManualModal.xaml` y `.xaml.cs`)
1. **Rediseño completo estilo libro ilustrado (`Width="880"`, `Height="580"`):**
   - Elimina todo lenguaje técnico o de programación (prohibido mencionar *SQLite*, *JSON*, *Sending Card*, *FPS*, *ms*, *arquitectura*, *buffers*, *instancia única* o *RustDesk* con jerga técnica). Escribe en español cálido, claro y sencillo para cualquier persona que opere la pantalla.
   - **Diseño visual de libro abierto:**
     - **Columna izquierda (`230 px`, color crema cálido `#F1ECE1` con borde derecho `#D6CFC2`):** Portada/Índice del libro con título `"Guía Práctica de Uso"`, subtítulo `"Pantalla Institucional UDES"` y los **6 capítulos clicables** tipo separadores de libro:
       1. *Capítulo 1: Primeros Pasos*
       2. *Capítulo 2: Subir Fotos y Videos*
       3. *Capítulo 3: Ordenar y Ajustar*
       4. *Capítulo 4: Dividir la Pantalla*
       5. *Capítulo 5: Proyectar Páginas o Videos en Vivo*
       6. *Capítulo 6: Pausar y Cerrar con Seguridad*
     - **Página derecha (`*`, fondo papel cálido `#FFFDF9` con borde `#E2DDD5`):** Muestra una sola página a la vez (estilo libro) con:
       - Encabezado de capítulo y número de página (`"Página 1 de 6"`).
       - **Ilustración visual / esquema gráfico de la interfaz** (construido con controles visuales XAML limpios que muestran botones, tarjetas, zonas 1/2 y controles reales, con soporte automático para mostrar imágenes reales si existen en `Assets/Manual/pagina1_inicio.png` ... `pagina6_cierre.png`).
       - Explicación breve en 3 o 4 puntos sencillos y un cuadro de *"Consejo práctico"*.
       - Barra inferior de navegación de libro con botones **`"◀ Página Anterior"`**, indicador central **`"Página X de 6"`** y **`"Página Siguiente ▶"`**.

---

## 5. INSTALADOR AUTOCONTENIDO REAL EN UN SOLO `.EXE` (`UDES.DisplayControl.csproj`, `UDES.DisplayControl.Installer.csproj` e Instalador)
1. **Empaquetado 100 % Single-File con librerías nativas incluidas:**
   - En `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\UDES.DisplayControl.csproj`, agrega dentro del `<PropertyGroup>` principal:
     ```xml
     <PublishSingleFile>true</PublishSingleFile>
     <SelfContained>true</SelfContained>
     <RuntimeIdentifier>win-x64</RuntimeIdentifier>
     <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
     <IncludeAllContentForSelfExtract>true</IncludeAllContentForSelfExtract>
     <DebugType>none</DebugType>
     <DebugSymbols>false</DebugSymbols>
     ```
   - Agrega exactamente esas mismas propiedades dentro de `C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\UDES.DisplayControl.Installer.csproj` para que `UDES.DisplayControl.Installer.exe` funcione como **un único archivo independiente** en cualquier carpeta (Descargas, Escritorio o USB) sin requerir archivos `.dll` externos.
2. **Extracción y arranque garantizado en `UDES.DisplayControl.Installer`:**
   - Verifica que `UDES.DisplayControl.Installer.csproj` incruste como `<EmbeddedResource>` el binario publicado `..\..\Ejecutable\UDES.DisplayControl.exe`.
   - En el código de instalación (`MainWindow.xaml.cs` del instalador):
     - Extrae el recurso incrustado directamente como `UDES.DisplayControl.exe` (sin crear archivos `.dll` sueltos) en la carpeta destino elegida, crea la subcarpeta vacía `Media\`, y extrae `app_icon.ico`.
     - Crea el acceso directo en el Escritorio y en el Menú Inicio apuntando a `UDES.DisplayControl.exe` con `WorkingDirectory` en la carpeta de instalación.
     - Al pulsar **`Finalizar`** con la casilla *"Iniciar UDES Display Control ahora"* marcada, ejecuta `Process.Start(new ProcessStartInfo { FileName = installedExePath, WorkingDirectory = installDir, UseShellExecute = true })` antes de cerrar el instalador.

---

## 6. ENTREGABLES OBLIGATORIOS
1. Código fuente actualizado en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\` y `C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\`.
2. Archivo `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.6.sql`.
3. Informe de cierre en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\informes\informe-3.6.md`.