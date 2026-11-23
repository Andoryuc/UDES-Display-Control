-- Migración incremental Tramo 3.8: Modo compatibilidad gráfica (Windows 10 / RustDesk) y protección inmutable del área de pantalla calibrada UDES
ALTER TABLE screen_config ADD COLUMN software_render_mode INTEGER NOT NULL DEFAULT 0;
ALTER TABLE screen_config ADD COLUMN lock_screen_area INTEGER NOT NULL DEFAULT 1;
