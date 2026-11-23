# INFORME TÉCNICO DE CIERRE — TRAMO 3.5
## Captura Externa a 60 FPS sin Tirones, Unificación de Selector de Destino en Lienzo, Actualización de Manual y Empaquetado Limpio sin Residuos

---

## 1. Resumen Ejecutivo
Se completó el **Pedido 3.5** sobre la solución **UDES Display Control** (`C:\Dev\UDES Pantalla\src\UDES.DisplayControl\` y `C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\`), conservando el estándar institucional oficial de la Universidad de Santander (UDES) (`#014C97`, `#0B2545`, `#CEA284`, `#F8FAFC`, `#FFFFFF`, `#1E293B` y `#991B1B`) y sin emojis en la interfaz ni en la documentación.

---

## 2. Sincronización SQL (`sql-3.5.sql`)
- Creado el archivo [sql-3.5.sql](file:///C:/Dev/UDES%20Pantalla/Tramos/Tramo-3.0-Manual-y-Autoinicio/sql/sql-3.5.sql) con el contenido:
  ```sql
  -- Sin cambios de esquema en Tramo 3.5
  ```

---

## 3. Empaquetado Limpio sin Archivos `.pdb` ni `.dll` Sueltos
1. **[UDES.DisplayControl.csproj](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/UDES.DisplayControl.csproj#L19-L20):**
   - Agregados `<DebugType>none</DebugType>` y `<DebugSymbols>false</DebugSymbols>` dentro del `<PropertyGroup>` principal para generar ejecutables únicos limpios sin símbolos `.pdb` auxiliares al publicar con `PublishSingleFile=true`.
2. **[UDES.DisplayControl.Installer.csproj](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl.Installer/UDES.DisplayControl.Installer.csproj#L19-L20):**
   - Agregados `<DebugType>none</DebugType>` y `<DebugSymbols>false</DebugSymbols>` dentro del `<PropertyGroup>` principal con el mismo fin de empaquetado limpio.

---

## 4. Captura Externa a 60 FPS Fluidos
1. **[WindowCaptureService.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Services/WindowCaptureService.cs#L61-L62):**
   - Agregado el buffer `[ThreadStatic] private static byte[]? _sampleRowBuffer;` y optimizado `IsBitmapCompletelyBlack(BitmapSource bitmap)` para reutilizar dicho buffer y muestrear `8` filas × `12` columnas, evitando asignaciones repetitivas de arreglos por cada fotograma a 60 FPS.
2. **[DisplayWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml#L367-L371):**
   - Configurado `RenderOptions.BitmapScalingMode="Linear"` en `LiveWindowCaptureImage` para acelerar el escalado por GPU DirectX hacia el lienzo `640×480`.
3. **[DisplayWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/DisplayWindow.xaml.cs#L121-L122):**
   - Configurado `_captureTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };` (`60 FPS` por defecto) y agregados `_isCapturingFrame`, `_captureFps` y la propiedad pública `CaptureFps`.
   - Implementado `SetCaptureFps(int fps)` (`60` → `16 ms`, `30` → `33 ms`, `25` → `40 ms`) para ajustar el intervalo de captura en tiempo real.
   - Protegidos `CaptureTimer_Tick` y `CaptureAndRenderExternalFrame()` con la bandera `_isCapturingFrame` dentro de un bloque `try/finally` (y reinicio en `StopExternalWindowCapture`) para evitar solapamientos o encolamientos de ticks si un fotograma excede `16 ms`.
4. **[ScreenConfigModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/ScreenConfigModal.xaml#L186-L197) y [ScreenConfigModal.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/ScreenConfigModal.xaml.cs#L37-L42):**
   - Agregado el selector `Fluidez de Captura en Vivo (FPS)` (`CmbCaptureFps`) con las tres opciones:
     - `60 FPS — Máxima Fluidez (Videos y Eventos en Vivo)` (`60`, predeterminado)
     - `30 FPS — Estándar` (`30`)
     - `25 FPS — Modo Ahorro de Recursos` (`25`)
   - Conectado en vivo con `DisplayWindow.SetCaptureFps(int fps)` mediante `onCaptureFpsChanged` en [MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs#L877-L909) (`BtnScreenArea_Click`), aplicando además `SelectedCaptureFps` al confirmar.

---

## 5. Unificación de Selectores en Vista Previa y Destino en Modales
1. **[MainWindow.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml#L968-L981) y [MainWindow.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/MainWindow.xaml.cs#L72-L77):**
   - Eliminado el segundo `ComboBox` (`CmbCaptureTargetZone` / `Proyectar captura en:`) del panel derecho de `MainWindow.xaml`, junto con sus miembros asociados en `MainWindow.xaml.cs`.
   - Unificado el selector principal bajo el título `Disposición de Pantalla LED:` con las opciones:
     - `Pantalla Completa (100%)` (`Full`)
     - `División Vertical — Izquierda / Derecha (50/50)` (`SplitVertical`)
     - `División Horizontal — Superior / Inferior (50/50)` (`SplitHorizontal`)
2. **[WindowPickerModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/WindowPickerModal.xaml#L184-L196) y [WindowPickerModal.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/WindowPickerModal.xaml.cs#L16-L21):**
   - Actualizada la etiqueta a `Proyectar ventana en:` y las opciones de `CaptureTargetZoneOptions` a `Pantalla Completa 100%`, `Zona 1 — Mitad 50%` y `Zona 2 — Mitad 50%`.
3. **[SavedShortcutsModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/SavedShortcutsModal.xaml#L187-L217) y [SavedShortcutsModal.xaml.cs](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/SavedShortcutsModal.xaml.cs#L21-L45):**
   - Incorporado el selector `Proyectar ventana en:` (`CmbCaptureTargetZone`) con las opciones `Pantalla Completa 100%`, `Zona 1 — Mitad 50%` y `Zona 2 — Mitad 50%`, exponiendo `SelectedTargetZone` y conectándolo desde `MainWindow.BtnSavedShortcuts_Click`.

---

## 6. Actualización del Manual de Uso Institucional (`UserManualModal.xaml`)
- Actualizadas las 5 secciones de [UserManualModal.xaml](file:///C:/Dev/UDES%20Pantalla/src/UDES.DisplayControl/Views/UserManualModal.xaml#L60-L194) para reflejar con precisión:
  - **Sección 1:** Selección de **Pantalla / Monitor de Salida Destino** en *Área de Pantalla* (salida `640×480` en pantalla externa LED manteniendo libre el monitor principal) y configuración de **Fluidez de Captura en Vivo (60 FPS, 30 FPS y 25 FPS)**.
  - **Sección 2:** Carga de `.jpg`, `.jpeg`, `.png`, `.gif` y `.mp4`, modos de encuadre (*Proporcional*, *Rellenar Pantalla*, *Recorte Centrado*) y herramienta *Recortar / Zoom*.
  - **Sección 3:** Ordenamiento por arrastre (`Drag & Drop`), ajustes globales masivos y **Pantalla Dividida (50/50)** mediante *Disposición de Pantalla LED*.
  - **Sección 4:** **Transmitir Programa Abierto** (vista previa en vivo y selector *Proyectar ventana en:* `Pantalla Completa 100%`, `Zona 1 — Mitad 50%` o `Zona 2 — Mitad 50%`), **Accesos Guardados** (detección automática de navegador y URL para proyección en un clic) y **Modo Pausa Institucional UDES**.
  - **Sección 5:** Bandeja del sistema en segundo plano, recuperación de instancia única, autoinicio con Windows y cierre seguro de *RustDesk*.

---

## 7. Verificación y Estado de Compilación
- **Revisión estática de código y XAML:**
  - Se verificaron mediante lectura directa los archivos modificados (`UDES.DisplayControl.csproj`, `UDES.DisplayControl.Installer.csproj`, `WindowCaptureService.cs`, `DisplayWindow.xaml`, `DisplayWindow.xaml.cs`, `ScreenConfigModal.xaml`, `ScreenConfigModal.xaml.cs`, `MainWindow.xaml`, `MainWindow.xaml.cs`, `WindowPickerModal.xaml`, `WindowPickerModal.xaml.cs`, `SavedShortcutsModal.xaml`, `SavedShortcutsModal.xaml.cs` y `UserManualModal.xaml`), comprobando que no quedaron referencias rotas a `CmbCaptureTargetZone` en `MainWindow` y que las firmas de constructores y eventos coinciden.
- **Ejecución de compilación en terminal:**
  - Al intentar ejecutar `dotnet build "c:\Dev\UDES Pantalla\src\UDES.DisplayControl\UDES.DisplayControl.csproj"` mediante `run_command`, la herramienta reportó `exec: "c:\\Dev\\UDES Pantalla\\powershell": executable file not found in %PATH%`, por lo que la compilación y publicación en ejecutable único deben ejecutarse localmente en una consola PowerShell o Símbolo del sistema de Windows con el SDK de .NET 8 instalado:
    ```powershell
    dotnet publish "C:\Dev\UDES Pantalla\src\UDES.DisplayControl\UDES.DisplayControl.csproj" -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o "C:\Dev\UDES Pantalla\Ejecutable"
    dotnet publish "C:\Dev\UDES Pantalla\src\UDES.DisplayControl.Installer\UDES.DisplayControl.Installer.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o "C:\Dev\UDES Pantalla\Instalador"
    ```
