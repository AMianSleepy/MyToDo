using Newtonsoft.Json;
using System;
using System.IO;
using System.Text;

namespace DailyApp.WPF.Service
{
    /// <summary>
    /// 本地客户端配置服务实现（读写可执行文件同目录下的 client-settings.json）
    /// </summary>
    internal class AppSettingsService : IAppSettingsService
    {
        private const string DefaultUrl = "http://localhost:5000/api/";
        private const string SettingsFileName = "client-settings.json";

        private readonly object _syncRoot = new();
        private string _apiBaseUrl = DefaultUrl;
        private string? _lastLoadWarning;

        public string DefaultApiBaseUrl => DefaultUrl;

        public string SettingsFilePath { get; }

        public string ApiBaseUrl
        {
            get
            {
                lock (_syncRoot)
                {
                    return _apiBaseUrl;
                }
            }
        }

        public string? LastLoadWarning
        {
            get
            {
                lock (_syncRoot)
                {
                    return _lastLoadWarning;
                }
            }
        }

        public event Action<string>? ApiBaseUrlChanged;

        public AppSettingsService()
        {
            SettingsFilePath = Path.Combine(AppContext.BaseDirectory, SettingsFileName);
            LoadSettings();
        }

        public bool TryNormalizeApiBaseUrl(string? input, out string normalizedUrl, out string errorMessage)
        {
            normalizedUrl = string.Empty;
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(input))
            {
                errorMessage = "请输入后端服务器地址。";
                return false;
            }

            string trimmed = input.Trim();

            if (trimmed.Contains('?') || trimmed.Contains('#'))
            {
                errorMessage = "服务器地址不能包含查询参数（?）或锚点（#）。";
                return false;
            }

            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri))
            {
                errorMessage = "请输入完整的地址，例如：http://localhost:5000";
                return false;
            }

            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = "仅支持 http:// 或 https:// 协议。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(uri.Host))
            {
                errorMessage = "服务器地址缺少有效的主机名或 IP。";
                return false;
            }

            if (!string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            {
                errorMessage = "服务器地址不能包含查询参数（?）或锚点（#）。";
                return false;
            }

            string path = uri.AbsolutePath ?? string.Empty;
            string trimmedPath = path.TrimEnd('/');

            string normalizedPath;
            if (string.IsNullOrEmpty(trimmedPath))
            {
                normalizedPath = "/api/";
            }
            else if (trimmedPath.EndsWith("/api", StringComparison.OrdinalIgnoreCase))
            {
                normalizedPath = trimmedPath + "/";
            }
            else
            {
                normalizedPath = trimmedPath + "/api/";
            }

            var builder = new UriBuilder(uri)
            {
                Path = normalizedPath,
                Query = string.Empty,
                Fragment = string.Empty
            };

            normalizedUrl = builder.Uri.AbsoluteUri;
            return true;
        }

        public bool SaveApiBaseUrl(string input, out string normalizedUrl, out string message)
        {
            if (!TryNormalizeApiBaseUrl(input, out normalizedUrl, out string errorMessage))
            {
                message = errorMessage;
                return false;
            }

            if (!TryPersist(normalizedUrl, out string persistError))
            {
                message = persistError;
                return false;
            }

            bool changed;
            lock (_syncRoot)
            {
                changed = !string.Equals(_apiBaseUrl, normalizedUrl, StringComparison.Ordinal);
                _apiBaseUrl = normalizedUrl;
                _lastLoadWarning = null;
            }

            if (changed)
            {
                ApiBaseUrlChanged?.Invoke(normalizedUrl);
            }

            message = $"已保存服务器地址：{normalizedUrl}";
            return true;
        }

        public bool ResetToDefault(out string message)
        {
            if (!TryPersist(DefaultUrl, out string persistError))
            {
                message = persistError;
                return false;
            }

            bool changed;
            lock (_syncRoot)
            {
                changed = !string.Equals(_apiBaseUrl, DefaultUrl, StringComparison.Ordinal);
                _apiBaseUrl = DefaultUrl;
                _lastLoadWarning = null;
            }

            if (changed)
            {
                ApiBaseUrlChanged?.Invoke(DefaultUrl);
            }

            message = $"已恢复默认地址：{DefaultUrl}";
            return true;
        }

        private void LoadSettings()
        {
            if (!File.Exists(SettingsFilePath))
            {
                lock (_syncRoot)
                {
                    _apiBaseUrl = DefaultUrl;
                    _lastLoadWarning = null;
                }
                return;
            }

            try
            {
                string json = File.ReadAllText(SettingsFilePath, Encoding.UTF8);
                ClientSettingsModel? model = JsonConvert.DeserializeObject<ClientSettingsModel>(json);

                if (model == null || string.IsNullOrWhiteSpace(model.ApiBaseUrl))
                {
                    lock (_syncRoot)
                    {
                        _apiBaseUrl = DefaultUrl;
                        _lastLoadWarning = $"配置文件 {SettingsFileName} 缺少有效 ApiBaseUrl，已回退默认地址。";
                    }
                    return;
                }

                if (TryNormalizeApiBaseUrl(model.ApiBaseUrl, out string normalized, out string error))
                {
                    lock (_syncRoot)
                    {
                        _apiBaseUrl = normalized;
                        _lastLoadWarning = null;
                    }
                }
                else
                {
                    lock (_syncRoot)
                    {
                        _apiBaseUrl = DefaultUrl;
                        _lastLoadWarning = $"配置文件 {SettingsFileName} 中的地址无效（{error}），已回退默认地址。";
                    }
                }
            }
            catch (JsonException)
            {
                lock (_syncRoot)
                {
                    _apiBaseUrl = DefaultUrl;
                    _lastLoadWarning = $"配置文件 {SettingsFileName} 格式损坏，已回退默认地址。";
                }
            }
            catch (Exception ex)
            {
                lock (_syncRoot)
                {
                    _apiBaseUrl = DefaultUrl;
                    _lastLoadWarning = $"读取配置文件 {SettingsFileName} 失败（已回退默认地址）：{ex.Message}";
                }
            }
        }

        private bool TryPersist(string apiBaseUrl, out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                string? directory = Path.GetDirectoryName(SettingsFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var model = new ClientSettingsModel
                {
                    ApiBaseUrl = apiBaseUrl
                };

                string json = JsonConvert.SerializeObject(model, Formatting.Indented);
                File.WriteAllText(SettingsFilePath, json, new UTF8Encoding(false));
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                errorMessage = $"无法写入配置文件（无写入权限）：{SettingsFilePath}。请将应用放到可写目录后重试。";
                return false;
            }
            catch (IOException ex)
            {
                errorMessage = $"写入配置文件失败：{ex.Message}";
                return false;
            }
            catch (Exception ex)
            {
                errorMessage = $"保存配置时发生错误：{ex.Message}";
                return false;
            }
        }

        private sealed class ClientSettingsModel
        {
            public string? ApiBaseUrl { get; set; }
        }
    }
}
