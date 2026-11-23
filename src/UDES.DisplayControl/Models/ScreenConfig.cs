namespace UDES.DisplayControl.Models;

public class ScreenConfig
{
    public const int OfficialUdesStartX = 0;
    public const int OfficialUdesStartY = 250;
    public const int OfficialUdesWidth = 321;
    public const int OfficialUdesHeight = 241;

    public int Id { get; set; } = 1;
    public int StartX { get; set; } = OfficialUdesStartX;
    public int StartY { get; set; } = OfficialUdesStartY;
    public int Width { get; set; } = OfficialUdesWidth;
    public int Height { get; set; } = OfficialUdesHeight;
    public bool IsPaused { get; set; } = false;
    public string PauseImagePath { get; set; } = string.Empty;
    public string PauseStretchMode { get; set; } = "Uniform";
    public string CustomTransitionLogoPath { get; set; } = string.Empty;
    public int TransitionSpeedMs { get; set; } = 800;
    public bool MuteVideos { get; set; } = true;
    public string DefaultStretchMode { get; set; } = "Fill";
    public bool AutoCopyMedia { get; set; } = true;
    public int DefaultDurationSeconds { get; set; } = 200;
    public bool StartDisplayHidden { get; set; } = true;
    public int LastPlayedIndex { get; set; } = 0;
    public string LayoutMode { get; set; } = "Full";
    public string LastCapturedProcess { get; set; } = string.Empty;
    public string LastCapturedTitle { get; set; } = string.Empty;
    public int MediaRetentionDays { get; set; } = 0;
    public bool AutoCompactOnPlay { get; set; } = false;
    public bool SoftwareRenderMode { get; set; } = false;
    public bool LockScreenArea { get; set; } = true;
    public string UpdatedAt { get; set; } = string.Empty;
}
