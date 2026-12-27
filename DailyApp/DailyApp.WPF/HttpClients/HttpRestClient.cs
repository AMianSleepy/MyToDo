using DailyApp.WPF.Service;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RestSharp;
using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;

namespace DailyApp.WPF.HttpClients
{
    /// <summary>
    /// 调用 Api 的封装类
    /// 作用：根据传入的 ApiRequest 生成并发送 HTTP 请求，返回统一的 ApiResponse
    /// </summary>
    internal class HttpRestClient
    {
        private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(4);

        // 专用于连接探测的共享 HttpClient，配合每次调用独立的 CancellationTokenSource 控制超时
        private static readonly HttpClient ProbeHttpClient = new()
        {
            Timeout = Timeout.InfiniteTimeSpan
        };

        private readonly IAppSettingsService _settingsService;
        private readonly object _clientLock = new();
        private RestClient _client;
        private string _clientBaseUrl;

        public HttpRestClient(IAppSettingsService settingsService)
        {
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _clientBaseUrl = _settingsService.ApiBaseUrl;
            _client = new RestClient(new Uri(_clientBaseUrl, UriKind.Absolute));
        }

        private RestClient GetClientForCurrentBaseUrl()
        {
            string currentBaseUrl = _settingsService.ApiBaseUrl;

            lock (_clientLock)
            {
                if (!string.Equals(_clientBaseUrl, currentBaseUrl, StringComparison.Ordinal))
                {
                    _clientBaseUrl = currentBaseUrl;
                    _client = new RestClient(new Uri(currentBaseUrl, UriKind.Absolute));
                }

                return _client;
            }
        }

        /// <summary>
        /// 执行请求
        /// </summary>
        /// <param name="apiRequest">请求数据（包含：Route、Method、Parameters、ContentType）</param>
        /// <returns>统一封装的响应对象 ApiResponse</returns>
        public ApiResponse Execute(ApiRequest apiRequest)
        {
            string route = (apiRequest.Route ?? string.Empty).TrimStart('/');
            RestRequest request = new RestRequest(route, apiRequest.Method);

            // 判断当前请求方法是否需要携带请求体（只有 POST / PUT / PATCH 常规携带 Body）
            bool hasBody = apiRequest.Method == Method.POST ||
                           apiRequest.Method == Method.PUT ||
                           apiRequest.Method == Method.PATCH;

            // 如果是需要请求体的方法并且有参数，才序列化为 JSON 加入请求体
            if (hasBody && apiRequest.Parameters != null)
            {
                request.AddHeader("Content-Type", "application/json");
                request.AddJsonBody(apiRequest.Parameters);
            }

            // 按当前配置获取对应的不可变 BaseUrl RestClient（线程安全，不再在每次调用时修改 Client.BaseUrl）
            RestClient client = GetClientForCurrentBaseUrl();
            var res = client.Execute(request);

            // 如果状态码是 200(OK) 或 201(Created)，认为成功，反序列化为 ApiResponse 返回
            if (res.StatusCode == HttpStatusCode.OK || res.StatusCode == HttpStatusCode.Created)
            {
                try
                {
                    var apiResponse = JsonConvert.DeserializeObject<ApiResponse>(res.Content ?? string.Empty);
                    if (apiResponse != null)
                    {
                        return apiResponse;
                    }

                    return new ApiResponse
                    {
                        ResultCode = -99,
                        Msg = "请求失败：服务端返回了空响应。"
                    };
                }
                catch (JsonException ex)
                {
                    return new ApiResponse
                    {
                        ResultCode = -99,
                        Msg = $"请求失败：响应 JSON 解析错误（{ex.Message}）。"
                    };
                }
            }
            else
            {
                string detail = string.IsNullOrWhiteSpace(res.ErrorMessage)
                    ? $"请求失败，状态码：{res.StatusCode}"
                    : $"请求失败，状态码：{res.StatusCode}（{res.ErrorMessage}）";

                return new ApiResponse
                {
                    ResultCode = -99,
                    Msg = detail
                };
            }
        }

