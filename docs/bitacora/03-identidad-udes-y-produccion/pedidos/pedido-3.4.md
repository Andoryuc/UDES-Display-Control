# PEDIDO 3.4: Prioridad Visual de Modales, Programa Abierto en Pantalla Dividida 50/50, Selector de Pantalla de Salida, Ícono Oficial y Asistente Instalador USB

## 1. REGLAS ESTRICTAS DE EJECUCIÓN Y ESTÁNDAR INSTITUCIONAL
1. **Estándar Formal UDES:** Mantén cero emojis y conserva la paleta institucional oficial (`#014C97`, `#0B2545`, `#CEA284`, `#F8FAFC`, `#FFFFFF`, `#1E293B` y `#991B1B` para detención/eliminación).
2. **Sincronización SQL (`sql-3.4.sql`):** Crea `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.4.sql` indicando `-- Sin cambios de esquema en Tramo 3.4`.
3. **Metadatos de Autoría y Corporación (`UDES.DisplayControl.csproj`):**
   - Actualiza `<Company>` y `<Copyright>` en `src\UDES.DisplayControl\UDES.DisplayControl.csproj`:
     - `<Company>Universidad de Santander (UDES) — CCQ</Company>`
     - `<Authors>Andrés Felipe Castilla Caselles — CCQ</Authors>`
     - `<Copyright>Andrés Felipe Castilla Caselles | Ingeniería en Ciencias de la Computación e Inteligencia Artificial (UDES) | CCQ</Copyright>`

---

## 2. CORRECCIÓN DE PRIORIDAD DE VENTANAS MODALES (`MainWindow.xaml.cs` y `DisplayWindow.xaml.cs`)
1. **Evitar que `DisplayWindow` tape los modales:**
   - Agrega un método público `SetTemporaryBehindModals(bool behind)` en `DisplayWindow.xaml.cs`:
     - Cuando `behind == true`, establece `this.Topmost = false;`.
     - Cuando `behind == false`, restablece `this.Topmost = true;` (si `this.IsVisible`).
   - Crea un helper `ShowModalSafely(Window modal)` en `MainWindow.xaml.cs` que llame a `_displayWindow?.SetTemporaryBehindModals(true)` antes de `modal.ShowDialog()` y `_displayWindow?.SetTemporaryBehindModals(false)` en un bloque `finally`. Úsalo para abrir `ScreenConfigModal`, `PauseConfigModal`, `WindowPickerModal`, `SavedShortcutsModal`, `UserManualModal` y `CropAdjustModal`.

---

## 3. TRANSMISIÓN DE PROGRAMA ABIERTO EN PANTALLA DIVIDIDA (50% PROGRAMA + 50% PUBLICIDAD)
1. **Selector de Destino de Captura Externa (`Views/DisplayWindow.xaml`, `DisplayWindow.xaml.cs`, `WindowPickerModal.xaml`):**
   - Agrega un parámetro `int targetZone = 0` (`0` = Pantalla Completa 100%, `1` = Zona 1 50%, `2` = Zona 2 50%) en `DisplayWindow.StartExternalWindowCapture(IntPtr hwnd, string processName, string title, int targetZone = 0)`.
   - Si `targetZone == 0`: comportamiento actual (`LiveCaptureOverlay` ocupa el 100% del lienzo `640×480`).
   - Si `targetZone == 1` o `targetZone == 2`:
     - Activa `SplitLayoutGrid` (usando `SplitVertical` si `_config.LayoutMode == "Full"`).
     - Coloca `LiveCaptureOverlay` **dentro de la mitad correspondiente** (`Zone1Host` si `targetZone == 1` o `Zone2Host` si `targetZone == 2`), mientras la otra mitad continúa reproduciendo en bucle su lista de imágenes/videos institucionales de la UDES.
   - En `WindowPickerModal.xaml` (y en el panel derecho de `MainWindow.xaml`), agrega un selector compacto **`Proyectar captura en:`** con las opciones:
     - `"Pantalla Completa (100%)"` (`0`)
     - `"Zona 1 — Mitad Izquierda / Superior (50%)"` (`1`)
     - `"Zona 2 — Mitad Derecha / Inferior (50%)"` (`2`)

---

