-- ============================================================================
-- PROYECTO: UDES Display Control (Reemplazo de LEDStudio V12.60)
-- MOTOR: SQLite 3 (udes_pantalla.db)
-- ARCHIVO: C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.1.sql
-- DESCRIPCIÓN: Migración incremental Tramo 3.1 (Tabla de accesos guardados)
-- ============================================================================

CREATE TABLE IF NOT EXISTS saved_shortcuts (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    display_name TEXT NOT NULL,
    browser_or_app TEXT NOT NULL,
    executable_path TEXT DEFAULT '',
    target_url TEXT DEFAULT '',
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
);
