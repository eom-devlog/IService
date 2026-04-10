using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public interface IDataService : IService
{
    Task SaveAsync(string key, string value);
    Task<string?> LoadAsync(string key);
}

public class InMemoryDataService : IDataService
{
    private ConcurrentDictionary<string, string> _store = new();
    private bool _initialized;

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await Task.Delay(10, ct).ConfigureAwait(false); // 시뮬레이션
        _initialized = true;
        Debug.Log("[Data] Initialized");
    }

    public Task ShutdownAsync(CancellationToken ct = default)
    {
        _initialized = false;
        Debug.Log("[Data] Shutdown");
        return Task.CompletedTask;
    }

    public Task SaveAsync(string key, string value)
    {
        if (!_initialized) throw new InvalidOperationException("DataService not initialized.");
        _store[key] = value;
        return Task.CompletedTask;
    }

    public Task<string?> LoadAsync(string key)
    {
        _store.TryGetValue(key, out var v);
        return Task.FromResult<string?>(v);
    }
}