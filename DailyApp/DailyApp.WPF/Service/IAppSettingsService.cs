using System;

namespace DailyApp.WPF.Service
{
    /// <summary>
    /// 本地客户端配置服务接口（持久化 API 基址等设置）
    /// </summary>
    internal interface IAppSettingsService
    {
        /// <summary>
        /// 默认后端 API 基址
        /// </summary>
        string DefaultApiBaseUrl { get; }

        /// <summary>
        /// 当前生效的后端 API 基址（保证以 / 结尾）
        /// </summary>
        string ApiBaseUrl { get; }

        /// <summary>
        /// 配置文件完整路径（位于可执行文件同目录下的 client-settings.json）
        /// </summary>
        string SettingsFilePath { get; }

        /// <summary>
        /// 启动加载配置时的警告信息（无警告时为 null）
        /// </summary>
        string? LastLoadWarning { get; }

        /// <summary>
        /// 当 API 基址发生变更并成功应用时触发
        /// </summary>
        event Action<string>? ApiBaseUrlChanged;

        /// <summary>
        /// 校验并规范化后端 API 基址
        /// </summary>
        bool TryNormalizeApiBaseUrl(string? input, out string normalizedUrl, out string errorMessage);

        /// <summary>
        /// 校验、规范化并持久化保存 API 基址
        /// </summary>
        bool SaveApiBaseUrl(string input, out string normalizedUrl, out string message);

        /// <summary>
        /// 恢复默认 API 基址并持久化保存
        /// </summary>
        bool ResetToDefault(out string message);
    }
}
