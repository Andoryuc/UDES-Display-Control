# PEDIDO 1.0: Construcción de MVP Funcional, Arquitectura Doble Ventana y Generación de Ejecutable (.EXE)

## 1. REGLAS ESTRICTAS DE TRABAJO E INFRAESTRUCTURA
1. **Cero sobre-análisis:** Ejecuta las instrucciones de forma directa, limpia y sin pasos innecesarios.
2. **Respeto absoluto a `schema.sql`:** El archivo `C:\Dev\UDES Pantalla\schema.sql` es de **SOLO LECTURA**. NUNCA lo modifiques directamente. Si propones mejoras o datos iniciales de base de datos, escríbelos únicamente dentro de `C:\Dev\UDES Pantalla\Tramos\Tramo-1.0-MVP-Ejecutable\sql\sql-1.0.sql`.
3. **Objetivo Prioritario (Ejecutable inmediato):** Al finalizar la creación del código en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl`, debes compilar y publicar un archivo `.exe` funcional dentro de `C:\Dev\UDES Pantalla\Ejecutable\` usando la terminal (`dotnet build` / `dotnet publish`), de modo que el usuario pueda hacer doble clic en `UDES.DisplayControl.exe` y ver el programa funcionando de inmediato.
4. **Informe obligatorio:** Al terminar, genera un informe detallado en `C:\Dev\UDES Pantalla\Tramos\Tramo-1.0-MVP-Ejecutable\informes\informe-1.0.md` explicando qué se construyó, dónde está el `.exe` y el estado del SQL.

---

## 2. CONTEXTO DEL PROYECTO
Estamos desarrollando **UDES Display Control** en **C# (.NET 8 - WPF)** para reemplazar el software antiguo LEDStudio V12.60 que controla la pantalla LED gigante de la Universidad de Santander (UDES).
La pantalla física LED funciona con una tarjeta enviadora (Sending Card) que captura los píxeles de la esquina superior izquierda del monitor en las coordenadas `X = 0, Y = 0` con tamaño `640 x 480`.

---

## 3. ARQUITECTURA DE CARPETAS A CREAR EN `src/`
Crea la solución de C# WPF (.NET 8) dentro de `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\` con esta organización profesional:
- `Models/` (`MediaItem.cs`, `ScreenConfig.cs`)
- `Services/` (`DatabaseService.cs` con SQLite + espejo automático en JSON `playlist_config.json`)
- `Views/` (`MainWindow.xaml` para el Panel de Control Minimalista, `DisplayWindow.xaml` para el Lienzo LED 640x480, `ScreenConfigModal.xaml` para editar X, Y, Ancho y Alto)
- `App.xaml` y `UDES.DisplayControl.csproj` (incluyendo paquete `Microsoft.Data.Sqlite`).

---

## 4. ESPECIFICACIONES TÉCNICAS EXACTAS A IMPLEMENTAR SIN OMISIÓN

### 4.1. Frontend Moderno y Minimalista (`MainWindow.xaml`)
- **Idioma:** 100% en español claro y amigable.
- **Estilo Visual:** Minimalista moderno estilo Windows 11 / Fluent UI. Fondo principal `#F8FAFC`, tarjetas blancas `#FFFFFF` con bordes redondeados (`CornerRadius="8"`) y borde `#E2E8F0`, acento institucional azul oscuro `#1E3A8A`, estado activo en verde `#10B981` y estado en pausa en ámbar `#F59E0B`.
- **Barra Superior:**
  - Título limpio: "UDES Display Control — Gestión de Pantalla Gigante".
  - Indicador de estado en vivo: `"● TRANSMITIENDO EN VIVO"` o `"⏸ EN PAUSA (MOSTRANDO FONDO UDES)"`.
  - Botón `"⚙ Área de Pantalla (640x480)"` y botón `"🖼 Configurar Fondo de Pausa"`.
