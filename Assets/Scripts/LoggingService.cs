using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

// 로깅 서비스
public interface ILoggingService : IService
{
    void Log(string message);
}

public class ConsoleLoggingService : ILoggingService
{
    private bool _initialized;
    public Task InitializeAsync(CancellationToken ct = default)
    {
        _initialized = true;
        Debug.Log("[Logging] Initialized");
        return Task.CompletedTask;
    }

    public Task ShutdownAsync(CancellationToken ct = default)
    {
        _initialized = false;
        Debug.Log("[Logging] Shutdown");
        return Task.CompletedTask;
    }

    public void Log(string message)
    {
        if (!_initialized) Debug.LogWarning("Logging service not initialized.");
        Debug.Log($"[LOG] {message}");
    }
}