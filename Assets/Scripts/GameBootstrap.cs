using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

// 이 스크립트를 빈 GameObject에 붙여서 씬 시작 시 서비스 초기화, 종료를 관리
public class GameBootstrap : MonoBehaviour
{
    private CancellationTokenSource _cts = null!;

    private async void Awake()
    {
        _cts = new CancellationTokenSource();

        // 레지스트리에 서비스 등록
        var locator = ServiceLocator.Instance;
        // ClearAll는 에디터에서 재실행 시 이전 상태 정리에 유용
        locator.ClearAll();

        locator.Register<ILoggingService>(new ConsoleLoggingService());
        locator.Register<IDataService>(new InMemoryDataService());

        try
        {
            // 비동기 초기화. Unity의 Start/Update는 계속 실행되므로 ConfigureAwait(false) 사용은 주의.
            await locator.InitializeAllAsync(_cts.Token);
            Debug.Log("All services initialized.");
        }
        catch (OperationCanceledException)
        {
            Debug.LogWarning("Service initialization canceled.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Service initialization failed: {ex}");
        }
    }

    private async void OnDestroy()
    {
        // 게임 오브젝트가 파괴될 때 서비스 정리
        _cts.Cancel();

        try
        {
            await ServiceLocator.Instance.ShutdownAllAsync(CancellationToken.None);
            Debug.Log("All services shutdown.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Service shutdown failed: {ex}");
        }
        finally
        {
            ServiceLocator.Instance.ClearAll();
            _cts.Dispose();
        }
    }
}
