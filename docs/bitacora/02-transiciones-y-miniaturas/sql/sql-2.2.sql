-- ============================================================================
-- PROYECTO: UDES Display Control (Reemplazo de LEDStudio V12.60)
-- MOTOR: SQLite 3 (udes_pantalla.db)
-- ARCHIVO: C:\Dev\UDES Pantalla\Tramos\Tramo-2.0-Transiciones-y-Miniaturas\sql\sql-2.2.sql
-- DESCRIPCIÓN: Migración incremental Pedido 2.2 (Soporte GIF, encuadre de pausa, escudo de transición personalizada y recorte/zoom por ítem)
-- ============================================================================

ALTER TABLE screen_config ADD COLUMN pause_stretch_mode TEXT NOT NULL DEFAULT 'Uniform';
ALTER TABLE screen_config ADD COLUMN custom_transition_logo_path TEXT DEFAULT '';

ALTER TABLE media_items ADD COLUMN crop_zoom REAL NOT NULL DEFAULT 1.0;
ALTER TABLE media_items ADD COLUMN crop_offset_x REAL NOT NULL DEFAULT 0.0;
ALTER TABLE media_items ADD COLUMN crop_offset_y REAL NOT NULL DEFAULT 0.0;
