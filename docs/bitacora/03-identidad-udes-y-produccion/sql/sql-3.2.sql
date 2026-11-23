-- ============================================================================
-- PROYECTO: UDES Display Control (Reemplazo de LEDStudio V12.60)
-- MOTOR: SQLite 3 (udes_pantalla.db)
-- ARCHIVO: C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.2.sql
-- DESCRIPCIÓN: Consolidación Tramo 3.2 (Accesos guardados e índice de orden)
-- ============================================================================

CREATE TABLE IF NOT EXISTS saved_shortcuts (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    display_name TEXT NOT NULL,
    browser_or_app TEXT NOT NULL,
    executable_path TEXT DEFAULT '',
    target_url TEXT DEFAULT '',
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_media_items_active_order
ON media_items (is_active, display_order);
