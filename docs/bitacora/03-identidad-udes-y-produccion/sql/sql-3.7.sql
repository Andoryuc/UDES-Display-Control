-- Migración incremental Tramo 3.7: Retención de archivos Media y modo compacto automático al transmitir
ALTER TABLE screen_config ADD COLUMN media_retention_days INTEGER NOT NULL DEFAULT 0;
ALTER TABLE screen_config ADD COLUMN auto_compact_on_play INTEGER NOT NULL DEFAULT 0;
