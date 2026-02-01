using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using GpBackdoor.Properties;
using GpBackdoor.Serilog;
using Serilog;

namespace GpBackdoor;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App
{
    public static RichTextBox? GlobalLogRichTextBox { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            base.OnStartup(e);
            
            // 加载屏幕
            var screen = new SplashScreen(@"Resources\Icons\Icon.ico");
            screen.Show(true);
 
            // 配置日志显示框
            GlobalLogRichTextBox = new RichTextBox
            {
                SelectionBrush = Current.FindResource("SelectionBrush") as SolidColorBrush,
                BorderThickness = new Thickness(0),
                HorizontalContentAlignment = HorizontalAlignment.Left,
                VerticalContentAlignment = VerticalAlignment.Top,
                IsReadOnly = true,
                IsReadOnlyCaretVisible = false,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Document = new FlowDocument 
                {
                    PageWidth = 1000
                }
            };

            // 配置日志
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Async(a => a.Console())
                .WriteTo.Async(a => a.RichTextBox(GlobalLogRichTextBox))
                .CreateLogger();
            
            // 初始化
            Initialize();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error occurred.");
        }
    }

    private static void Initialize()
    {
        Log.Information("Initializing...");
        
        // 初始化异常处理器
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            Log.Error(e.ExceptionObject as Exception, "Unhandled exception occurred.");
        };
        
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Log.Error(e.Exception, "Unobserved task exception occurred.");
        };
        
        Log.Information("Initialized.");
    }

    private void App_OnExit(object sender, ExitEventArgs e)
    {
        Log.Information("Exiting...");
        
        // 保存配置
        Log.Information("Saving configuration...");
        Settings.Default.Save();
        
        Log.Information("Exited.");
    }
}