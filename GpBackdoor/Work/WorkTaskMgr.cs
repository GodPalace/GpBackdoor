using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;
using GpBackdoor.Sound;
using GpBackdoor.UI;
using HandyControl.Controls;
using Serilog;

namespace GpBackdoor.Work;

public static class WorkTaskMgr
{
    private static readonly SoundMgr SoundMgr = new();
    private static readonly ObservableCollection<WorkTask> WorkTasks = [];

    public static readonly DataGrid TaskDataGrid = new();

    static WorkTaskMgr()
    {
        TaskDataGrid.GpBackdoorInit(WorkTasks);
        
        TaskDataGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "名称",
            Binding = new Binding("Name")
        });
        TaskDataGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "描述",
            Binding = new Binding("Description")
        });
        TaskDataGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "创建时间",
            Binding = new Binding("CreateTime")
            {
                Converter = new DateTimeToString()
            }
        });
        TaskDataGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "状态",
            Binding = new Binding("WorkStatus")
        });
        TaskDataGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "进度",
            Binding = new Binding("Progress")
            {
                Converter = new ProgressToString()
            }
        });
    }

    public static void AddTask(WorkTask task)
    {
        WorkTasks.Add(task);
        
        task.TaskComplete += _ =>
        {
            Growl.Success($"任务{task.Name}完成.", "MainNotify");
            WorkTasks.Remove(task);
            Log.Information("Task completed: {TaskId}", task.Name);
        };

        task.TaskCancel += _ =>
        {
            Growl.Info($"任务{task.Name}已取消.", "MainNotify");
            WorkTasks.Remove(task);
            Log.Information("Task cancelled: {TaskId}", task.Name);
        };

        task.TaskFail += (_, e) =>
        {
            Growl.Error($"任务{task.Name}失败, 原因: {e.Message}", "MainNotify");
            WorkTasks.Remove(task);
            Log.Error(e, "Task failed: {TaskId}", task.Name);
        };
        
        Log.Debug("Add task: {TaskId}", task.Name);
    }
    
    private sealed class DateTimeToString : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value switch
            {
                DateTime d => d.ToString("HH:mm:ss"),
                _ => throw new ArgumentOutOfRangeException(nameof(value))
            };
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value;
        }
    }
    
    private sealed class ProgressToString : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value switch
            {
                double d => d.ToString("0.###%"),
                _ => throw new ArgumentOutOfRangeException(nameof(value))
            };
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value;
        }
    }
}