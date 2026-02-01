using System.Windows.Controls;
using Serilog;
using Serilog.Configuration;

namespace GpBackdoor.Serilog;

public static class SerilogRichTextBoxExtensions
{
    public static LoggerConfiguration RichTextBox(this LoggerSinkConfiguration sinkConfiguration, RichTextBox richTextBox)
    {
        return sinkConfiguration.Sink(new RichTextBoxSink(richTextBox));
    }
}