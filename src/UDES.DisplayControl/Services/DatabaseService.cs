using System.IO;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using UDES.DisplayControl.Models;

namespace UDES.DisplayControl.Services;

public class DatabaseService
{
    private readonly string _dbPath;
    private readonly string _jsonMirrorPath;
    private readonly string _connectionString;

    public DatabaseService()
    {
        AppPaths.EnsureDirectories();
        _dbPath = AppPaths.DatabasePath;
        _jsonMirrorPath = AppPaths.JsonMirrorPath;
        _connectionString = $"Data Source={_dbPath}";

        InitializeDatabase();
    }

    public string DatabasePath => _dbPath;
    public string JsonMirrorPath => _jsonMirrorPath;

    private void InitializeDatabase()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        string schemaSql = ResolveSchemaSql();
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = schemaSql;
            cmd.ExecuteNonQuery();
        }

        // Migración incremental segura (Tramos 2.0, 2.1, 2.2, 3.0, 3.7 y 3.8) para bases de datos existentes
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN default_stretch_mode TEXT NOT NULL DEFAULT 'Fill';");
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN auto_copy_media INTEGER NOT NULL DEFAULT 1;");
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN default_duration_seconds INTEGER NOT NULL DEFAULT 200;");
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN start_display_hidden INTEGER NOT NULL DEFAULT 1;");
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN pause_stretch_mode TEXT NOT NULL DEFAULT 'Uniform';");
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN custom_transition_logo_path TEXT DEFAULT '';");
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN last_played_index INTEGER NOT NULL DEFAULT 0;");
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN layout_mode TEXT NOT NULL DEFAULT 'Full';");
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN last_captured_process TEXT DEFAULT '';");
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN last_captured_title TEXT DEFAULT '';");
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN media_retention_days INTEGER NOT NULL DEFAULT 0;");
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN auto_compact_on_play INTEGER NOT NULL DEFAULT 0;");
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN software_render_mode INTEGER NOT NULL DEFAULT 0;");
        ExecuteSafeAlter(connection, "ALTER TABLE screen_config ADD COLUMN lock_screen_area INTEGER NOT NULL DEFAULT 1;");

        ExecuteSafeAlter(connection, "ALTER TABLE media_items ADD COLUMN stretch_mode TEXT NOT NULL DEFAULT 'Fill';");
        ExecuteSafeAlter(connection, "ALTER TABLE media_items ADD COLUMN crop_zoom REAL NOT NULL DEFAULT 1.0;");
        ExecuteSafeAlter(connection, "ALTER TABLE media_items ADD COLUMN crop_offset_x REAL NOT NULL DEFAULT 0.0;");
        ExecuteSafeAlter(connection, "ALTER TABLE media_items ADD COLUMN crop_offset_y REAL NOT NULL DEFAULT 0.0;");
        ExecuteSafeAlter(connection, "ALTER TABLE media_items ADD COLUMN screen_zone INTEGER NOT NULL DEFAULT 1;");

        using (var shortcutsCmd = connection.CreateCommand())
        {
            shortcutsCmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS saved_shortcuts (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    display_name TEXT NOT NULL,
                    browser_or_app TEXT NOT NULL,
                    executable_path TEXT DEFAULT '',
                    target_url TEXT DEFAULT '',
                    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
                );";
            shortcutsCmd.ExecuteNonQuery();
        }

        using (var seedCmd = connection.CreateCommand())
        {
            seedCmd.CommandText = @"
                INSERT OR IGNORE INTO screen_config (
                    id, start_x, start_y, width, height, is_paused, pause_image_path, pause_stretch_mode,
                    custom_transition_logo_path, transition_speed_ms, mute_videos, default_stretch_mode,
                    auto_copy_media, default_duration_seconds, start_display_hidden,
                    last_played_index, layout_mode, last_captured_process, last_captured_title,
                    media_retention_days, auto_compact_on_play, software_render_mode, lock_screen_area
                ) VALUES (
                    1, 0, 250, 321, 241, 0, '', 'Uniform',
                    '', 800, 1, 'Fill',
                    1, 200, 1,
                    0, 'Full', '', '',
                    0, 0, 0, 1
                );";
            seedCmd.ExecuteNonQuery();
        }

        SyncJsonMirror(connection);
    }

    private static void ExecuteSafeAlter(SqliteConnection connection, string alterSql)
    {
        try
        {
            using var alterCmd = connection.CreateCommand();
            alterCmd.CommandText = alterSql;
            alterCmd.ExecuteNonQuery();
        }
        catch
        {
            // La columna ya existe en la tabla; continuar sin error.
        }
    }

    private static string ResolveSchemaSql()
    {
        const string embeddedSchema = @"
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

CREATE INDEX IF NOT EXISTS idx_media_items_active_order
ON media_items (is_active, display_order);

CREATE TABLE IF NOT EXISTS saved_shortcuts (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    display_name TEXT NOT NULL,
    browser_or_app TEXT NOT NULL,
    executable_path TEXT DEFAULT '',
    target_url TEXT DEFAULT '',
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
);";

        return embeddedSchema;
    }

    public ScreenConfig GetScreenConfig() => LoadScreenConfig();

    public ScreenConfig LoadScreenConfig()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return ReadScreenConfigInternal(connection);
    }

    public void SaveScreenConfig(ScreenConfig config)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            UPDATE screen_config
            SET start_x = $startX,
                start_y = $startY,
                width = $width,
                height = $height,
                is_paused = $isPaused,
                pause_image_path = $pauseImagePath,
                pause_stretch_mode = $pauseStretchMode,
                custom_transition_logo_path = $customTransitionLogoPath,
                transition_speed_ms = $transitionSpeedMs,
                mute_videos = $muteVideos,
                default_stretch_mode = $defaultStretchMode,
                auto_copy_media = $autoCopyMedia,
                default_duration_seconds = $defaultDurationSeconds,
                start_display_hidden = $startDisplayHidden,
                last_played_index = $lastPlayedIndex,
                layout_mode = $layoutMode,
                last_captured_process = $lastCapturedProcess,
                last_captured_title = $lastCapturedTitle,
                media_retention_days = $mediaRetentionDays,
                auto_compact_on_play = $autoCompactOnPlay,
                software_render_mode = $softwareRenderMode,
                lock_screen_area = $lockScreenArea,
                updated_at = CURRENT_TIMESTAMP
            WHERE id = 1;";

        cmd.Parameters.AddWithValue("$startX", config.StartX);
        cmd.Parameters.AddWithValue("$startY", config.StartY);
        cmd.Parameters.AddWithValue("$width", config.Width);
        cmd.Parameters.AddWithValue("$height", config.Height);
        cmd.Parameters.AddWithValue("$isPaused", config.IsPaused ? 1 : 0);
        cmd.Parameters.AddWithValue("$pauseImagePath", config.PauseImagePath ?? string.Empty);
        cmd.Parameters.AddWithValue("$pauseStretchMode", string.IsNullOrWhiteSpace(config.PauseStretchMode) ? "Uniform" : config.PauseStretchMode);
        cmd.Parameters.AddWithValue("$customTransitionLogoPath", config.CustomTransitionLogoPath ?? string.Empty);
        cmd.Parameters.AddWithValue("$transitionSpeedMs", config.TransitionSpeedMs);
        cmd.Parameters.AddWithValue("$muteVideos", config.MuteVideos ? 1 : 0);
        cmd.Parameters.AddWithValue("$defaultStretchMode", string.IsNullOrWhiteSpace(config.DefaultStretchMode) ? "Fill" : config.DefaultStretchMode);
        cmd.Parameters.AddWithValue("$autoCopyMedia", config.AutoCopyMedia ? 1 : 0);
        cmd.Parameters.AddWithValue("$defaultDurationSeconds", config.DefaultDurationSeconds < 1 ? 200 : config.DefaultDurationSeconds);
        cmd.Parameters.AddWithValue("$startDisplayHidden", config.StartDisplayHidden ? 1 : 0);
        cmd.Parameters.AddWithValue("$lastPlayedIndex", Math.Max(0, config.LastPlayedIndex));
        cmd.Parameters.AddWithValue("$layoutMode", NormalizeLayoutMode(config.LayoutMode));
        cmd.Parameters.AddWithValue("$lastCapturedProcess", config.LastCapturedProcess ?? string.Empty);
        cmd.Parameters.AddWithValue("$lastCapturedTitle", config.LastCapturedTitle ?? string.Empty);
        cmd.Parameters.AddWithValue("$mediaRetentionDays", NormalizeRetentionDays(config.MediaRetentionDays));
        cmd.Parameters.AddWithValue("$autoCompactOnPlay", config.AutoCompactOnPlay ? 1 : 0);
        cmd.Parameters.AddWithValue("$softwareRenderMode", config.SoftwareRenderMode ? 1 : 0);
        cmd.Parameters.AddWithValue("$lockScreenArea", config.LockScreenArea ? 1 : 0);
        cmd.ExecuteNonQuery();

        SyncJsonMirror(connection);
    }

    public void SaveLastPlayedIndex(int index)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            UPDATE screen_config
            SET last_played_index = $lastPlayedIndex,
                updated_at = CURRENT_TIMESTAMP
            WHERE id = 1;";
        cmd.Parameters.AddWithValue("$lastPlayedIndex", Math.Max(0, index));
        cmd.ExecuteNonQuery();

        SyncJsonMirror(connection);
    }

    public List<MediaItem> GetMediaItems() => LoadPlaylist();

    public List<MediaItem> LoadPlaylist()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return ReadMediaItemsInternal(connection);
    }

    public MediaItem AddMediaItem(string filePath, string defaultStretchMode = "Fill", int defaultDurationSeconds = 200, int screenZone = 1)
    {
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        var mediaType = ext == ".mp4" ? "VIDEO" : (ext == ".gif" ? "GIF" : "IMAGE");
        var fileName = Path.GetFileName(filePath);
        var stretch = string.IsNullOrWhiteSpace(defaultStretchMode) ? "Fill" : defaultStretchMode;
        int duration = defaultDurationSeconds < 1 ? 200 : defaultDurationSeconds;
        int zone = screenZone == 2 ? 2 : 1;

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        int nextOrder = 1;
        using (var maxCmd = connection.CreateCommand())
        {
            maxCmd.CommandText = "SELECT IFNULL(MAX(display_order), 0) + 1 FROM media_items WHERE is_active = 1;";
            var result = maxCmd.ExecuteScalar();
            if (result != null && int.TryParse(result.ToString(), out int parsed))
            {
                nextOrder = parsed;
            }
        }

        var item = new MediaItem
        {
            FileName = fileName,
            FilePath = filePath,
            MediaType = mediaType,
            DisplayOrder = nextOrder,
            DurationSeconds = duration,
            TransitionType = "Aleatoria",
            StretchMode = stretch,
            CropZoom = 1.0,
            CropOffsetX = 0.0,
            CropOffsetY = 0.0,
            ScreenZone = zone,
            IsActive = true
        };

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = @"
                INSERT INTO media_items (file_name, file_path, media_type, display_order, duration_seconds, transition_type, stretch_mode, crop_zoom, crop_offset_x, crop_offset_y, screen_zone, is_active)
                VALUES ($fileName, $filePath, $mediaType, $displayOrder, $durationSeconds, $transitionType, $stretchMode, $cropZoom, $cropOffsetX, $cropOffsetY, $screenZone, 1);
                SELECT last_insert_rowid();";

            cmd.Parameters.AddWithValue("$fileName", item.FileName);
            cmd.Parameters.AddWithValue("$filePath", item.FilePath);
            cmd.Parameters.AddWithValue("$mediaType", item.MediaType);
            cmd.Parameters.AddWithValue("$displayOrder", item.DisplayOrder);
            cmd.Parameters.AddWithValue("$durationSeconds", item.DurationSeconds);
            cmd.Parameters.AddWithValue("$transitionType", item.TransitionType);
            cmd.Parameters.AddWithValue("$stretchMode", item.StretchMode);
            cmd.Parameters.AddWithValue("$cropZoom", item.CropZoom);
            cmd.Parameters.AddWithValue("$cropOffsetX", item.CropOffsetX);
            cmd.Parameters.AddWithValue("$cropOffsetY", item.CropOffsetY);
            cmd.Parameters.AddWithValue("$screenZone", item.ScreenZone);

            var idObj = cmd.ExecuteScalar();
            item.Id = Convert.ToInt32(idObj);
        }

        SyncJsonMirror(connection);
        return item;
    }

    public void UpdateMediaItem(MediaItem item)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            UPDATE media_items
            SET file_name = $fileName,
                file_path = $filePath,
                display_order = $displayOrder,
                duration_seconds = $durationSeconds,
                transition_type = $transitionType,
                stretch_mode = $stretchMode,
                crop_zoom = $cropZoom,
                crop_offset_x = $cropOffsetX,
                crop_offset_y = $cropOffsetY,
                screen_zone = $screenZone,
                is_active = $isActive
            WHERE id = $id;";

        cmd.Parameters.AddWithValue("$fileName", item.FileName);
        cmd.Parameters.AddWithValue("$filePath", item.FilePath);
        cmd.Parameters.AddWithValue("$displayOrder", item.DisplayOrder);
        cmd.Parameters.AddWithValue("$durationSeconds", item.DurationSeconds);
        cmd.Parameters.AddWithValue("$transitionType", NormalizeTransitionType(item.TransitionType));
        cmd.Parameters.AddWithValue("$stretchMode", string.IsNullOrWhiteSpace(item.StretchMode) ? "Fill" : item.StretchMode);
        cmd.Parameters.AddWithValue("$cropZoom", item.CropZoom);
        cmd.Parameters.AddWithValue("$cropOffsetX", item.CropOffsetX);
        cmd.Parameters.AddWithValue("$cropOffsetY", item.CropOffsetY);
        cmd.Parameters.AddWithValue("$screenZone", item.ScreenZone == 2 ? 2 : 1);
        cmd.Parameters.AddWithValue("$isActive", item.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", item.Id);
        cmd.ExecuteNonQuery();

        SyncJsonMirror(connection);
    }

    public void DeleteMediaItem(int id)
    {
        DeleteMediaItems(new[] { id });
    }

    public void DeleteMediaItems(IEnumerable<int> ids)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0)
        {
            return;
        }

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        foreach (int id in idList)
        {
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = "DELETE FROM media_items WHERE id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.ExecuteNonQuery();
        }

        var remaining = ReadMediaItemsInternal(connection);
        for (int i = 0; i < remaining.Count; i++)
        {
            remaining[i].DisplayOrder = i + 1;
            using var updateCmd = connection.CreateCommand();
            updateCmd.Transaction = transaction;
            updateCmd.CommandText = "UPDATE media_items SET display_order = $order WHERE id = $id;";
            updateCmd.Parameters.AddWithValue("$order", remaining[i].DisplayOrder);
            updateCmd.Parameters.AddWithValue("$id", remaining[i].Id);
            updateCmd.ExecuteNonQuery();
        }

        transaction.Commit();
        SyncJsonMirror(connection);
    }

    public void SaveAllOrder(IEnumerable<MediaItem> orderedItems) => SavePlaylist(orderedItems);

    public void SavePlaylist(IEnumerable<MediaItem> orderedItems)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        int order = 1;
        foreach (var item in orderedItems)
        {
            item.DisplayOrder = order++;
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"
                UPDATE media_items
                SET display_order = $order,
                    duration_seconds = $durationSeconds,
                    transition_type = $transitionType,
                    stretch_mode = $stretchMode,
                    crop_zoom = $cropZoom,
                    crop_offset_x = $cropOffsetX,
                    crop_offset_y = $cropOffsetY,
                    screen_zone = $screenZone,
                    is_active = $isActive
                WHERE id = $id;";
            cmd.Parameters.AddWithValue("$order", item.DisplayOrder);
            cmd.Parameters.AddWithValue("$durationSeconds", item.DurationSeconds);
            cmd.Parameters.AddWithValue("$transitionType", NormalizeTransitionType(item.TransitionType));
            cmd.Parameters.AddWithValue("$stretchMode", string.IsNullOrWhiteSpace(item.StretchMode) ? "Fill" : item.StretchMode);
            cmd.Parameters.AddWithValue("$cropZoom", item.CropZoom);
            cmd.Parameters.AddWithValue("$cropOffsetX", item.CropOffsetX);
            cmd.Parameters.AddWithValue("$cropOffsetY", item.CropOffsetY);
            cmd.Parameters.AddWithValue("$screenZone", item.ScreenZone == 2 ? 2 : 1);
            cmd.Parameters.AddWithValue("$isActive", item.IsActive ? 1 : 0);
            cmd.Parameters.AddWithValue("$id", item.Id);
            cmd.ExecuteNonQuery();
        }

        transaction.Commit();
        SyncJsonMirror(connection);
    }

    public List<SavedShortcut> GetSavedShortcuts() => LoadSavedShortcuts();

    public List<SavedShortcut> LoadSavedShortcuts()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return ReadSavedShortcutsInternal(connection);
    }

    public SavedShortcut AddSavedShortcut(SavedShortcut shortcut)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = @"
                INSERT INTO saved_shortcuts (display_name, browser_or_app, executable_path, target_url)
                VALUES ($displayName, $browserOrApp, $executablePath, $targetUrl);
                SELECT last_insert_rowid();";

            cmd.Parameters.AddWithValue("$displayName", shortcut.DisplayName.Trim());
            cmd.Parameters.AddWithValue("$browserOrApp", shortcut.BrowserOrApp.Trim());
            cmd.Parameters.AddWithValue("$executablePath", shortcut.ExecutablePath.Trim());
            cmd.Parameters.AddWithValue("$targetUrl", shortcut.TargetUrl.Trim());

            var idObj = cmd.ExecuteScalar();
            shortcut.Id = Convert.ToInt32(idObj);
        }

        SyncJsonMirror(connection);
        return shortcut;
    }

    public void DeleteSavedShortcut(int id)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "DELETE FROM saved_shortcuts WHERE id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.ExecuteNonQuery();
        }

        SyncJsonMirror(connection);
    }

    private static List<SavedShortcut> ReadSavedShortcutsInternal(SqliteConnection connection)
    {
        var shortcuts = new List<SavedShortcut>();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT id, display_name, browser_or_app, executable_path, target_url, created_at
            FROM saved_shortcuts
            ORDER BY id ASC;";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            shortcuts.Add(new SavedShortcut
            {
                Id = reader.GetInt32(0),
                DisplayName = reader.GetString(1),
                BrowserOrApp = reader.GetString(2),
                ExecutablePath = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                TargetUrl = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                CreatedAt = reader.IsDBNull(5) ? string.Empty : reader.GetString(5)
            });
        }

        return shortcuts;
    }

    private static ScreenConfig ReadScreenConfigInternal(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT id, start_x, start_y, width, height, is_paused, pause_image_path,
                   transition_speed_ms, mute_videos, default_stretch_mode, auto_copy_media,
                   default_duration_seconds, start_display_hidden, updated_at,
                   pause_stretch_mode, custom_transition_logo_path,
                   last_played_index, layout_mode, last_captured_process, last_captured_title,
                   media_retention_days, auto_compact_on_play,
                   software_render_mode, lock_screen_area
            FROM screen_config
            WHERE id = 1;";

        using var reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            int defDur = reader.IsDBNull(11) ? 200 : reader.GetInt32(11);
            int lastPlayed = reader.IsDBNull(16) ? 0 : reader.GetInt32(16);
            int retentionDays = reader.IsDBNull(20) ? 0 : reader.GetInt32(20);
            bool autoCompact = !reader.IsDBNull(21) && reader.GetInt32(21) == 1;
            bool softwareRender = !reader.IsDBNull(22) && reader.GetInt32(22) == 1;
            bool lockArea = reader.IsDBNull(23) || reader.GetInt32(23) == 1;
            return new ScreenConfig
            {
                Id = reader.GetInt32(0),
                StartX = reader.GetInt32(1),
                StartY = reader.GetInt32(2),
                Width = reader.GetInt32(3),
                Height = reader.GetInt32(4),
                IsPaused = reader.GetInt32(5) == 1,
                PauseImagePath = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                TransitionSpeedMs = reader.GetInt32(7),
                MuteVideos = reader.GetInt32(8) == 1,
                DefaultStretchMode = reader.IsDBNull(9) ? "Fill" : reader.GetString(9),
                AutoCopyMedia = reader.IsDBNull(10) || reader.GetInt32(10) == 1,
                DefaultDurationSeconds = defDur < 1 ? 200 : defDur,
                StartDisplayHidden = reader.IsDBNull(12) || reader.GetInt32(12) == 1,
                UpdatedAt = reader.IsDBNull(13) ? string.Empty : reader.GetString(13),
                PauseStretchMode = reader.IsDBNull(14) ? "Uniform" : reader.GetString(14),
                CustomTransitionLogoPath = reader.IsDBNull(15) ? string.Empty : reader.GetString(15),
                LastPlayedIndex = Math.Max(0, lastPlayed),
                LayoutMode = NormalizeLayoutMode(reader.IsDBNull(17) ? "Full" : reader.GetString(17)),
                LastCapturedProcess = reader.IsDBNull(18) ? string.Empty : reader.GetString(18),
                LastCapturedTitle = reader.IsDBNull(19) ? string.Empty : reader.GetString(19),
                MediaRetentionDays = NormalizeRetentionDays(retentionDays),
                AutoCompactOnPlay = autoCompact,
                SoftwareRenderMode = softwareRender,
                LockScreenArea = lockArea
            };
        }

        return new ScreenConfig();
    }

    public static int NormalizeRetentionDays(int days) => days is 7 or 15 or 30 ? days : 0;

    public static string NormalizeLayoutMode(string? raw)
    {
        if (string.Equals(raw, "SplitVertical", StringComparison.OrdinalIgnoreCase))
        {
            return "SplitVertical";
        }
        if (string.Equals(raw, "SplitHorizontal", StringComparison.OrdinalIgnoreCase))
        {
            return "SplitHorizontal";
        }
        return "Full";
    }

    public static string NormalizeTransitionType(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "Aleatoria";
        return raw.Trim() switch
        {
            "Aleatoria" => "Aleatoria",
            "Fundido Suave" or "Fundido Cruzado Suave" or "Entrada Elástica (Pop-In)" or "Giro 3D (Flip Suave)" or "Cortina Dividida (Clásica Windows)" => "Fundido Suave",
            "Deslizar Izquierda" or "Desplazamiento Suave + Escala" or "Empuje Lateral (Clásica Windows)" => "Deslizar Izquierda",
            "Deslizar Derecha" => "Deslizar Derecha",
            "Deslizar Arriba" or "Barrido Diagonal Moderno" => "Deslizar Arriba",
            "Deslizar Abajo" => "Deslizar Abajo",
            "Zoom Sutil" or "Zoom Cinemático + Blur" or "Zoom Suave" => "Zoom Sutil",
            "Corte Directo" => "Corte Directo",
            "Apertura Institucional UDES" or "Personalizada (Apertura Escudo UDES)" => "Fundido Suave",
            _ => "Aleatoria"
        };
    }

    private static List<MediaItem> ReadMediaItemsInternal(SqliteConnection connection)
    {
        var items = new List<MediaItem>();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT id, file_name, file_path, media_type, display_order, duration_seconds,
                   transition_type, stretch_mode, is_active, created_at,
                   crop_zoom, crop_offset_x, crop_offset_y, screen_zone
            FROM media_items
            WHERE is_active = 1
            ORDER BY display_order ASC, id ASC;";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            int zone = reader.IsDBNull(13) ? 1 : reader.GetInt32(13);
            items.Add(new MediaItem
            {
                Id = reader.GetInt32(0),
                FileName = reader.GetString(1),
                FilePath = reader.GetString(2),
                MediaType = reader.GetString(3),
                DisplayOrder = reader.GetInt32(4),
                DurationSeconds = reader.GetInt32(5),
                TransitionType = NormalizeTransitionType(reader.IsDBNull(6) ? "Aleatoria" : reader.GetString(6)),
                StretchMode = reader.IsDBNull(7) ? "Fill" : reader.GetString(7),
                IsActive = reader.GetInt32(8) == 1,
                CreatedAt = reader.IsDBNull(9) ? string.Empty : reader.GetString(9),
                CropZoom = reader.IsDBNull(10) ? 1.0 : reader.GetDouble(10),
                CropOffsetX = reader.IsDBNull(11) ? 0.0 : reader.GetDouble(11),
                CropOffsetY = reader.IsDBNull(12) ? 0.0 : reader.GetDouble(12),
                ScreenZone = zone == 2 ? 2 : 1
            });
        }

        return items;
    }

    private void SyncJsonMirror(SqliteConnection connection)
    {
        try
        {
            var payload = new
            {
                UpdatedAtUtc = DateTime.UtcNow.ToString("O"),
                ScreenConfig = ReadScreenConfigInternal(connection),
                Playlist = ReadMediaItemsInternal(connection),
                SavedShortcuts = ReadSavedShortcutsInternal(connection)
            };

            var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            File.WriteAllText(_jsonMirrorPath, json);
        }
        catch
        {
            // Non-blocking mirror backup
        }
    }
}
