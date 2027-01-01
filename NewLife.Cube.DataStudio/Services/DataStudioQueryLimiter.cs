using System.Collections.Concurrent;
using NewLife.Model;
using NewLife.Remoting;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>数据工坊查询限流与并发保护。进程内令牌窗口，适合单实例部署</summary>
public static class DataStudioQueryLimiter
{
    /// <summary>每用户每分钟最大查询次数。设为 0 表示不限制</summary>
    public static Int32 PerUserPerMinute { get; set; } = 120;

    /// <summary>每条查询最大并发数。设为 0 表示不限制</summary>
    public static Int32 MaxConcurrentPerQuery { get; set; } = 4;

    private static readonly ConcurrentDictionary<String, Window> _windows = new();
    private static readonly ConcurrentDictionary<Int32, SemaphoreSlim> _semaphores = new();

    /// <summary>获取查询执行租约，退出时释放</summary>
    /// <param name="user">当前用户</param>
    /// <param name="queryId">查询编号</param>
    /// <returns>可释放租约</returns>
    public static IDisposable Acquire(IManageUser? user, Int32 queryId)
    {
        SemaphoreSlim? semaphore = null;
        if (MaxConcurrentPerQuery > 0)
        {
            semaphore = _semaphores.GetOrAdd(queryId, _ => new SemaphoreSlim(MaxConcurrentPerQuery, MaxConcurrentPerQuery));
            if (!semaphore.Wait(0))
                throw new ApiException(429, "Too many concurrent requests for this query. Please try again later.");
        }

        var key = (user?.Id ?? 0).ToString();
        var window = _windows.GetOrAdd(key, _ => new Window());
        if (!window.TryAcquire(PerUserPerMinute))
        {
            semaphore?.Release();
            throw new ApiException(429, "Query rate limit exceeded. Please try again later.");
        }

        return new Lease(semaphore);
    }

    /// <summary>清空限流窗口与并发信号量，主要供测试使用</summary>
    public static void Reset()
    {
        _windows.Clear();
        foreach (var item in _semaphores) item.Value.Dispose();
        _semaphores.Clear();
    }

    private sealed class Lease : IDisposable
    {
        private SemaphoreSlim? _semaphore;

        public Lease(SemaphoreSlim? semaphore) => _semaphore = semaphore;

        public void Dispose()
        {
            var semaphore = Interlocked.Exchange(ref _semaphore, null);
            semaphore?.Release();
        }
    }

    private sealed class Window
    {
        private readonly Object _lock = new();
        private readonly Queue<DateTime> _items = new();

        public Boolean TryAcquire(Int32 limit)
        {
            if (limit <= 0) return true;

            lock (_lock)
            {
                var now = DateTime.Now;
                var threshold = now.AddMinutes(-1);
                while (_items.Count > 0 && _items.Peek() < threshold) _items.Dequeue();
                if (_items.Count >= limit) return false;

                _items.Enqueue(now);
                return true;
            }
        }
    }
}