## 4. SELECTOR DE PANTALLA / MONITOR DE SALIDA DESTINO (`Views/ScreenConfigModal.xaml` y `.xaml.cs`)
1. **Detección Real de Monitores y Salidas Conectadas:**
   - En `ScreenConfigModal.xaml`, agrega en la parte superior un selector **`Pantalla / Monitor de Salida Destino`** que enumere mediante `System.Windows.Forms.Screen.AllScreens` todas las pantallas conectadas al equipo, mostrando para cada una:
     - Nombre descriptivo (`Pantalla 1 (Principal)` / `Pantalla 2 (Salida Externa / LED)`), resolución (`Bounds.Width × Bounds.Height`) y coordenadas (`X, Y`).
   - Al seleccionar una pantalla en el `ComboBox`, rellena automáticamente los campos `Inicio X` (`Bounds.Left`) e `Inicio Y` (`Bounds.Top`) para que al pulsar **Aplicar** la ventana LED se posicione y guarde directamente en esa salida física.

---

## 5. ÍCONO OFICIAL `.ICO` Y ASISTENTE INSTALADOR PASO A PASO PARA USB (`UDES.DisplayControl.Installer`)
1. **Generación de Ícono Oficial (`Assets/app_icon.ico`):**
   - Amplía `Assets/Extract-BrandAssets.ps1` (y `BrandAssetService.cs`) para generar automáticamente `Assets/app_icon.ico` (multi-resolución 32×32, 64×64, 128×128) a partir de `Assets/escudo_udes.png` sobre fondo institucional `#014C97` con borde `#CEA284`, y configura `<ApplicationIcon>Assets\app_icon.ico</ApplicationIcon>` en `UDES.DisplayControl.csproj`.
2. **Proyecto Instalador Nativo Paso a Paso (`src\UDES.DisplayControl.Installer\`):**
   - Crea un proyecto WPF .NET 8 autocontenido en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\UDES.DisplayControl.Installer.csproj` (`<OutputType>WinExe</OutputType>`, `<TargetFramework>net8.0-windows</TargetFramework>`, `<UseWPF>true</UseWPF>`, `<UseWindowsForms>true</UseWindowsForms>`, `<ApplicationIcon>..\UDES.DisplayControl\Assets\app_icon.ico</ApplicationIcon>`) con los mismos metadatos de autoría (`Andrés Felipe Castilla Caselles | Ingeniería en Ciencias de la Computación e Inteligencia Artificial | UDES | CCQ`).
   - Empaqueta `C:\Dev\UDES Pantalla\Ejecutable\UDES.DisplayControl.exe` como `<EmbeddedResource Include="..\..\Ejecutable\UDES.DisplayControl.exe" LogicalName="UDES.DisplayControl.exe" />` dentro del instalador.
   - Implementa un asistente formal de instalación en 4 pasos (`MainWindow.xaml` / `.cs` con estética institucional UDES `#014C97` y `#CEA284`, sin emojis):
     - **Paso 1 — Bienvenida y Autoría:** Presentación formal de **UDES Display Control**, escudo UDES, descripción del sistema y créditos visibles de autoría: **Desarrollado por: Andrés Felipe Castilla Caselles — Ingeniería en Ciencias de la Computación e Inteligencia Artificial (Universidad de Santander - UDES) | CCQ**.
     - **Paso 2 — Destino y Opciones del Sistema:** Ruta de instalación editable (por defecto `C:\Program Files\UDES Display Control` o `%LocalAppData%\UDES Display Control` sin requerir permisos elevados), con casillas marcadas por defecto para:
       - `"Crear acceso directo en el Escritorio"` (usando `WScript.Shell` COM para generar `UDES Display Control.lnk` con su ícono oficial).
       - `"Configurar inicio automático al encender Windows"` (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`).
     - **Paso 3 — Instalación en Progreso:** Barra de progreso institucional extrayendo `UDES.DisplayControl.exe` a la carpeta destino, creando los accesos directos y registrando la aplicación en Windows (`HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\UDESDisplayControl` con `DisplayName`, `Publisher = "Andrés Felipe Castilla Caselles — UDES / CCQ"`, `UninstallString`).
     - **Paso 4 — Finalización:** Confirmación de instalación exitosa con casilla `"Iniciar UDES Display Control ahora"` y botón `"Finalizar"`.

---

## 6. ENTREGABLES OBLIGATORIOS
1. Proyecto principal actualizado en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.
2. Proyecto instalador listo para compilar en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\`.
3. Archivo `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.4.sql`.
4. Informe de cierre en `C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\informes\informe-3.4.md`.