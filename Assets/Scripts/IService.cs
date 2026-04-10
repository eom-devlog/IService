using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public interface IService
{
    // 초기화: 필요한 리소스를 로드하거나 연결을 수립.
    Task InitializeAsync(CancellationToken ct = default);

    // 정리: 연결 해제, 리소스 해제.
    Task ShutdownAsync(CancellationToken ct = default);
}

// 타입 안전한 조회를 위한 제네릭 마커(선택적)
public interface IService<TSelf> : IService where TSelf : IService { }



//레지스트리
public sealed class ServiceLocator : IDisposable
{
    // 등록된 서비스 인스턴스(타입 -> Lazy<Task<IService>> 로 초기화/초기화중 추적)
    private readonly ConcurrentDictionary<Type, IService> _services = new();
    private readonly ReaderWriterLockSlim _lock = new();

    // 테스트/런타임 오버라이드(임시 교체) 지원
    private readonly ConcurrentDictionary<Type, IService> _overrides = new();

    // 싱글톤 인스턴스 (원하면 전역으로 쓰거나 DI 컨테이너로 대체)
    public static ServiceLocator Instance { get; } = new ServiceLocator();

    private ServiceLocator() { }

    // 등록: 이미 존재하면 예외 또는 무시로 설계 가능
    public void Register<T>(T service) where T : class, IService
    {
        if (service == null) throw new ArgumentNullException(nameof(service));
        var type = typeof(T);

        _lock.EnterWriteLock();
        try
        {
            if (_services.ContainsKey(type))
                throw new InvalidOperationException($"Service {type} already registered.");

            _services[type] = service;
        }
        finally { _lock.ExitWriteLock(); }
    }

    // 오버라이드 등록(테스트용, 런타임 임시 교체)
    public void Override<T>(T service) where T : class, IService
    {
        _overrides[typeof(T)] = service ?? throw new ArgumentNullException(nameof(service));
    }

    // 오버라이드 제거
    public void RemoveOverride<T>() where T : class, IService
    {
        _overrides.TryRemove(typeof(T), out _);
    }

    // 조회: 우선적으로 오버라이드 확인 -> 등록된 인스턴스 반환
    public T Resolve<T>() where T : class, IService
    {
        var type = typeof(T);
        if (_overrides.TryGetValue(type, out var ovr)) return ovr as T;

        _lock.EnterReadLock();
        try
        {
            if (_services.TryGetValue(type, out var svc)) return svc as T;
        }
        finally { _lock.ExitReadLock(); }

        throw new InvalidOperationException($"Service {type} not registered.");
    }

    // 안전 조회: null 반환
    public T? TryResolve<T>() where T : class, IService
    {
        var type = typeof(T);
        if (_overrides.TryGetValue(type, out var ovr)) return ovr as T;

        _lock.EnterReadLock();
        try
        {
            _services.TryGetValue(type, out var svc);
            return svc as T;
        }
        finally { _lock.ExitReadLock(); }
    }

    // 전체 초기화 (예: 게임 시작 시 모든 서비스 초기화)
    public async Task InitializeAllAsync(CancellationToken ct = default)
    {
        // 복사하여 잠금시간 최소화
        IService[] services;
        _lock.EnterReadLock();
        try { services = _services.Values.ToArray(); }
        finally { _lock.ExitReadLock(); }

        foreach (var s in services)
        {
            await s.InitializeAsync(ct).ConfigureAwait(false);
        }
    }

    // 전체 정리 (예: 게임 종료 시)
    public async Task ShutdownAllAsync(CancellationToken ct = default)
    {
        IService[] services;
        _lock.EnterReadLock();
        try { services = _services.Values.ToArray(); }
        finally { _lock.ExitReadLock(); }

        // 안전하게 역순으로 종료(의존성 있는 경우)
        for (int i = services.Length - 1; i >= 0; i--)
        {
            await services[i].ShutdownAsync(ct).ConfigureAwait(false);
        }
    }

    // 테스트 등에서 레지스트리 전체 재설정(주의: 실제 런타임에서는 신중히 사용)
    public void ClearAll()
    {
        _lock.EnterWriteLock();
        try
        {
            _services.Clear();
            _overrides.Clear();
        }
        finally { _lock.ExitWriteLock(); }
    }

    public void Dispose()
    {
        _lock?.Dispose();
    }
}
