using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace UDES.DisplayControl.Models;

public class MediaItem : INotifyPropertyChanged
{
    private int _id;
    private string _fileName = string.Empty;
    private string _filePath = string.Empty;
    private string _mediaType = "IMAGE";
    private int _displayOrder;
    private int _durationSeconds = 200;
    private string _transitionType = "Aleatoria";
    private string _stretchMode = "Fill";
    private double _cropZoom = 1.0;
    private double _cropOffsetX = 0.0;
    private double _cropOffsetY = 0.0;
    private int _screenZone = 1;
    private bool _showZoneSelector;
    private bool _isSelectedForBulkAction;
    private bool _isInsertAnchorSelected;
    private bool _isActive = true;
    private string _createdAt = string.Empty;
    private bool _isCurrentlyPlaying;
    private bool _isBeingDragged;
    private bool _isDropTarget;
    private bool _fileExistsOnDisk = true;
    private ImageSource? _thumbnailCache;
    private bool _thumbnailLoaded;

    public int Id
    {
        get => _id;
        set { _id = value; OnPropertyChanged(); }
    }

    public string FileName
    {
        get => _fileName;
        set
        {
            _fileName = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsGif));
            OnPropertyChanged(nameof(TypeBadge));
        }
    }

    public string FilePath
    {
        get => _filePath;
        set
        {
            _filePath = value;
            _thumbnailLoaded = false;
            _thumbnailCache = null;
            _fileExistsOnDisk = !string.IsNullOrWhiteSpace(_filePath) && File.Exists(_filePath);
            OnPropertyChanged();
            OnPropertyChanged(nameof(FileExistsOnDisk));
            OnPropertyChanged(nameof(IsGif));
            OnPropertyChanged(nameof(TypeBadge));
            OnPropertyChanged(nameof(ThumbnailSource));
        }
    }

    public string MediaType
    {
        get => _mediaType;
        set
        {
            _mediaType = value;
            _thumbnailLoaded = false;
            _thumbnailCache = null;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsGif));
            OnPropertyChanged(nameof(TypeBadge));
            OnPropertyChanged(nameof(IsImage));
            OnPropertyChanged(nameof(IsVideo));
            OnPropertyChanged(nameof(ThumbnailSource));
        }
    }

    public int DisplayOrder
    {
        get => _displayOrder;
        set
        {
            _displayOrder = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(OrderLabel));
        }
    }

    public int DurationSeconds
    {
        get => _durationSeconds;
        set
        {
            var clamped = value < 1 ? 1 : value;
            if (_durationSeconds != clamped)
            {
                _durationSeconds = clamped;
                OnPropertyChanged();
            }
        }
    }

    public string TransitionType
    {
        get => _transitionType;
        set
        {
            if (_transitionType != value && !string.IsNullOrWhiteSpace(value))
            {
                _transitionType = value;
                OnPropertyChanged();
            }
        }
    }

    public string StretchMode
    {
        get => _stretchMode;
        set
        {
            if (_stretchMode != value && !string.IsNullOrWhiteSpace(value))
            {
                _stretchMode = value;
                OnPropertyChanged();
            }
        }
    }

    public double CropZoom
    {
        get => _cropZoom;
        set
        {
            double clamped = Math.Clamp(value, 1.0, 2.5);
            if (Math.Abs(_cropZoom - clamped) > 0.001)
            {
                _cropZoom = Math.Round(clamped, 2);
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasCustomCrop));
            }
        }
    }

    public double CropOffsetX
    {
        get => _cropOffsetX;
        set
        {
            double clamped = Math.Clamp(value, -200.0, 200.0);
            if (Math.Abs(_cropOffsetX - clamped) > 0.1)
            {
                _cropOffsetX = Math.Round(clamped, 1);
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasCustomCrop));
            }
        }
    }

    public double CropOffsetY
    {
        get => _cropOffsetY;
        set
        {
            double clamped = Math.Clamp(value, -200.0, 200.0);
            if (Math.Abs(_cropOffsetY - clamped) > 0.1)
            {
                _cropOffsetY = Math.Round(clamped, 1);
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasCustomCrop));
            }
        }
    }

    [JsonIgnore]
    public bool HasCustomCrop => Math.Abs(_cropZoom - 1.0) > 0.02 || Math.Abs(_cropOffsetX) > 0.5 || Math.Abs(_cropOffsetY) > 0.5;

    public int ScreenZone
    {
        get => _screenZone;
        set
        {
            int normalized = value == 2 ? 2 : 1;
            if (_screenZone != normalized)
            {
                _screenZone = normalized;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ZoneLabel));
                OnPropertyChanged(nameof(IsZone2));
            }
        }
    }

    [JsonIgnore]
    public string ZoneLabel => $"Zona {ScreenZone}";

    [JsonIgnore]
    public bool IsZone2 => ScreenZone == 2;

    [JsonIgnore]
    public bool ShowZoneSelector
    {
        get => _showZoneSelector;
        set
        {
            if (_showZoneSelector != value)
            {
                _showZoneSelector = value;
                OnPropertyChanged();
            }
        }
    }

    [JsonIgnore]
    public bool IsSelectedForBulkAction
    {
        get => _isSelectedForBulkAction;
        set
        {
            if (_isSelectedForBulkAction != value)
            {
                _isSelectedForBulkAction = value;
                OnPropertyChanged();
            }
        }
    }

    [JsonIgnore]
    public bool IsInsertAnchorSelected
    {
        get => _isInsertAnchorSelected;
        set
        {
            if (_isInsertAnchorSelected != value)
            {
                _isInsertAnchorSelected = value;
                OnPropertyChanged();
            }
        }
    }

    public bool IsActive
    {
        get => _isActive;
        set { _isActive = value; OnPropertyChanged(); }
    }

    public string CreatedAt
    {
        get => _createdAt;
        set { _createdAt = value; OnPropertyChanged(); }
    }

    [JsonIgnore]
    public bool IsCurrentlyPlaying
    {
        get => _isCurrentlyPlaying;
        set
        {
            if (_isCurrentlyPlaying != value)
            {
                _isCurrentlyPlaying = value;
                OnPropertyChanged();
            }
        }
    }

    [JsonIgnore]
    public bool IsBeingDragged
    {
        get => _isBeingDragged;
        set
        {
            if (_isBeingDragged != value)
            {
                _isBeingDragged = value;
                OnPropertyChanged();
            }
        }
    }

    [JsonIgnore]
    public bool IsDropTarget
    {
        get => _isDropTarget;
        set
        {
            if (_isDropTarget != value)
            {
                _isDropTarget = value;
                OnPropertyChanged();
            }
        }
    }

    [JsonIgnore]
    public bool FileExistsOnDisk
    {
        get => _fileExistsOnDisk;
        set
        {
            if (_fileExistsOnDisk != value)
            {
                _fileExistsOnDisk = value;
                if (!_fileExistsOnDisk)
                {
                    _thumbnailCache = null;
                    _thumbnailLoaded = true;
                }
                OnPropertyChanged();
                OnPropertyChanged(nameof(ThumbnailSource));
            }
        }
    }

    [JsonIgnore]
    public ImageSource? ThumbnailSource
    {
        get
        {
            if (!IsImage || string.IsNullOrWhiteSpace(_filePath) || !File.Exists(_filePath))
            {
                return null;
            }

            if (_thumbnailLoaded)
            {
                return _thumbnailCache;
            }

            _thumbnailLoaded = true;
            try
            {
                var ext = Path.GetExtension(_filePath).ToLowerInvariant();
                if (ext == ".gif")
                {
                    var decoder = new GifBitmapDecoder(
                        new Uri(_filePath, UriKind.Absolute),
                        BitmapCreateOptions.PreservePixelFormat,
                        BitmapCacheOption.OnLoad);
                    if (decoder.Frames.Count > 0)
                    {
                        var frame = decoder.Frames[0];
                        if (frame.CanFreeze && !frame.IsFrozen)
                        {
                            frame.Freeze();
                        }
                        _thumbnailCache = frame;
                    }
                }
                else if (ext is ".jpg" or ".jpeg" or ".png")
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.DecodePixelWidth = 120;
                    bmp.UriSource = new Uri(_filePath, UriKind.Absolute);
                    bmp.EndInit();
                    bmp.Freeze();
                    _thumbnailCache = bmp;
                }
            }
            catch
            {
                _thumbnailCache = null;
            }

            return _thumbnailCache;
        }
    }

    [JsonIgnore]
    public string OrderLabel => $"#{DisplayOrder}";

    [JsonIgnore]
    public bool IsGif =>
        string.Equals(MediaType, "GIF", StringComparison.OrdinalIgnoreCase) ||
        (!string.IsNullOrWhiteSpace(_filePath) && Path.GetExtension(_filePath).Equals(".gif", StringComparison.OrdinalIgnoreCase)) ||
        (!string.IsNullOrWhiteSpace(_fileName) && Path.GetExtension(_fileName).Equals(".gif", StringComparison.OrdinalIgnoreCase));

    [JsonIgnore]
    public string TypeBadge => MediaType == "VIDEO" ? "[VIDEO MP4]" : (IsGif ? "[GIF]" : "[IMAGEN]");

    [JsonIgnore]
    public bool IsImage => MediaType == "IMAGE" || MediaType == "GIF" || IsGif;

    [JsonIgnore]
    public bool IsVideo => MediaType == "VIDEO";

    public void RefreshDiskStatus()
    {
        FileExistsOnDisk = !string.IsNullOrWhiteSpace(_filePath) && File.Exists(_filePath);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
