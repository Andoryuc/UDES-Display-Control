-- ============================================================================
-- PROYECTO: UDES Display Control (Reemplazo de LEDStudio V12.60)
-- TRAMO: 2.0 - Transiciones, Miniaturas Visuales, Telemetría y Copia Local
-- ARCHIVO: C:\Dev\UDES Pantalla\Tramos\Tramo-2.0-Transiciones-y-Miniaturas\sql\sql-2.0.sql
-- DESCRIPCIÓN: Migración diferencial incremental para el Tramo 2.0
-- ============================================================================

-- Nuevas columnas en screen_config:
-- 1. default_stretch_mode: Ajuste de proporción por defecto en el lienzo 640x480
ALTER TABLE screen_config
ADD COLUMN default_stretch_mode TEXT NOT NULL DEFAULT 'Fill';

-- 2. auto_copy_media: Copia automática de seguridad en carpeta local Media\
ALTER TABLE screen_config
ADD COLUMN auto_copy_media INTEGER NOT NULL DEFAULT 1;

-- Nueva columna en media_items:
-- 3. stretch_mode: Encuadre individual por archivo ('Fill', 'Uniform' o 'UniformToFill')
ALTER TABLE media_items
ADD COLUMN stretch_mode TEXT NOT NULL DEFAULT 'Fill';
