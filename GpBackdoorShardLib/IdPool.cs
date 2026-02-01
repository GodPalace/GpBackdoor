using System.Collections.Concurrent;

namespace GpServer;

public class IdPool
{
    private readonly ConcurrentQueue<int> _availableIds;
    private readonly HashSet<int> _usedIds;
    private readonly Lock _lockObject = new();
    private readonly int _minId;
    private readonly int _maxId;
    private int _nextId;

    public IdPool(int minId, int maxId)
    {
        if (minId >= maxId)
            throw new ArgumentException("minId must be less than maxId");

        _minId = minId;
        _maxId = maxId;
        _nextId = minId;
        _availableIds = new ConcurrentQueue<int>();
        _usedIds = new HashSet<int>();
    }

    /// <summary>
    /// 获取下一个可用的ID
    /// </summary>
    public int Acquire()
    {
        // 首先尝试从回收的ID中获取
        if (_availableIds.TryDequeue(out int id))
        {
            lock (_lockObject)
            {
                _usedIds.Add(id);
            }
            return id;
        }

        // 分配新ID
        lock (_lockObject)
        {
            if (_nextId > _maxId)
                throw new InvalidOperationException("ID池已耗尽");

            id = _nextId++;
            _usedIds.Add(id);
            return id;
        }
    }

    /// <summary>
    /// 释放ID回池
    /// </summary>
    public void Release(int id)
    {
        if (id < _minId || id > _maxId)
            throw new ArgumentOutOfRangeException(nameof(id), "ID超出池范围");

        lock (_lockObject)
        {
            if (!_usedIds.Contains(id))
                throw new InvalidOperationException($"ID {id} 未被占用或已释放");

            _usedIds.Remove(id);
            _availableIds.Enqueue(id);
        }
    }

    /// <summary>
    /// 当前可用ID数量
    /// </summary>
    public int AvailableCount
    {
        get
        {
            lock (_lockObject)
            {
                return _availableIds.Count + Math.Max(0, _maxId - _nextId + 1);
            }
        }
    }

    /// <summary>
    /// 是否包含指定ID
    /// </summary>
    public bool Contains(int id)
    {
        lock (_lockObject)
        {
            return _usedIds.Contains(id);
        }
    }
}