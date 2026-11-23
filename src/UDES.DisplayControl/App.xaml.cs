using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using UDES.DisplayControl.Services;
using UDES.DisplayControl.Views;

namespace UDES.DisplayControl;

public partial class App : Application
{
    private const string SingleInstanceMutexName = @"Local\UDES_DisplayControl_SingleInstance_Mutex";
    private const string RestoreEventName = @"Local\UDES_DisplayControl_RestoreWindow_Event";

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern uint SetThreadExecutionState(uint esFlags);

    private const uint ES_CONTINUOUS = 0x80000000;
    private const uint ES_SYSTEM_REQUIRED = 0x00000001;
    private const uint ES_DISPLAY_REQUIRED = 0x00000002;

    private Mutex? _singleInstanceMutex;
    private EventWaitHandle? _restoreEvent;
    private CancellationTokenSource? _restoreListenerCts;
    private System.Windows.Forms.NotifyIcon? _notifyIcon;
    private Icon? _trayIcon;
    private bool _isExplicitExit;

    public bool IsExplicitExitRequested => _isExplicitExit;

    public App()
    {
        DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            _singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out bool createdNew);
            if (!createdNew)
            {
                try
                {
                    using var existingSignal = EventWaitHandle.OpenExisting(RestoreEventName);
                    existingSignal.Set();
                }
                catch
                {
                    // Si la instancia previa está iniciando, finalizar silenciosamente
                }

                _singleInstanceMutex.Dispose();
                _singleInstanceMutex = null;
                Shutdown(0);
                return;
            }

            _restoreEvent = new EventWaitHandle(false, EventResetMode.AutoReset, RestoreEventName);
            StartRestoreSignalListener();

