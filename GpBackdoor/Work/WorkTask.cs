using System.ComponentModel;

namespace GpBackdoor.Work;

public class WorkTask : INotifyPropertyChanged
{
    public static WorkTask Create(string name, string description, Work func, CancellationToken token = default) => new(name, description, func, token);
    
    public delegate Task Work(WorkTask wt);
    
    public string Name { get; set; }
    
    public string Description { get; set; }
    
    public DateTime CreateTime { get; } = DateTime.Now;
    
    public string WorkStatus
    {
        get;
        set
        {
            field = value;
            TaskStatus?.Invoke(this, field);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(WorkStatus)));
        }
    } = "Ready";

    public double Progress
    {
        get;
        set
        {
            if (value is < 0 or > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(Progress), "Progress must be between 0 and 1.");
            }
            
            field = value;
            TaskProgress?.Invoke(this, field);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Progress)));
        }
    }
    
    public delegate void TaskCompleteHandler(WorkTask workTask);
    public event TaskCompleteHandler? TaskComplete;
    
    public delegate void TaskFailHandler(WorkTask workTask, Exception exception);
    public event TaskFailHandler? TaskFail;
    
    public delegate void TaskCancelHandler(WorkTask workTask);
    public event TaskCancelHandler? TaskCancel;
    
    public delegate void TaskProgressHandler(WorkTask workTask, double progress);
    public event TaskProgressHandler? TaskProgress;
    
    public delegate void TaskStatusHandler(WorkTask workTask, string status);
    public event TaskStatusHandler? TaskStatus;
    
    private WorkTask(string name, string description, Work func, CancellationToken token = default)
    {
        Name = name;
        Description = description;
        
        var task = Task.Run(async () =>
        {
            await func(this);
        }, token);
        
        task.ContinueWith(t =>
        {
            if (t.IsCompletedSuccessfully)
            {
                TaskComplete?.Invoke(this);
                return;
            }
            
            if (t.IsCanceled)
            {
                TaskCancel?.Invoke(this);
                return;
            }
            
            if (t.IsFaulted)
            {
                TaskFail?.Invoke(this, t.Exception!);
            }
        }, token, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.FromCurrentSynchronizationContext());
    }

    public void AddToWorkTaskMgr()
    {
        WorkTaskMgr.AddTask(this);
    }
    
    public void IncrementProgress(double increment)
    {
        Progress += increment;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}   