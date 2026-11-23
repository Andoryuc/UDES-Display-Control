using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using UDES.DisplayControl.Models;
using UDES.DisplayControl.Services;

namespace UDES.DisplayControl.Views;

public partial class CropAdjustModal : Window
{
    private readonly MediaItem _item;
    private readonly Action<MediaItem>? _onLiveCropChanged;
    private readonly double _originalZoom;
    private readonly double _originalOffsetX;
    private readonly double _originalOffsetY;
    private readonly bool _isLoading;

    public CropAdjustModal(MediaItem item, Action<MediaItem>? onLiveCropChanged = null)
    {
        _isLoading = true;
        InitializeComponent();
        ModalLayoutHelper.ClampToWorkArea(this);

        _item = item;
        _onLiveCropChanged = onLiveCropChanged;

        _originalZoom = item.CropZoom;
        _originalOffsetX = item.CropOffsetX;
        _originalOffsetY = item.CropOffsetY;

        TxtFileNameSubtitle.Text = $"#{item.DisplayOrder} • {item.FileName}";
        PreviewImage.Stretch = ParseStretch(item.StretchMode);

        LoadPreviewImage();

        SliderZoom.Value = Math.Clamp(item.CropZoom, 1.0, 2.5);
        SliderOffsetX.Value = Math.Clamp(item.CropOffsetX, -200.0, 200.0);
        SliderOffsetY.Value = Math.Clamp(item.CropOffsetY, -200.0, 200.0);

        _isLoading = false;
        ApplyPreviewTransforms();
    }

    private void LoadPreviewImage()
    {
        if (_item.IsVideo)
        {
            PreviewImage.Visibility = Visibility.Collapsed;
            VideoPreviewPlaceholder.Visibility = Visibility.Visible;
            return;
        }

        VideoPreviewPlaceholder.Visibility = Visibility.Collapsed;
        PreviewImage.Visibility = Visibility.Visible;

        if (!string.IsNullOrWhiteSpace(_item.FilePath) && File.Exists(_item.FilePath))
        {
            try
            {
                var ext = Path.GetExtension(_item.FilePath).ToLowerInvariant();
                if (ext == ".gif")
                {
                    var decoder = new GifBitmapDecoder(
                        new Uri(_item.FilePath, UriKind.Absolute),
                        BitmapCreateOptions.PreservePixelFormat,
                        BitmapCacheOption.OnLoad);
                    if (decoder.Frames.Count > 0)
                    {
                        PreviewImage.Source = decoder.Frames[0];
                        return;
                    }
                }
                else
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(_item.FilePath, UriKind.Absolute);
                    bmp.EndInit();
                    bmp.Freeze();
                    PreviewImage.Source = bmp;
                    return;
                }
            }
            catch
            {
                // Fallback a miniatura en caché si falla
            }
        }

        PreviewImage.Source = _item.ThumbnailSource;
    }

    private static Stretch ParseStretch(string? stretchMode)
    {
        if (string.Equals(stretchMode, "Uniform", StringComparison.OrdinalIgnoreCase)) return Stretch.Uniform;
        if (string.Equals(stretchMode, "UniformToFill", StringComparison.OrdinalIgnoreCase)) return Stretch.UniformToFill;
        return Stretch.Fill;
    }

    private void Sliders_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoading) return;
        ApplyPreviewTransforms();
    }

    private void ApplyPreviewTransforms()
    {
        double zoom = Math.Round(SliderZoom.Value, 2);
        double offX = Math.Round(SliderOffsetX.Value, 0);
        double offY = Math.Round(SliderOffsetY.Value, 0);

        TxtZoomValue.Text = $"{zoom:0.00}x";
        TxtOffsetXValue.Text = $"{offX:+0;-0;0} px";
        TxtOffsetYValue.Text = $"{offY:+0;-0;0} px";

        PreviewScale.ScaleX = zoom;
        PreviewScale.ScaleY = zoom;
        // La vista previa es 320x240 (escala 0.5 respecto a 640x480)
        PreviewTranslate.X = offX * 0.5;
        PreviewTranslate.Y = offY * 0.5;

        _item.CropZoom = zoom;
        _item.CropOffsetX = offX;
        _item.CropOffsetY = offY;
        _onLiveCropChanged?.Invoke(_item);
    }

    private void BtnReset_Click(object sender, RoutedEventArgs e)
    {
        SliderZoom.Value = 1.0;
        SliderOffsetX.Value = 0.0;
        SliderOffsetY.Value = 0.0;
        ApplyPreviewTransforms();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        _item.CropZoom = _originalZoom;
        _item.CropOffsetX = _originalOffsetX;
        _item.CropOffsetY = _originalOffsetY;
        _onLiveCropChanged?.Invoke(_item);
        DialogResult = false;
        Close();
    }

    private void ModalScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        SmoothScrollHelper.HandlePreviewMouseWheel(sender, e);
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        ApplyPreviewTransforms();
        DialogResult = true;
        Close();
    }
}