            // Impide que Windows apague el monitor o entre en suspensión (ej. al desconectar RustDesk)
            SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED);

            // Garantizar carpetas permanentes en %LocalAppData%\UDES Display Control
            AppPaths.EnsureDirectories();

            try
            {
                var startupConfig = new DatabaseService().GetScreenConfig();
                ApplyRenderMode(startupConfig.SoftwareRenderMode);
            }
            catch (Exception cfgEx)
            {
                AppPaths.LogError("App.OnStartup.LoadRenderMode", cfgEx);
            }

            // Asegurar disponibilidad de logotipos oficiales UDES desde Manual de Marca
            BrandAssetService.EnsureAssetsAvailable();

            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var mainWindow = new MainWindow();
            this.MainWindow = mainWindow;
            InitializeSystemTrayIcon();
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            AppPaths.LogError("App.OnStartup", ex);
            MessageBox.Show(
                $"Error crítico al iniciar UDES Display Control:\n\n{ex.Message}\n\nSe guardó el registro en:\n{AppPaths.ErrorLogPath}",
                "Error de Arranque — UDES Display Control",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    public static void ApplyRenderMode(bool softwareOnly)
    {
        try
        {
            RenderOptions.ProcessRenderMode = softwareOnly
                ? RenderMode.SoftwareOnly
                : RenderMode.Default;
        }
        catch (Exception ex)
        {
            AppPaths.LogError("App.ApplyRenderMode", ex);
        }
    }

    private void StartRestoreSignalListener()
    {
        _restoreListenerCts = new CancellationTokenSource();
        var token = _restoreListenerCts.Token;

        var thread = new Thread(() =>
        {
            try
            {
                var handles = new WaitHandle[] { _restoreEvent!, token.WaitHandle };
                while (!token.IsCancellationRequested)
                {
                    int signaled = WaitHandle.WaitAny(handles);
                    if (signaled == 0 && !token.IsCancellationRequested)
                    {
                        Dispatcher.BeginInvoke(new Action(RestoreAndFocusMainWindow), DispatcherPriority.Normal);
                    }
                    else
                    {
                        break;
                    }
                }
            }
            catch
            {
                // Finalización controlada del hilo de escucha
            }
        })
        {
            IsBackground = true,
            Name = "UDES_SingleInstance_RestoreListener"
        };
        thread.Start();
    }

    private void InitializeSystemTrayIcon()
    {
        _trayIcon = BrandAssetService.CreateInstitutionalTrayIcon();

        var menu = new System.Windows.Forms.ContextMenuStrip();

        var openItem = new System.Windows.Forms.ToolStripMenuItem("Abrir Panel de Control");
        openItem.Click += (_, _) => Dispatcher.Invoke(RestoreAndFocusMainWindow);

        var pauseItem = new System.Windows.Forms.ToolStripMenuItem("Pausar / Reanudar Emisión");
        pauseItem.Click += (_, _) => Dispatcher.Invoke(() =>
        {
            if (MainWindow is MainWindow mw)
            {
                mw.TogglePauseFromTray();
            }
        });

        var exitItem = new System.Windows.Forms.ToolStripMenuItem("Salir del Sistema");
        exitItem.Click += (_, _) => Dispatcher.Invoke(RequestFullExit);

        menu.Items.Add(openItem);
        menu.Items.Add(pauseItem);
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        _notifyIcon = new System.Windows.Forms.NotifyIcon
        {
            Icon = _trayIcon,
            Text = "UDES Display Control — Pantalla Institucional",
            ContextMenuStrip = menu,
            Visible = true
        };

        _notifyIcon.DoubleClick += (_, _) => Dispatcher.Invoke(RestoreAndFocusMainWindow);
    }

    public void RestoreAndFocusMainWindow()
    {
        if (MainWindow is not MainWindow mw)
        {
            return;
        }

        if (!mw.IsVisible)
        {
            mw.Show();
        }

        if (mw.WindowState == WindowState.Minimized)
        {
            mw.WindowState = WindowState.Normal;
        }

        mw.Activate();
        mw.Topmost = true;
        mw.Topmost = false;
        mw.Focus();
    }

    public void RequestFullExit()
    {
        _isExplicitExit = true;

        try
        {
            WindowCaptureService.RestoreAllHiddenWindows();
        }
        catch (Exception ex)
        {
            AppPaths.LogError("App.RequestFullExit.RestoreHidden", ex);
        }

        try
        {
            if (MainWindow is MainWindow mw)
            {
                mw.CloseForSystemExit();
            }
        }
        catch (Exception ex)
        {
            AppPaths.LogError("App.RequestFullExit.CloseMainWindow", ex);
        }

        CleanupTrayAndSyncPrimitives();
        Shutdown(0);
    }

    private void CleanupTrayAndSyncPrimitives()
    {
        try
        {
            _restoreListenerCts?.Cancel();
        }
        catch
        {
            // Ignorar
        }

        if (_notifyIcon != null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }

        if (_trayIcon != null)
        {
            _trayIcon.Dispose();
            _trayIcon = null;
        }

        if (_restoreEvent != null)
        {
            _restoreEvent.Dispose();
            _restoreEvent = null;
        }

        if (_singleInstanceMutex != null)
        {
            try
            {
                _singleInstanceMutex.ReleaseMutex();
            }
            catch
            {
                // Ignorar si no posee el mutex
            }
            _singleInstanceMutex.Dispose();
            _singleInstanceMutex = null;
        }
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppPaths.LogError("App.DispatcherUnhandledException", e.Exception);
        e.Handled = true;
        MessageBox.Show(
            $"Se produjo un error inesperado en la interfaz:\n\n{e.Exception.Message}\n\nRegistro guardado en:\n{AppPaths.ErrorLogPath}",
            "Error Controlado — UDES Display Control",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }

    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        var ex = e.ExceptionObject as Exception;
        AppPaths.LogError("App.CurrentDomainUnhandledException", ex, e.ExceptionObject?.ToString());
        MessageBox.Show(
            $"Se produjo un error inesperado en segundo plano:\n\n{ex?.Message ?? e.ExceptionObject?.ToString()}\n\nRegistro guardado en:\n{AppPaths.ErrorLogPath}",
            "Error de Dominio — UDES Display Control",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            WindowCaptureService.RestoreAllHiddenWindows();
        }
        catch
        {
            // Ignorar al salir
        }

        SetThreadExecutionState(ES_CONTINUOUS);
        CleanupTrayAndSyncPrimitives();
        base.OnExit(e);
    }
}
