using UnityEngine;

public class GameManager : MonoBehaviour
{
    private ILoggingService? _logger;
    private IDataService? _dataService;

    private void Start()
    {
        // 런타임에 서비스가 반드시 등록되어 있다고 가정. 안전하게 TryResolve 사용 가능.
        _logger = ServiceLocator.Instance.TryResolve<ILoggingService>();
        _dataService = ServiceLocator.Instance.TryResolve<IDataService>();

        _logger?.Log("PlayerController started");
    }

    private async void OnApplicationQuit()
    {
        if (_dataService != null)
        {
            await _dataService.SaveAsync("last_exit", System.DateTime.UtcNow.ToString("o"));
            _logger?.Log("Saved last exit time");
        }
    }
}