- **Barra de Acciones Principales:**
  - Botón primario `"+ Agregar Imágenes o Videos"` (soporta `.jpg`, `.jpeg`, `.png`, `.mp4` y también arrastrar archivos desde el Explorador de Windows).
  - Botón grande de alternancia `"⏸ Pausar Transmisión"` / `"▶ Reanudar Transmisión"`.
  - Botón `"⏭ Saltar al Siguiente"` para probar cambios de inmediato en vivo.
  - Etiqueta de tranquilidad: `"✓ Guardado automático activo (SQLite + JSON)"`.
- **Lista de Reproducción con Drag & Drop:**
  - Mostrar cada elemento con: Orden (`#1`, `#2`...), Tipo (`[IMG]` o `[VIDEO]`), Nombre del archivo, campo numérico editable `"Espera (seg)"` (por defecto `200`), ComboBox `"Transición"` con las opciones: `Aleatoria`, `Fundido Suave`, `Deslizar Izquierda`, `Deslizar Derecha`, `Zoom Suave`, `Corte Directo` (por defecto `Aleatoria`), y botones `▲` (Subir), `▼` (Bajar) y `✕` (Eliminar en rojo).
  - Permitir **Drag & Drop** (arrastrar y soltar filas con el ratón) para reordenar los elementos.

### 4.2. Ventana de Transmisión LED (`DisplayWindow.xaml`)
- Ventana independiente sin bordes: `WindowStyle="None"`, `ResizeMode="NoResize"`, `Topmost="True"`, `ShowInTaskbar="False"`.
- Posicionada exactamente según la configuración (`Left=0`, `Top=0`, `Width=640`, `Height=480`).
- **Reproducción Multimedia y Transiciones:**
  - Mostrar imágenes (`.jpg`, `.jpeg`, `.png`) durante los segundos configurados (defecto 200s) aplicando la transición seleccionada (si es `Aleatoria`, elegir al azar entre Fundido, Deslizar Izquierda/Derecha o Zoom usando `Storyboard` de WPF de 0.8s).
  - Reproducir videos (`.mp4`) mediante `MediaElement` (silenciado por defecto) pasando al siguiente ítem al finalizar el video (`MediaEnded`).
- **Solución Crítica al Modo Pausa (Fondo Institucional):**
  - Cuando el usuario presione `"Pausar Transmisión"`, `DisplayWindow` debe ocultar inmediatamente el carrusel de anuncios y mostrar a pantalla completa (640x480) la imagen configurada como Fondo de Pausa. Si no se ha elegido una imagen personalizada aún, mostrar un diseño institucional elegante en fondo azul oscuro (`#0F172A`) con el texto centrado `"UNIVERSIDAD DE SANTANDER - UDES"`.

### 4.3. Persistencia Automática y Prevención de Suspensión (RustDesk)
- Al iniciar la app, inicializar automáticamente la base de datos local `udes_pantalla.db` leyendo las tablas definidas en `schema.sql` (o creándolas si el archivo `.db` no existe) y guardar cada cambio al instante sin botón de guardar.
- Incluir `SetThreadExecutionState` de `kernel32.dll` para impedir que Windows apague el monitor o entre en suspensión cuando se desconecte RustDesk.

---

## 5. ENTREGABLES FINALES DE ESTA EJECUCIÓN
1. Código fuente completo y limpio en `C:\Dev\UDES Pantalla\src\UDES.DisplayControl\`.
2. Ejecutable compilado listo para abrir en `C:\Dev\UDES Pantalla\Ejecutable\UDES.DisplayControl.exe`.
3. Archivo `C:\Dev\UDES Pantalla\Tramos\Tramo-1.0-MVP-Ejecutable\sql\sql-1.0.sql` con la documentación del esquema inicial aplicado.
4. Informe detallado en `C:\Dev\UDES Pantalla\Tramos\Tramo-1.0-MVP-Ejecutable\informes\informe-1.0.md`.