# PEDIDO 4.0: Reorganización Total, Limpieza, Renombrado de Tramos y Preparación de Repositorio GitHub

## Objetivo General
Reorganizar y limpiar por completo el proyecto ubicado en `C:\Dev\UDES Pantalla\` para dejarlo con una estructura profesional, uniforme y lista para publicar en GitHub como proyecto de ingeniería de software de escritorio en **C# / .NET 8 (WPF)**, **sin romper absolutamente nada de lo que ya funciona** (`UDES.DisplayControl` v3.8.0, `UDES.DisplayControl.Installer` con empaquetado `AppPayload.zip`, calibración UDES inmutable `X:0, Y:250 — 321×241`, base de datos SQLite y generación del instalador único).

---

## Regla de Oro Antes de Mover o Borrar
1. **Auditar primero todo el árbol real** de `C:\Dev\UDES Pantalla\` antes de ejecutar cambios, para confirmar nombres exactos de carpetas, archivos sueltos en la raíz, scripts, activos de marca, carpetas de `Tramos\` y posibles duplicados o residuos de compilación.
2. **NO modificar la lógica interna funcional** de `UDES.DisplayControl` ni de `UDES.DisplayControl.Installer` (modelos, servicios Win32, captura a 60 FPS, ocultado sin pausar, doble transmisión externa, calibración bloqueada ni migraciones SQLite). Únicamente actualizar **rutas relativas** donde un cambio de nombre de carpeta lo requiera (por ejemplo en `.csproj`, `Extract-BrandAssets.ps1` o el script de compilación).
3. **Respetar las convenciones de .NET / Visual Studio:**
   - Mantener los nombres exactos de los proyectos C# dentro de `src/` (`src/UDES.DisplayControl/` y `src/UDES.DisplayControl.Installer/`) para no romper namespaces, referencias de recursos incrustados ni el enlace relativo al ícono `..\UDES.DisplayControl\Assets\app_icon.ico`.
   - Crear un archivo de solución `UDES.DisplayControl.sln` en la raíz que enlace ambos proyectos para que cualquier desarrollador pueda abrir y compilar con `dotnet build` o Visual Studio.

---

## 1. Reorganización y Renombrado de Carpetas y Archivos

Reestructurar `C:\Dev\UDES Pantalla\` al siguiente árbol limpio (usando `kebab-case` en carpetas de documentación, scripts y activos, y respetando `PascalCase` únicamente en proyectos .NET estándar y nombres convencionales como `README.md`, `LICENSE` y `UDES.DisplayControl.sln`):

    UDES Pantalla/
    ├── README.md
    ├── LICENSE
    ├── .gitignore
    ├── UDES.DisplayControl.sln
    ├── src/
    │   ├── UDES.DisplayControl/
    │   │   ├── UDES.DisplayControl.csproj
    │   │   ├── App.xaml / App.xaml.cs
    │   │   ├── Assets/
    │   │   │   ├── app_icon.ico
    │   │   │   ├── escudo_udes.png
    │   │   │   ├── logo_udes_blanco.png
    │   │   │   ├── logo_udes_color.png
    │   │   │   └── Extract-BrandAssets.ps1         (verificando ruta relativa hacia el manual de marca si aplica)
    │   │   ├── Models/
    │   │   ├── Services/
    │   │   └── Views/
    │   └── UDES.DisplayControl.Installer/
    │       ├── UDES.DisplayControl.Installer.csproj
    │       ├── App.xaml / App.xaml.cs
    │       └── MainWindow.xaml / MainWindow.xaml.cs
    │       (AppPayload.zip se mantiene generado localmente por el script, pero IGNORADO en .gitignore)
    ├── database/
    │   └── schema.sql                              (movido desde la raíz)
    ├── scripts/
    │   └── compilar-release.ps1                    (script maestro portable para compilar ejecutable, AppPayload.zip e instalador)
    ├── releases/                                   (ignorado en .gitignore; contiene los binarios compilados locales)
    │   ├── ejecutable/                             (contenido actual de Ejecutable/)
    │   └── instalador/                             (contenido actual de Instalador/ -> UDES.DisplayControl.Installer.exe)
    └── docs/
        ├── referencias/
        │   └── manual-de-marca-udes.pdf            (renombrado desde Manual de Marca UDES.pdf si existe en la raíz)
        ├── media/                                  (selección limpia de máx. 5–8 capturas/fotos clave del software y pantalla UDES para el README)
        ├── informe-final/                          (carpeta lista para guardar el PDF académico final del proyecto)
        └── bitacora/
            ├── 01-nucleo-y-ejecutable/
            │   ├── pedidos/
            │   ├── informes/
            │   └── sql/
            ├── 02-transiciones-y-miniaturas/
            │   ├── pedidos/
            │   ├── informes/
            │   └── sql/
            ├── 03-identidad-udes-y-produccion/
            │   ├── pedidos/
            │   ├── informes/
            │   └── sql/
            └── 04-preparacion-repositorio/
                ├── pedidos/
                │   └── pedido-4.0-repositorio.md
                └── informes/
                    └── informe-4.0-repositorio.md

### Notas Críticas de Renombrado y Enlaces Internos
1. **Renombrado de Tramos:**
   - Migrar todos los archivos `.md` y `.sql` existentes de:
     - `Tramos\Tramo-1.0-MVP-Ejecutable\` (y `Tramo-1.1-*` si existiera) → `docs/bitacora/01-nucleo-y-ejecutable/`
     - `Tramos\Tramo-2.0-Transiciones-y-Miniaturas\` → `docs/bitacora/02-transiciones-y-miniaturas/`
     - `Tramos\Tramo-3.0-Manual-y-Autoinicio\` → `docs/bitacora/03-identidad-udes-y-produccion/`
     - `Tramos\Tramo-4.0-Preparacion-Repositorio\` → `docs/bitacora/04-preparacion-repositorio/`
   - Normalizar en todos los tramos las subcarpetas exactamente a `pedidos/`, `informes/` y `sql/` en minúscula.
   - Al verificar que no quedó ningún archivo pendiente, eliminar la carpeta vacía `Tramos/`.
2. **Esquema SQL (`database/schema.sql`):**
   - Mover `schema.sql` de la raíz a `database/schema.sql`.
   - Comprobar en todo `src/` si algún archivo `.cs` o `.csproj` busca `schema.sql` por ruta relativa en tiempo de ejecución; si solo se usa SQL embebido en `DatabaseService.cs`, documentarlo en el informe.
3. **Referencia de Manual de Marca (`Extract-BrandAssets.ps1`):**
   - Si existe `Manual de Marca UDES.pdf` en la raíz, moverlo a `docs/referencias/manual-de-marca-udes.pdf` y actualizar cualquier referencia a esa ruta dentro de `src/UDES.DisplayControl/Assets/Extract-BrandAssets.ps1` (o scripts auxiliares) para que nunca quede rota.
4. **Solución `.NET` (`UDES.DisplayControl.sln`):**
   - Crear `UDES.DisplayControl.sln` en la raíz agregando ambos proyectos (`src/UDES.DisplayControl/UDES.DisplayControl.csproj` y `src/UDES.DisplayControl.Installer/UDES.DisplayControl.Installer.csproj`).
5. **Script de Compilación Portable (`scripts/compilar-release.ps1`):**
   - Crear `scripts/compilar-release.ps1` usando rutas relativas a la raíz del repositorio (`$RepoRoot = Split-Path -Parent $PSScriptRoot`, **cero rutas hardcodeadas `C:\Dev\UDES Pantalla`**) que ejecute el pipeline oficial de la v3.8.0:
     1. Detener instancias activas de `UDES.DisplayControl` y `UDES.DisplayControl.Installer`.
     2. Limpiar `releases/ejecutable/`, `releases/instalador/` y `src/UDES.DisplayControl.Installer/AppPayload.zip`.
     3. Publicar `UDES.DisplayControl` en modo autocontenido carpeta completa (`-c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -p:PublishTrimmed=false -p:DebugType=none -p:DebugSymbols=false`) hacia `releases/ejecutable/`.
     4. Verificar que `UIAutomationProvider.dll` exista en `releases/ejecutable/` y comprimir todo el contenido en `src/UDES.DisplayControl.Installer/AppPayload.zip`.
     5. Publicar `UDES.DisplayControl.Installer` en modo archivo único portátil (`-c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true -p:PublishTrimmed=false -p:DebugType=none -p:DebugSymbols=false`) hacia `releases/instalador/`.
     6. Imprimir resumen final con el tamaño del instalador generado y abrir `releases/instalador/` opcionalmente con un parámetro `-OpenFolder`.

---

## 2. Eliminación Segura de Archivos Obsoletos, Duplicados y Basura

Inspeccionar y eliminar únicamente archivos que ya no se utilizan (registrando cada elemento eliminado y su justificación en el informe final):
- Carpetas obsoletas de salida en la raíz (`Ejecutable/` e `Instalador/`) una vez movido su contenido actual limpio a `releases/ejecutable/` y `releases/instalador/`.
- Script antiguo `Instalador_UDES.bat` si todavía existe en la raíz (reemplazado por el instalador nativo WPF `UDES.DisplayControl.Installer`).
- Bases de datos de prueba, respaldos temporales o archivos multimedia de prueba que hayan quedado sueltos dentro del repositorio (`udes_pantalla.db`, `playlist_config.json`, `error_log.txt`, carpetas `Media/` de pruebas dentro del repo; recordar que la app real usa `%LocalAppData%\UDES Display Control\`).
- Archivos de depuración sueltos (`*.pdb`), temporales de sistema (`Thumbs.db`, `.DS_Store`, `desktop.ini`, `*.log`, `*.bak`, `*.tmp`) y carpetas vacías residuales.
- Videos pesados crudos (`.mp4`, `.mov`, `.avi`) o capturas repetidas/borrosas dentro del repositorio si existieran, conservando en `docs/media/` únicamente un conjunto limpio de imágenes representativas renombradas en `kebab-case` (si existen en disco).
- **NO eliminar ni alterar** `%LocalAppData%\UDES Display Control\` (datos locales del usuario fuera del repo) ni los activos oficiales dentro de `src/UDES.DisplayControl/Assets/`.

---

## 3. Archivos Esenciales a Crear en la Raíz del Repositorio

### A. `.gitignore`
Crear un `.gitignore` completo y estricto para proyectos C# / .NET 8 / WPF en Windows, asegurando que jamás se suban binarios pesados (> 100 MB) ni datos locales a GitHub:
- Compilación .NET / Visual Studio: `bin/`, `obj/`, `.vs/`, `*.user`, `*.suo`, `*.userosscache`, `*.sln.docstates`, `*.pdb`, `*.nupkg`, `TestResults/`
- Releases y empaquetados pesados locales: `releases/`, `Ejecutable/`, `Instalador/`, `src/UDES.DisplayControl.Installer/AppPayload.zip`, `*.exe`, `*.zip` (excepto si hubiera excepciones explícitas, pero manteniendo `AppPayload.zip` y `releases/` estrictamente ignorados)
- Datos locales de pruebas y multimedia: `*.db`, `*.db-shm`, `*.db-wal`, `playlist_config.json`, `error_log.txt`, `Media/`
- Videos pesados accidentales: `*.mp4`, `*.mov`, `*.avi`, `*.mkv`
- Sistema operativo / IDE: `.DS_Store`, `Thumbs.db`, `desktop.ini`, `*.log`, `*.tmp`, `*.bak`, `.vscode/`

### B. `LICENSE`
Crear licencia **MIT** (año `2026`, titular: `Andrés Felipe Castilla Caselles`).

### C. `README.md` Profesional (Listo para GitHub)
Redactar un `README.md` en español, claro, técnico, sobrio y 100 % fiel a los archivos finales reales del repositorio (sin emojis excesivos ni datos inventados). Debe incluir:
1. **Título, Badges y Descripción:**
   - Título: `UDES Display Control — Sistema de Gestión y Transmisión Continua para Pantalla LED Institucional`
   - Badges (`C#`, `.NET 8`, `WPF`, `SQLite 3`, `Win32 API`, `Windows 10/11`, `v3.8.0`, `License MIT`).
   - Descripción ejecutiva explicando cómo reemplaza al software heredado *LEDStudio V12.60* para la pantalla gigante de la **Universidad de Santander (UDES)**, eliminando el doble guardado, los fallos del modo pausa y la complejidad operativa.
   - Si existen capturas en `docs/media/`, incrustar las principales con rutas relativas válidas.
