using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Display;

namespace GpBackdoor.Serilog;

public class RichTextBoxSink(RichTextBox richTextBox) : ILogEventSink
{
    private const int MaxParagraphs = 1000;
    
    private readonly Dispatcher _dispatcher = richTextBox.Dispatcher;
    private readonly MessageTemplateTextFormatter _formatter = new("[{Timestamp:HH:mm:ss} {Level:u3}] {Message}");

    public void Emit(LogEvent logEvent)
    {
        var textWriter = new StringWriter();
        _formatter.Format(logEvent, textWriter);
        var exceptionStr = logEvent.Exception?.ToString() ?? "";

        // 创建带颜色的文本段落
        _dispatcher.BeginInvoke(() => AppendFormattedLog(textWriter.ToString(), exceptionStr, logEvent.Level));
    }
    
    private static SolidColorBrush? GetColorForLevel(LogEventLevel level)
    {
        return level switch
        {
            LogEventLevel.Warning => Brushes.Orange,
            LogEventLevel.Error => Brushes.OrangeRed,
            LogEventLevel.Fatal => Brushes.Red,
            _ => null
        };
    }
    
    private static FontWeight GetFontWeightForLevel(LogEventLevel level)
    {
        return level switch
        {
            LogEventLevel.Error => FontWeights.Medium,
            LogEventLevel.Fatal => FontWeights.Black,
            _ => FontWeights.Normal
        };
    }
    
    private void AppendFormattedLog(string message, string exceptionStr, LogEventLevel level)
    {
        if (richTextBox.Document.Blocks.Count > MaxParagraphs)
        {
            var blocksToRemove = richTextBox.Document.Blocks.Count - (int) (MaxParagraphs * 0.8);
            for (var i = 0; i < blocksToRemove; i++)
            {
                richTextBox.Document.Blocks.Remove(richTextBox.Document.Blocks.FirstBlock);
            }
        }
        
        var brush = GetColorForLevel(level);

        var paragraph = new Paragraph
        {
            Margin = new Thickness(0)
        };

        var run = new Run(message)
        {
            FontWeight = GetFontWeightForLevel(level)
        };
        if (brush != null) run.Foreground = brush;
        paragraph.Inlines.Add(run);

        if (!string.IsNullOrEmpty(exceptionStr))
        {
            run = new Run(exceptionStr)
            {
                FontWeight = GetFontWeightForLevel(level)
            };
            if (brush != null) run.Foreground = brush;
         
            paragraph.Inlines.Add(new LineBreak());
            paragraph.Inlines.Add(run);
        }

        richTextBox.Document.Blocks.Add(paragraph);
        richTextBox.ScrollToEnd();
    }
}