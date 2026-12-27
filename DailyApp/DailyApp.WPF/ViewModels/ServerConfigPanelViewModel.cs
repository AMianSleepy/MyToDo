using DailyApp.WPF.HttpClients;
using DailyApp.WPF.Service;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Threading.Tasks;

namespace DailyApp.WPF.ViewModels
{
    /// <summary>
    /// 可复用的后端服务器地址配置视图模型（供 LoginUC 与 SysSetUC 共用）
    /// </summary>
    internal class ServerConfigPanelViewModel : BindableBase
    {
        private readonly IAppSettingsService _settingsService;
        private readonly HttpRestClient _httpRestClient;
        private readonly Action<string>? _notify;

        private string _serverUrl = string.Empty;
        private string _statusMessage = string.Empty;
        private bool _isSuccessStatus;
        private bool _isBusy;
        private string _currentEffectiveUrl = string.Empty;

        public ServerConfigPanelViewModel(
            IAppSettingsService settingsService,
            HttpRestClient httpRestClient,
            Action<string>? notify = null)
        {
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _httpRestClient = httpRestClient ?? throw new ArgumentNullException(nameof(httpRestClient));
            _notify = notify;

            TestConnectionCmd = new DelegateCommand(TestConnection, () => !IsBusy);
            SaveServerUrlCmd = new DelegateCommand(SaveServerUrl, () => !IsBusy);
            ResetDefaultUrlCmd = new DelegateCommand(ResetDefaultUrl, () => !IsBusy);

            ReloadCurrentUrl();
        }

        public string ServerUrl
        {
            get => _serverUrl;
            set => SetProperty(ref _serverUrl, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public bool IsSuccessStatus
        {
            get => _isSuccessStatus;
            set => SetProperty(ref _isSuccessStatus, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    RaisePropertyChanged(nameof(IsNotBusy));
                    TestConnectionCmd.RaiseCanExecuteChanged();
                    SaveServerUrlCmd.RaiseCanExecuteChanged();
                    ResetDefaultUrlCmd.RaiseCanExecuteChanged();
                }
            }
        }

        public bool IsNotBusy => !IsBusy;

        public string CurrentEffectiveUrl
        {
            get => _currentEffectiveUrl;
            set => SetProperty(ref _currentEffectiveUrl, value);
        }

        public string SettingsFilePath => _settingsService.SettingsFilePath;

        public string DefaultApiBaseUrl => _settingsService.DefaultApiBaseUrl;

        public DelegateCommand TestConnectionCmd { get; }

        public DelegateCommand SaveServerUrlCmd { get; }

        public DelegateCommand ResetDefaultUrlCmd { get; }

        public void ReloadCurrentUrl()
        {
            string current = _settingsService.ApiBaseUrl;
            CurrentEffectiveUrl = current;
            ServerUrl = current;

            if (!string.IsNullOrWhiteSpace(_settingsService.LastLoadWarning))
            {
                IsSuccessStatus = false;
                StatusMessage = _settingsService.LastLoadWarning;
            }
            else
            {
                StatusMessage = string.Empty;
            }
        }

        private async void TestConnection()
        {
            if (IsBusy)
            {
                return;
            }

            if (!_settingsService.TryNormalizeApiBaseUrl(ServerUrl, out _, out string validationError))
            {
                IsSuccessStatus = false;
                StatusMessage = validationError;
                _notify?.Invoke(validationError);
                return;
            }

            IsBusy = true;
            IsSuccessStatus = false;
            StatusMessage = "正在测试连接...";

            try
            {
                ApiResponse response = await _httpRestClient.TestConnectionAsync(ServerUrl);
                IsSuccessStatus = response.ResultCode == 1;
                StatusMessage = response.Msg ?? (IsSuccessStatus ? "连接成功。" : "连接失败。");
                _notify?.Invoke(StatusMessage);
            }
            catch (Exception ex)
            {
                IsSuccessStatus = false;
                StatusMessage = $"连接测试发生异常：{ex.Message}";
                _notify?.Invoke(StatusMessage);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void SaveServerUrl()
        {
            if (IsBusy)
            {
                return;
            }

            bool ok = _settingsService.SaveApiBaseUrl(ServerUrl, out string normalizedUrl, out string message);
            IsSuccessStatus = ok;
            StatusMessage = message;

            if (ok)
            {
                ServerUrl = normalizedUrl;
                CurrentEffectiveUrl = normalizedUrl;
            }

            _notify?.Invoke(message);
        }

        private void ResetDefaultUrl()
        {
            if (IsBusy)
            {
                return;
            }

            bool ok = _settingsService.ResetToDefault(out string message);
            IsSuccessStatus = ok;
            StatusMessage = message;

            if (ok)
            {
                string current = _settingsService.ApiBaseUrl;
                ServerUrl = current;
                CurrentEffectiveUrl = current;
            }

            _notify?.Invoke(message);
        }
    }
}