2. **Características Principales (Versión 3.8.0):**
   - **Arquitectura de Doble Ventana Desacoplada:** `MainWindow` (panel administrativo ultracompacto adaptable a `1024×768`) + `DisplayWindow` (lienzo negro puro `#000000` sin bordes para captura por *Sending Card*).
   - **Calibración UDES Inmutable con Desbloqueo Seguro:** Valores calibrados en campo (`Pantalla 1`, `X:0, Y:250`, `321×241 px` físicos con precisión DPI) bloqueados por defecto contra edición y arrastre accidental, con casilla de desbloqueo opcional para mantenimiento o migración a Pantalla 2 Extendida (`Windows + P`).
   - **Gestión Multimedia Completa y Productividad:** Soporte `.jpg`, `.jpeg`, `.png`, `.gif` animados y `.mp4`; copia automática en `%LocalAppData%\UDES Display Control\Media\` con política de retención configurable; guardado instantáneo sin botón de guardar (SQLite + JSON); selección masiva con casillas; inserción debajo del ítem seleccionado; `Drag & Drop` con auto-scroll suave; recorte/zoom por ítem y catálogo de transiciones corporativas.
   - **Transmisión Externa en Vivo (60 FPS) y Pantalla Dividida (`50/50`):** Captura directa de programas/navegadores vía Win32 (`PrintWindow` / `PW_RENDERFULLCONTENT`) en pantalla completa o dividida (dos programas simultáneos o programa + carrusel UDES), con **Accesos Guardados** y botón **"Ocultar Ventana"** (desplazamiento fuera de pantalla sin minimizar para evitar congelamiento de navegadores).
   - **Operación Autónoma 24/7 y Compatibilidad Windows 10 / RustDesk:** Prevención de suspensión (`SetThreadExecutionState`), bandeja del sistema con instancia única (`Mutex` + `EventWaitHandle`), autoinicio con Windows, registro automático en `error_log.txt`, **Modo Compatibilidad Gráfica (`SoftwareOnly`)** y **Manual de Uso tipo libro** integrado.
   - **Instalador Portátil Autocontenido (`AppPayload.zip`):** Un único `.exe` instalador que extrae todas las bibliotecas reales (incluida `UIAutomationProvider.dll`) evitando fallos de extracción temporal en `%TEMP%\.net\`.
3. **Arquitectura y Stack Tecnológico:** Tabla limpia con Frontend (`XAML / WPF`), Backend (`C# .NET 8`), Persistencia (`SQLite 3 + JSON`), Integración SO (`Win32 P/Invoke: user32.dll, gdi32.dll, kernel32.dll`) y Empaquetado (`UDES.DisplayControl.Installer` con `ZipFile`).
4. **Estructura del Repositorio:** Árbol visual actualizado coincidiendo 100 % con los nombres finales reales.
5. **Instalación y Compilación desde Código Fuente:**
   - Requisitos: Windows 10/11 (x64) y **.NET 8.0 SDK**.
   - Cómo abrir la solución (`UDES.DisplayControl.sln`) o compilar todo el instalador con un solo comando: `.\scripts\compilar-release.ps1`.
   - Nota explicando que el instalador compilado (`UDES.DisplayControl.Installer.exe`, ~233 MB) se distribuye a través de **GitHub Releases (`v3.8.0`)** y no en el historial de Git para respetar los límites de tamaño del repositorio.