        /// <summary>
        /// 异步探测候选后端 API 地址的连通性与服务身份（调用 GET {normalizedBaseUrl}Health）
        /// </summary>
        public async Task<ApiResponse> TestConnectionAsync(string candidateBaseUrl, CancellationToken cancellationToken = default)
        {
            if (!_settingsService.TryNormalizeApiBaseUrl(candidateBaseUrl, out string normalizedBaseUrl, out string validationError))
            {
                return new ApiResponse
                {
                    ResultCode = -1,
                    Msg = validationError
                };
            }

            Uri healthUri = new Uri(new Uri(normalizedBaseUrl, UriKind.Absolute), "Health");
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(ProbeTimeout);

            var stopwatch = Stopwatch.StartNew();
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, healthUri);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                using HttpResponseMessage response = await ProbeHttpClient
                    .SendAsync(request, HttpCompletionOption.ResponseContentRead, timeoutCts.Token)
                    .ConfigureAwait(false);

                stopwatch.Stop();

                if (response.StatusCode != HttpStatusCode.OK)
                {
                    string statusMsg = response.StatusCode == HttpStatusCode.NotFound
                        ? "连接失败：HTTP 404（请检查地址是否包含正确的 /api/ 路径）"
                        : $"连接失败：HTTP {(int)response.StatusCode} {response.ReasonPhrase}";

                    return new ApiResponse
                    {
                        ResultCode = -1,
                        Msg = statusMsg
                    };
                }

                string content = await response.Content.ReadAsStringAsync(timeoutCts.Token).ConfigureAwait(false);
                ApiResponse? apiResponse;
                try
                {
                    apiResponse = JsonConvert.DeserializeObject<ApiResponse>(content);
                }
                catch (JsonException)
                {
                    return new ApiResponse
                    {
                        ResultCode = -1,
                        Msg = "地址可达，但响应不是 DailyApp.Api 服务"
                    };
                }

                if (apiResponse == null || apiResponse.ResultCode != 1)
                {
                    return new ApiResponse
                    {
                        ResultCode = -1,
                        Msg = "地址可达，但响应不是 DailyApp.Api 服务"
                    };
                }

                if (apiResponse.ResultData is JObject dataObj)
                {
                    string? service = dataObj.GetValue("service", StringComparison.OrdinalIgnoreCase)?.ToString();
                    if (!string.IsNullOrEmpty(service) &&
                        !string.Equals(service, "DailyApp.Api", StringComparison.OrdinalIgnoreCase))
                    {
                        return new ApiResponse
                        {
                            ResultCode = -1,
                            Msg = "地址可达，但响应不是 DailyApp.Api 服务"
                        };
                    }
                }

                return new ApiResponse
                {
                    ResultCode = 1,
                    Msg = $"连接成功（{stopwatch.ElapsedMilliseconds} ms）：{healthUri}",
                    ResultData = apiResponse.ResultData
                };
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return new ApiResponse
                {
                    ResultCode = -1,
                    Msg = "连接超时（4 秒内未响应），请检查服务器地址或网络。"
                };
            }
            catch (OperationCanceledException)
            {
                return new ApiResponse
                {
                    ResultCode = -1,
                    Msg = "已取消连接测试。"
                };
            }
            catch (HttpRequestException ex)
            {
                return new ApiResponse
                {
                    ResultCode = -1,
                    Msg = FormatHttpRequestError(ex)
                };
            }
            catch (Exception ex)
            {
                return new ApiResponse
                {
                    ResultCode = -1,
                    Msg = $"连接测试失败：{ex.Message}"
                };
            }
        }

        private static string FormatHttpRequestError(HttpRequestException ex)
        {
            if (FindInnerException<AuthenticationException>(ex) != null)
            {
                return "HTTPS 证书校验失败，请检查服务端证书是否受信任，或改用 HTTP 地址。";
            }

            SocketException? socketEx = FindInnerException<SocketException>(ex);
            if (socketEx != null)
            {
                return socketEx.SocketErrorCode switch
                {
                    SocketError.ConnectionRefused => "连接被拒绝，请确认后端服务已启动且端口正确。",
                    SocketError.HostNotFound => "无法解析主机名，请检查服务器地址是否正确。",
                    SocketError.TimedOut => "网络连接超时，请检查防火墙或网络连通性。",
                    SocketError.NetworkUnreachable => "网络不可达，请检查本机网络连接。",
                    _ => $"网络连接失败（{socketEx.SocketErrorCode}）：{socketEx.Message}"
                };
            }

            return $"网络请求失败：{ex.Message}";
        }

        private static T? FindInnerException<T>(Exception ex) where T : Exception
        {
            Exception? current = ex;
            while (current != null)
            {
                if (current is T matched)
                {
                    return matched;
                }
                current = current.InnerException;
            }
            return null;
        }
    }
}
