using System.ComponentModel;
using System.Windows;
using GpBackdoor.Properties;
using GpBackdoor.Windows;
using GpBackdoor.Windows.ServerWindow;
using HandyControl.Controls;
using Serilog;

namespace GpBackdoor;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow
{
    internal const double Separator = 10;

    private readonly TargetInfoWindow? _targetInfoWindow;
    private readonly ServerWindow? _serverWindow;
    private readonly LogWindow? _logWindow;
    private readonly TaskWindow? _taskWindow;
    
    public MainWindow()
    {
        InitializeComponent();
        
        _targetInfoWindow = new TargetInfoWindow(TargetInfoWindowToggleButton, this);
        _serverWindow = new ServerWindow(ServerWindowToggleButton);
        _logWindow = new LogWindow(LogWindowToggleButton, this);
        _taskWindow = new TaskWindow(TaskWindowToggleButton);
    }
    
    private void MainWindow_OnClosing(object? sender, CancelEventArgs e)
    {
        Settings.Default.WindowSize = new Size(Width, Height);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        
        Width = Settings.Default.WindowSize.Width;
        Height = Settings.Default.WindowSize.Height;
        
        UpdateTargetInfoWindow();
        _targetInfoWindow?.Owner = this;
        _targetInfoWindow?.Show();
        _targetInfoWindow?.DisableMovement();
        _targetInfoWindow?.OnlyBottomResize();
        Log.Debug("Target info window initialized.");
        
        UpdateServerWindow();
        _serverWindow?.Owner = this;
        _serverWindow?.Show();
        _serverWindow?.DisableMovement();
        Log.Debug("Server window initialized.");
        
        UpdateLogWindow();
        _logWindow?.Owner = this;
        _logWindow?.Show();
        _logWindow?.DisableMovement();
        _logWindow?.OnlyBottomResize();
        Log.Debug("Log window initialized.");
        
        UpdateTaskWindow();
        _taskWindow?.Owner = this;
        _taskWindow?.Show();
        _taskWindow?.DisableMovement();
        Log.Debug("Task window initialized.");
        
        Log.Debug("Main window initialized.");
        Growl.Info("欢迎使用GpBackdoor!", "MainNotify");
    }

    protected override void OnLocationChanged(EventArgs e)
    {
        base.OnLocationChanged(e);
        UpdateAll();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        UpdateAll();
    }
    
    private void UpdateAll()
    {
        UpdateTargetInfoWindow();
        UpdateServerWindow();
        UpdateLogWindow();
        UpdateTaskWindow();
    }
    
    private void UpdateTargetInfoWindow()
    {
        _targetInfoWindow?.Width = Width / 2;
        _targetInfoWindow?.Height = (Height - Separator) * _targetInfoWindow.Proportion;
        
        _targetInfoWindow?.Left = Left - _targetInfoWindow!.Width - Separator;
        _targetInfoWindow?.Top = Top;
    }
    
    internal void UpdateServerWindow()
    {
        _serverWindow?.Width = Width / 2;
        _serverWindow?.Height = (Height - Separator) * (1 - _targetInfoWindow!.Proportion);
        
        _serverWindow?.Left = Left - _serverWindow!.Width - Separator;
        _serverWindow?.Top = Top + _targetInfoWindow!.Height + Separator;
    }

    private void UpdateLogWindow()
    {
        _logWindow?.Width = Width / 2;
        _logWindow?.Height = (Height - Separator) * _logWindow.Proportion;
        
        _logWindow?.Left = Left + Width + Separator;
        _logWindow?.Top = Top;
    }
    
    internal void UpdateTaskWindow()
    {
        _taskWindow?.Width = Width / 2;
        _taskWindow?.Height = (Height - Separator) * (1 - _logWindow!.Proportion);
        
        _taskWindow?.Left = Left + Width + Separator;
        _taskWindow?.Top = Top + _logWindow!.Height + Separator;
    }
    
    private void TargetInfoWindowToggleButton_OnChecked(object sender, RoutedEventArgs e)
    {
        _targetInfoWindow?.Show();
    }

    private void TargetInfoWindowToggleButton_OnUnchecked(object sender, RoutedEventArgs e)
    {
        _targetInfoWindow?.Hide();
    }

    private void ServerWindowToggleButton_OnChecked(object sender, RoutedEventArgs e)
    {
        _serverWindow?.Show();
    }

    private void ServerWindowToggleButton_OnUnchecked(object sender, RoutedEventArgs e)
    {
        _serverWindow?.Hide();
    }

    private void LogWindowToggleButton_OnChecked(object sender, RoutedEventArgs e)
    {
        _logWindow?.Show();
    }

    private void LogWindowToggleButton_OnUnchecked(object sender, RoutedEventArgs e)
    {
        _logWindow?.Hide();
    }
    
    private void TaskWindowToggleButton_OnChecked(object sender, RoutedEventArgs e)
    {
        _taskWindow?.Show();
    }

    private void TaskWindowToggleButton_OnUnchecked(object sender, RoutedEventArgs e)
    {
        _taskWindow?.Hide();
    }
}