6. **Operación Rápida y Calibración de Pantalla LED:**
   - Explicación breve de la calibración protegida (`X:0, Y:250 — 321×241`), el modo Extendido (`Windows + P`) y cómo activar el Modo Compatibilidad Gráfica si un equipo Windows 10 con RustDesk muestra pantalla negra.
7. **Historial de Versiones (Bitácora):** Resumen conciso de la evolución por tramos enlazando a `docs/bitacora/` y `database/schema.sql`.
8. **Autoría, Créditos Académicos y Licencia:**
   - **Autor:** Andrés Felipe Castilla Caselles (`01251151011`)
   - **Programa:** Ingeniería en Ciencias de la Computación e Inteligencia Artificial
   - **Institución:** Universidad de Santander (UDES) — `CC-Q`
   - **Licencia:** MIT.

---

## 4. Auditoría Final de Integridad, Compilación y Límites de GitHub
Antes de cerrar, ejecutar mediante terminal (sin hacer `git push`):
1. **Verificación de compilación tras reorganizar:** Ejecutar `dotnet build "UDES.DisplayControl.sln" -c Release` (o sobre `src/UDES.DisplayControl/UDES.DisplayControl.csproj` si `AppPayload.zip` se genera con el script) para confirmar **0 errores** de compilación tras mover carpetas y crear la solución. Verificar también la sintaxis de `scripts/compilar-release.ps1`.
2. **Verificación de tamaños de archivo para GitHub:** Listar cualquier archivo que NO esté ignorado por `.gitignore` y pese más de **40 MB** (advirtiendo si algún archivo como `docs/referencias/manual-de-marca-udes.pdf`, `AppPayload.zip` o cualquier recurso supera los límites de 50 MB / 100 MB de GitHub).
3. **Verificación de referencias rotas:** Comprobar que todos los enlaces locales en `README.md`, `UDES.DisplayControl.sln`, `scripts/compilar-release.ps1`, `Extract-BrandAssets.ps1` y ambos `.csproj` apunten a rutas que existan realmente en disco.
4. **Informe Final (`docs/bitacora/04-preparacion-repositorio/informes/informe-4.0-repositorio.md`):**
   - Árbol final real de carpetas.
   - Tabla completa de archivos/carpetas renombrados y movidos.
   - Lista de archivos eliminados y justificación.
   - Resultado de la auditoría de tamaños (> 40 MB), prueba de compilación y verificación de rutas del script y `README.md`.