-- ============================================================================
-- PROYECTO: UDES Display Control (Reemplazo de LEDStudio V12.60)
-- MOTOR: SQLite 3 (udes_pantalla.db)
-- ARCHIVO: database/schema.sql (ESQUEMA MAESTRO CONSOLIDADO - TRAMO 3.8)
-- ============================================================================

CREATE TABLE IF NOT EXISTS screen_config (
    id INTEGER PRIMARY KEY CHECK (id = 1),
    start_x INTEGER NOT NULL DEFAULT 0,
    start_y INTEGER NOT NULL DEFAULT 250,
    width INTEGER NOT NULL DEFAULT 321,
    height INTEGER NOT NULL DEFAULT 241,
    is_paused INTEGER NOT NULL DEFAULT 0,
    pause_image_path TEXT DEFAULT '',
    pause_stretch_mode TEXT NOT NULL DEFAULT 'Uniform',
    custom_transition_logo_path TEXT DEFAULT '',
    transition_speed_ms INTEGER NOT NULL DEFAULT 800,
    mute_videos INTEGER NOT NULL DEFAULT 1,
    default_stretch_mode TEXT NOT NULL DEFAULT 'Fill',
    auto_copy_media INTEGER NOT NULL DEFAULT 1,
    default_duration_seconds INTEGER NOT NULL DEFAULT 200,
    start_display_hidden INTEGER NOT NULL DEFAULT 1,
    last_played_index INTEGER NOT NULL DEFAULT 0,
    layout_mode TEXT NOT NULL DEFAULT 'Full',
    last_captured_process TEXT DEFAULT '',
    last_captured_title TEXT DEFAULT '',
    media_retention_days INTEGER NOT NULL DEFAULT 0,
    auto_compact_on_play INTEGER NOT NULL DEFAULT 0,
    software_render_mode INTEGER NOT NULL DEFAULT 0,
    lock_screen_area INTEGER NOT NULL DEFAULT 1,
    updated_at DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS media_items (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    file_name TEXT NOT NULL,
    file_path TEXT NOT NULL,
    media_type TEXT NOT NULL CHECK (media_type IN ('IMAGE', 'VIDEO', 'GIF')),
    display_order INTEGER NOT NULL,
    duration_seconds INTEGER NOT NULL DEFAULT 200,
    transition_type TEXT NOT NULL DEFAULT 'Aleatoria',
    stretch_mode TEXT NOT NULL DEFAULT 'Fill',
    crop_zoom REAL NOT NULL DEFAULT 1.0,
    crop_offset_x REAL NOT NULL DEFAULT 0.0,
    crop_offset_y REAL NOT NULL DEFAULT 0.0,
    screen_zone INTEGER NOT NULL DEFAULT 1,
    is_active INTEGER NOT NULL DEFAULT 1,
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS saved_shortcuts (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    display_name TEXT NOT NULL,
    browser_or_app TEXT NOT NULL,
    executable_path TEXT DEFAULT '',
    target_url TEXT DEFAULT '',
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- Registro inicial garantizado con la calibración oficial UDES (Pantalla 1, X=0, Y=250, 321x241, área bloqueada)
INSERT OR IGNORE INTO screen_config (
    id, start_x, start_y, width, height, is_paused, pause_image_path, pause_stretch_mode, custom_transition_logo_path, transition_speed_ms, mute_videos, default_stretch_mode, auto_copy_media, default_duration_seconds, start_display_hidden, last_played_index, layout_mode, last_captured_process, last_captured_title, media_retention_days, auto_compact_on_play, software_render_mode, lock_screen_area
) VALUES (
    1, 0, 250, 321, 241, 0, '', 'Uniform', '', 800, 1, 'Fill', 1, 200, 1, 0, 'Full', '', '', 0, 0, 0, 1
);

-- Índice para optimizar la lectura ordenada del carrusel activo
CREATE INDEX IF NOT EXISTS idx_media_items_active_order
ON media_items (is_active, display_order);
