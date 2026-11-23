-- ============================================================================
-- PROYECTO: UDES Display Control (Reemplazo de LEDStudio V12.60)
-- MOTOR: SQLite 3 (udes_pantalla.db)
-- ARCHIVO: C:\Dev\UDES Pantalla\Tramos\Tramo-3.0-Manual-y-Autoinicio\sql\sql-3.0.sql
-- DESCRIPCIÓN: Migración incremental Tramo 3.0
-- ============================================================================

ALTER TABLE screen_config ADD COLUMN last_played_index INTEGER NOT NULL DEFAULT 0;
ALTER TABLE screen_config ADD COLUMN layout_mode TEXT NOT NULL DEFAULT 'Full';
ALTER TABLE screen_config ADD COLUMN last_captured_process TEXT DEFAULT '';
ALTER TABLE screen_config ADD COLUMN last_captured_title TEXT DEFAULT '';
ALTER TABLE media_items ADD COLUMN screen_zone INTEGER NOT NULL DEFAULT 1;
