using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using UDES.DisplayControl.Models;
using UDES.DisplayControl.Services;

namespace UDES.DisplayControl.Views;

public partial class PauseConfigModal : Window
{
    private readonly Func<string, string>? _copyLocalMediaFunc;
    private readonly Action<string, string, string>? _onLivePreviewChanged;
    private readonly bool _isLoading;

    public string PauseImagePath { get; private set; }
    public string PauseStretchMode { get; private set; }
    public string CustomTransitionLogoPath { get; private set; }

    public List<KeyValuePair<string, string>> StretchOptions { get; } = new()
    {
        new("Uniform", "Proporcional"),
        new("Fill", "Rellenar Pantalla"),
        new("UniformToFill", "Recorte Centrado")
    };

    public PauseConfigModal(
        ScreenConfig config,
        Func<string, string>? copyLocalMediaFunc = null,
        Action<string, string, string>? onLivePreviewChanged = null)
    {
        _isLoading = true;
        InitializeComponent();
        ModalLayoutHelper.ClampToWorkArea(this);

        _copyLocalMediaFunc = copyLocalMediaFunc;
        _onLivePreviewChanged = onLivePreviewChanged;

        PauseImagePath = config.PauseImagePath ?? string.Empty;
        PauseStretchMode = string.IsNullOrWhiteSpace(config.PauseStretchMode) ? "Uniform" : config.PauseStretchMode;
        CustomTransitionLogoPath = config.CustomTransitionLogoPath ?? string.Empty;

        CmbPauseStretch.ItemsSource = StretchOptions;
        CmbPauseStretch.SelectedValue = PauseStretchMode;

        RefreshPausePreview();
        _isLoading = false;
    }

    private void RefreshPausePreview()
    {
        ImgPausePreview.Stretch = ParseStretch(PauseStretchMode);

        if (!string.IsNullOrWhiteSpace(PauseImagePath) && File.Exists(PauseImagePath))
        {
            TxtCurrentPauseFile.Text = Path.GetFileName(PauseImagePath);
            try
            {
                var ext = Path.GetExtension(PauseImagePath).ToLowerInvariant();
                if (ext == ".gif")
                {
                    var decoder = new GifBitmapDecoder(
                        new Uri(PauseImagePath, UriKind.Absolute),
                        BitmapCreateOptions.PreservePixelFormat,
                        BitmapCacheOption.OnLoad);
                    if (decoder.Frames.Count > 0)
                    {
                        ImgPausePreview.Source = decoder.Frames[0];
                    }
                }
                else
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.DecodePixelWidth = 240;
                    bmp.UriSource = new Uri(PauseImagePath, UriKind.Absolute);
                    bmp.EndInit();
                    bmp.Freeze();
                    ImgPausePreview.Source = bmp;
                }

                ImgPausePreview.Visibility = Visibility.Visible;
                TxtDefaultPauseThumb.Visibility = Visibility.Collapsed;
                return;
            }
            catch
            {
                // Fallback a vista predeterminada
            }
        }

        TxtCurrentPauseFile.Text = "Pantalla Negra Pura (#000000)";
        ImgPausePreview.Source = null;
        ImgPausePreview.Visibility = Visibility.Collapsed;
        TxtDefaultPauseThumb.Visibility = Visibility.Visible;
    }

    private static Stretch ParseStretch(string? mode)
    {
        if (string.Equals(mode, "Fill", StringComparison.OrdinalIgnoreCase)) return Stretch.Fill;
        if (string.Equals(mode, "UniformToFill", StringComparison.OrdinalIgnoreCase)) return Stretch.UniformToFill;
        return Stretch.Uniform;
    }

    private void BtnSelectPauseFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Seleccionar Imagen o GIF para Fondo de Pausa",
            Filter = "Imágenes y GIF (*.jpg;*.jpeg;*.png;*.gif)|*.jpg;*.jpeg;*.png;*.gif"
        };

        if (dialog.ShowDialog(this) == true)
        {
            PauseImagePath = _copyLocalMediaFunc != null
                ? _copyLocalMediaFunc(dialog.FileName)
                : dialog.FileName;
            RefreshPausePreview();
            _onLivePreviewChanged?.Invoke(PauseImagePath, PauseStretchMode, CustomTransitionLogoPath);
        }
    }

    private void BtnRestoreDefaultPause_Click(object sender, RoutedEventArgs e)
    {
        PauseImagePath = string.Empty;
        RefreshPausePreview();
        _onLivePreviewChanged?.Invoke(PauseImagePath, PauseStretchMode, CustomTransitionLogoPath);
    }

    private void CmbPauseStretch_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoading) return;
        if (CmbPauseStretch.SelectedValue is string mode && !string.IsNullOrWhiteSpace(mode))
        {
            PauseStretchMode = mode;
            ImgPausePreview.Stretch = ParseStretch(PauseStretchMode);
            _onLivePreviewChanged?.Invoke(PauseImagePath, PauseStretchMode, CustomTransitionLogoPath);
        }
    }

    private void ModalScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        SmoothScrollHelper.HandlePreviewMouseWheel(sender, e);
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
