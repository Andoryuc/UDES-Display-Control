# PEDIDO 3.5: Captura Externa a 60 FPS sin Tirones, Unificación de Selector de Destino en Lienzo, Actualización de Manual y Empaquetado Limpio sin Residuos

## 1. REGLAS ESTRICTAS DE EJECUCIÓN
1. **Estándar Institucional UDES:** Cero emojis y paleta institucional oficial (`#014C97`, `#0B2545`, `#CEA284`, `#F8FAFC`, `#FFFFFF`, `#1E293B` y `#991B1B`).
2. **Empaquetado Limpio sin Archivos `.pdb` ni `.dll` Sueltos (`UDES.DisplayControl.csproj` y `UDES.DisplayControl.Installer.csproj`):**
   - Agrega `<DebugType>none</DebugType>` y `<DebugSymbols>false</DebugSymbols>` en el `<PropertyGroup>` de ambos `.csproj` para que `dotnet publish -p:PublishSingleFile=true` genere un único archivo `.exe` limpio sin archivos `.pdb` auxiliares.
3. **Sincronización SQL (`sql-3.5.sql`):** Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.5.sql` indicando `-- Sin cambios de esquema en Tramo 3.5`.

---

## 2. CAPTURA EXTERNA A 60 FPS FLUIDOS (`Services/WindowCaptureService.cs`, `DisplayWindow.xaml.cs`, `ScreenConfigModal.xaml`)
1. **Motor de 60 FPS (`16 ms`) sin Tirones:**
   - En `DisplayWindow.xaml.cs`, configura `_captureTimer.Interval = TimeSpan.FromMilliseconds(16);` (`60 FPS` por defecto) y evita solapamientos de ticks mediante una bandera `bool _isCapturingFrame` para que si un fotograma tarda más de `16 ms`, nunca se encole ni congele la interfaz.
   - En `DisplayWindow.xaml`, establece `RenderOptions.BitmapScalingMode="Linear"` en `LiveWindowCaptureImage` para acelerar el escalado por GPU DirectX a `640×480`.
2. **Selector de Tasa de Fotogramas (`FPS`) en `ScreenConfigModal.xaml`:**
   - Agrega un selector **`Fluidez de Captura en Vivo (FPS)`** con las opciones:
     - `"60 FPS — Máxima Fluidez (Videos y Eventos en Vivo)"` (`16 ms`, predeterminado)
     - `"30 FPS — Estándar"` (`33 ms`)
     - `"25 FPS — Modo Ahorro de Recursos"` (`40 ms`)
   - Conéctalo en vivo con `DisplayWindow.SetCaptureFps(int fps)` para poder ajustarlo al instante según el rendimiento del PC de la universidad.

---

## 3. UNIFICACIÓN DE SELECTORES EN VISTA PREVIA (`MainWindow.xaml` y `MainWindow.xaml.cs`)
1. **Eliminar la duplicidad visual de desplegables:**
   - En el panel derecho de `MainWindow.xaml`, elimina el segundo `ComboBox` (`Proyectar captura en:`) que generaba confusión visual al estar pegado debajo de `Disposición de Pantalla`.
   - Deja un único selector principal **`Disposición de Pantalla LED`** con 3 opciones claras:
     - `"Pantalla Completa (100%)"` (`Full`)
     - `"División Vertical — Izquierda / Derecha (50/50)"` (`SplitVertical`)
     - `"División Horizontal — Superior / Inferior (50/50)"` (`SplitHorizontal`)
   - Dentro de `WindowPickerModal.xaml` y `SavedShortcutsModal.xaml`, mantén el selector **`Proyectar ventana en:`** (`Pantalla Completa 100%`, `Zona 1 — Mitad 50%`, `Zona 2 — Mitad 50%`) para elegir si el navegador/programa ocupa todo el lienzo o comparte mitad y mitad con la publicidad UDES.

---

## 4. ACTUALIZACIÓN DEL MANUAL DE USO INSTITUCIONAL (`Views/UserManualModal.xaml`)
1. **Sincronizar contenido del Manual con todas las funciones actuales:**
   - Actualiza las secciones de `Views/UserManualModal.xaml` para reflejar con precisión:
     - **Sección 1:** Selección de **Pantalla / Monitor de Salida Destino** en *Área de Pantalla* (explicando que al elegir Pantalla 2 / Salida LED en el PC de la universidad, la ventana `640×480` sale en la pantalla gigante mientras la operadora usa su monitor normal libremente) y configuración de **Fluidez (60 FPS)**.
     - **Sección 2:** Carga de imágenes (`.jpg`, `.png`), animaciones (`.gif`) y videos (`.mp4`), modos de encuadre (*Proporcional*, *Rellenar*, *Recorte Centrado*) y herramienta *Recortar / Zoom*.
     - **Sección 3:** Ordenamiento por arrastre (`Drag & Drop`), ajustes globales masivos y **Pantalla Dividida (50/50)** en dos zonas independientes.
     - **Sección 4:** **Transmitir Programa Abierto** (con vista previa en vivo antes de proyectar) y **Accesos Guardados** (detección automática de navegador y URL para proyección en un clic, en pantalla completa o en mitad de pantalla) + **Modo Pausa Institucional UDES**.
     - **Sección 5:** Ejecución continua en segundo plano desde la bandeja del sistema, recuperación de instancia única, autoinicio con Windows y cierre seguro de *RustDesk*.

---

## 5. ENTREGABLES OBLIGATORIOS
1. Código fuente actualizado y compilable sin errores en `C:\Dev\UDES Pantalla\src\`.
2. Archivo `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.5.sql`.
3. Informe de cierre final en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\informes\informe-3.5.md`.