using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using UDES.DisplayControl.Services;

namespace UDES.DisplayControl.Views;

public partial class UserManualModal : Window
{
    private const int TotalPages = 6;
    private int _currentPage = 1;

    private static readonly string[] ChapterTitles =
    {
        "Primeros Pasos",
        "Subir Fotos y Videos",
        "Ordenar y Ajustar",
        "Dividir la Pantalla",
        "Proyectar Páginas o Videos en Vivo",
        "Pausar y Cerrar con Seguridad"
    };

    private static readonly string[] OptionalIllustrationFiles =
    {
        "pagina1_inicio.png",
        "pagina2_subir.png",
        "pagina3_ordenar.png",
        "pagina4_dividir.png",
        "pagina5_vivo.png",
        "pagina6_cierre.png"
    };

    public UserManualModal()
    {
        InitializeComponent();
        ModalLayoutHelper.ClampToWorkArea(this);
        ImgManualLogo.Source = BrandAssetService.LoadLogoColor();
        LoadOptionalManualIllustrations();
        NavigateToPage(1);
    }

    private void LoadOptionalManualIllustrations()
    {
        var imageControls = new[]
        {
            ImgManualPage1,
            ImgManualPage2,
            ImgManualPage3,
            ImgManualPage4,
            ImgManualPage5,
            ImgManualPage6
        };

        for (int i = 0; i < imageControls.Length; i++)
        {
            ImageSource? loaded = TryLoadManualIllustration(OptionalIllustrationFiles[i]);
            if (loaded != null)
            {
                imageControls[i].Source = loaded;
                imageControls[i].Visibility = Visibility.Visible;
            }
            else
            {
                imageControls[i].Visibility = Visibility.Collapsed;
            }
        }
    }

    private static ImageSource? TryLoadManualIllustration(string fileName)
    {
        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var candidates = new[]
            {
                Path.Combine(baseDir, "Assets", "Manual", fileName),
                Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "Assets", "Manual", fileName)),
                Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "Assets", "Manual", fileName))
            };

            string? foundPath = candidates.FirstOrDefault(File.Exists);
            if (!string.IsNullOrWhiteSpace(foundPath))
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(foundPath, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }

            var packUri = new Uri($"pack://application:,,,/Assets/Manual/{fileName}", UriKind.Absolute);
            var streamInfo = Application.GetResourceStream(packUri);
            if (streamInfo != null)
            {
                using var stream = streamInfo.Stream;
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.StreamSource = stream;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
        }
        catch
        {
            // Mantener diagrama visual XAML si no hay imagen externa
        }

        return null;
    }

    private void NavigateToPage(int pageNumber)
    {
        _currentPage = Math.Clamp(pageNumber, 1, TotalPages);

        var pagePanels = new[]
        {
            Page1Content,
            Page2Content,
            Page3Content,
            Page4Content,
            Page5Content,
            Page6Content
        };

        var chapterButtons = new[]
        {
            BtnChapter1,
            BtnChapter2,
            BtnChapter3,
            BtnChapter4,
            BtnChapter5,
            BtnChapter6
        };

        var activeBg = new SolidColorBrush(Color.FromRgb(1, 76, 151));     // #014C97
        var activeBorder = new SolidColorBrush(Color.FromRgb(206, 162, 132)); // #CEA284
        var activeFg = Brushes.White;

        var idleBg = new SolidColorBrush(Color.FromRgb(255, 253, 249));    // #FFFDF9
        var idleBorder = new SolidColorBrush(Color.FromRgb(214, 207, 194)); // #D6CFC2
        var idleFg = new SolidColorBrush(Color.FromRgb(44, 40, 36));       // #2C2824

        for (int i = 0; i < TotalPages; i++)
        {
            bool isCurrent = (i + 1) == _currentPage;
            pagePanels[i].Visibility = isCurrent ? Visibility.Visible : Visibility.Collapsed;

            chapterButtons[i].Background = isCurrent ? activeBg : idleBg;
            chapterButtons[i].BorderBrush = isCurrent ? activeBorder : idleBorder;
            chapterButtons[i].Foreground = isCurrent ? activeFg : idleFg;
            chapterButtons[i].FontWeight = isCurrent ? FontWeights.Bold : FontWeights.SemiBold;
        }

        string pageLabel = $"Página {_currentPage} de {TotalPages}";
        TxtPageChapterBadge.Text = $"CAPÍTULO {_currentPage}";
        TxtPageTitle.Text = ChapterTitles[_currentPage - 1];
        TxtPageHeaderNumber.Text = pageLabel;
        TxtPageFooterNumber.Text = pageLabel;

        BtnPrevPage.IsEnabled = _currentPage > 1;
        BtnPrevPage.Opacity = _currentPage > 1 ? 1.0 : 0.45;

        BtnNextPage.IsEnabled = _currentPage < TotalPages;
        BtnNextPage.Opacity = _currentPage < TotalPages ? 1.0 : 0.45;

        PageScrollViewer.ScrollToTop();
    }

    private void BtnChapter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int chapter))
        {
            NavigateToPage(chapter);
        }
    }

    private void BtnPrevPage_Click(object sender, RoutedEventArgs e)
    {
        if (_currentPage > 1)
        {
            NavigateToPage(_currentPage - 1);
        }
    }

    private void BtnNextPage_Click(object sender, RoutedEventArgs e)
    {
        if (_currentPage < TotalPages)
        {
            NavigateToPage(_currentPage + 1);
        }
    }

    private void ManualScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        SmoothScrollHelper.HandlePreviewMouseWheel(sender, e);
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
