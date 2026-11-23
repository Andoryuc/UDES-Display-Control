-- ============================================================================
-- PROYECTO: UDES Display Control (Reemplazo de LEDStudio V12.60)
-- MOTOR: SQLite 3 (udes_pantalla.db)
-- ARCHIVO: C:\Dev\UDES Pantalla\Tramos\Tramo-2.0-Transiciones-y-Miniaturas\sql\sql-2.1.sql
-- DESCRIPCIÓN: Migración incremental Pedido 2.1 (Tiempo global por defecto y ventana LED oculta al inicio)
-- ============================================================================

ALTER TABLE screen_config ADD COLUMN default_duration_seconds INTEGER NOT NULL DEFAULT 200;
ALTER TABLE screen_config ADD COLUMN start_display_hidden INTEGER NOT NULL DEFAULT 1;
