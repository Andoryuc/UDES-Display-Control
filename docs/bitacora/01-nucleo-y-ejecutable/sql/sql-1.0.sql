-- ============================================================================
-- PROYECTO: UDES Display Control (Reemplazo de LEDStudio V12.60)
-- TRAMO: 1.0 - MVP Funcional, Arquitectura Doble Ventana y Ejecutable (.EXE)
-- ARCHIVO: sql-1.0.sql
-- DESCRIPCIÓN: Esquema inicial aplicado en udes_pantalla.db basado en schema.sql
--              más registro semilla de configuración inicial (640x480 en X=0, Y=0)
--              e índices sugeridos para ordenamiento rápido de la lista.
-- ============================================================================

CREATE TABLE IF NOT EXISTS screen_config (
    id INTEGER PRIMARY KEY CHECK (id = 1),
    start_x INTEGER NOT NULL DEFAULT 0,
    start_y INTEGER NOT NULL DEFAULT 0,
    width INTEGER NOT NULL DEFAULT 640,
    height INTEGER NOT NULL DEFAULT 480,
    is_paused INTEGER NOT NULL DEFAULT 0,
    pause_image_path TEXT DEFAULT '',
    transition_speed_ms INTEGER NOT NULL DEFAULT 800,
    mute_videos INTEGER NOT NULL DEFAULT 1,
    updated_at DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS media_items (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    file_name TEXT NOT NULL,
    file_path TEXT NOT NULL,
    media_type TEXT NOT NULL CHECK (media_type IN ('IMAGE', 'VIDEO')),
    display_order INTEGER NOT NULL,
    duration_seconds INTEGER NOT NULL DEFAULT 200,
    transition_type TEXT NOT NULL DEFAULT 'Aleatoria',
    is_active INTEGER NOT NULL DEFAULT 1,
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- Registro inicial garantizado para la tarjeta enviadora LED (X=0, Y=0, 640x480)
INSERT OR IGNORE INTO screen_config (
    id, start_x, start_y, width, height, is_paused, pause_image_path, transition_speed_ms, mute_videos
) VALUES (
    1, 0, 0, 640, 480, 0, '', 800, 1
);

-- Índice recomendado para optimizar la lectura ordenada del carrusel activo
CREATE INDEX IF NOT EXISTS idx_media_items_active_order
ON media_items (is_active, display_order);
