using System.ComponentModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Microsoft.Win32;
using Serilog;

namespace GpBackdoor.Windows;

public partial class LogWindow
{
    private static readonly byte[] NewLineBytes = Encoding.UTF8.GetBytes(Environment.NewLine);
    
    public double Proportion { get; private set; } = 0.4;
    private readonly CheckBox _checkBox;
    private readonly MainWindow _parent;
    
    public LogWindow(CheckBox checkBox, MainWindow parent)
    {
        _checkBox = checkBox;
        _parent = parent;
        InitializeComponent();
    }
    
    private void LogWindow_OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!e.HeightChanged) return;
        Proportion = e.NewSize.Height / (_parent.Height - MainWindow.Separator);
        _parent.UpdateTaskWindow();
    }
    
    private void LogWindow_OnClosing(object? sender, CancelEventArgs e)
    {
        Hide();
        _checkBox.IsChecked = false;
        e.Cancel = true;
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e) => App.GlobalLogRichTextBox?.Document.Blocks.Clear();
    
    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
    }
    
    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await SaveLog();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to save log.");
        }
    }

    private static async Task SaveLog()
    {
        if (App.GlobalLogRichTextBox?.Document.Blocks.Count == 0)
        {
            Log.Warning("Log is empty.");
            return;
        }

        var dialog = new SaveFileDialog
        {
            FileName = $"{DateTime.Now:yyyy-MM-dd-HH-mm-ss}.log",
            Filter = "日志文件 (*.log)|*.log|文本文档 (*.txt)|*.txt"
        };
        if (dialog.ShowDialog() != true) return;
        
        await using var stream = dialog.OpenFile();
        foreach (var block in App.GlobalLogRichTextBox?.Document.Blocks!)
        {
            if (block is not Paragraph paragraph) continue;
            
            foreach (var inline in paragraph.Inlines)
            {
                if (inline is not Run run) continue;
                var bytes = Encoding.UTF8.GetBytes(run.Text);
                await stream.WriteAsync(bytes);
            }
            
            await stream.WriteAsync(NewLineBytes);
        }

        Log.Debug("Saved successfully.");
    }
}