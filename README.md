# DailyApp（MyToDo）

[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4.svg)](https://dotnet.microsoft.com/download)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE.txt)
[![Platform](https://img.shields.io/badge/API-Cross--Platform%20%7C%20WPF-Windows-lightgrey.svg)](https://dotnet.microsoft.com/)

基于 **WPF + Prism MVVM + Material Design** 客户端与 **ASP.NET Core Web API + EF Core (SQL Server)** 后端的日常待办与备忘录管理学习型项目。前端直接调用后端 API，无离线静态数据模式。

## 功能概览

- **登录、注册与服务器配置（`LoginUC`）**：启动时弹出 3 页滑块对话框——登录（`GET /api/Account/Login`，支持回车提交；取消或关闭直接退出进程）、注册（`POST /api/Account/Reg`，校验非空、密码一致且不少于 4 位）、服务器设置（点右上角齿轮进入，支持测试连接、保存与恢复默认地址）。「忘记密码」目前为占位文本。
- **首页（`HomeUC`）**：展示登录用户名与日期、4 张统计卡片（汇总、已完成、完成比例、备忘录，支持点击跳转；「已完成」带筛选参数），并提供待办/备忘录的对话框新增、双击编辑及待办状态开关。
- **待办事项与备忘录（`WaitUC` / `MemoUC`）**：提供页内标题搜索（待办页另含全部/待办/已完成筛选），右上角按钮打开右侧抽屉新增；卡片菜单目前仅提供**删除**（编辑位于首页 `HomeUC`）。
- **外观与系统设置（`SettingsUC`）**：`PersonalUC` 支持浅色/深色主题与 Material Design 主色板切换（暂未持久化）；`SysSetUC` 与登录页复用同一套后端地址配置面板；`AboutUsUC` 为静态信息页。

## 快速开始

### 环境要求

- **后端（`DailyApp.Api`）**：.NET 8.0 SDK（跨平台，Windows / Linux / macOS / Docker 均可）与 **SQL Server 2019+**（必需）。
- **前端（`DailyApp.WPF`）**：**仅 Windows 10+** 与 .NET 8.0 SDK（含 Windows Desktop Runtime）。
- **解决方案文件（`.slnx`）**：在 Visual Studio 中打开需 **VS 2022 17.13+**，用 `dotnet` CLI 操作 `.slnx` 需 .NET 9+ SDK；直接指定 `.csproj` 运行仅需 .NET 8.0 SDK。

### 1. 配置数据库连接字符串

`DailyApp/DailyApp.Api/appsettings.json` 中键名为 `ConnStr`，默认使用 Windows 集成认证模板：

```text
Server=.;Database=DailyApp;Trusted_Connection=True;TrustServerCertificate=True;
```

使用 SQL 账号密码、远程库或容器环境时，建议在本地覆盖，**不要将真实密码提交到 Git**：

```bash
# 方式 A：.NET User Secrets（推荐本地开发）
dotnet user-secrets init --project DailyApp/DailyApp.Api
dotnet user-secrets set "ConnectionStrings:ConnStr" "Server=localhost,1433;Database=DailyApp;User Id=your_user;Password=your_password;TrustServerCertificate=True;" --project DailyApp/DailyApp.Api

# 方式 B：环境变量（推荐容器/部署，双下划线表示层级）
export ConnectionStrings__ConnStr="Server=db,1433;Database=DailyApp;User Id=your_user;Password=your_password;TrustServerCertificate=True;"
```

也可在本地 `appsettings.Development.json` 中覆盖（注意该文件受 Git 跟踪，提交前请检查）。

### 2. 应用数据库迁移

工具清单位于 `DailyApp/DailyApp.Api/.config/dotnet-tools.json`（锁定 `dotnet-ef 8.0.0`，`rollForward: false`），**请在该项目目录下执行**：

```bash
cd DailyApp/DailyApp.Api
dotnet tool restore
dotnet ef database update
```

`20251107080455_WaitInfo` 采用幂等 SQL（`IF OBJECT_ID` / `IF COL_LENGTH`），空库和已有库均可安全执行。

### 3. 启动后端 API

```bash
# 从仓库根目录执行
dotnet run --project DailyApp/DailyApp.Api --launch-profile http
```

- 默认地址：`http://localhost:5000`（`IIS Express` 配置为 `http://localhost:10036`，无 HTTPS 配置）
- Swagger UI：`http://localhost:5000/swagger`
- 健康检查：`GET http://localhost:5000/api/Health`

### 4. 启动 WPF 客户端（Windows）

```bash
dotnet run --project DailyApp/DailyApp.WPF
```

客户端默认连接 `http://localhost:5000/api/`。若后端地址或端口不同，点击登录页右上角齿轮图标（或登录后进入「设置 → 系统设置」）修改并测试连接。

## 配置说明

| 配置项 | 位置 / 格式 | 默认值与行为 |
|---|---|---|
| `ConnectionStrings:ConnStr` | `appsettings.json`、`user-secrets` 或环境变量 `ConnectionStrings__ConnStr` | `Server=.;Database=DailyApp;Trusted_Connection=True;TrustServerCertificate=True;` |
| `client-settings.json` | 可执行文件同级目录（`AppContext.BaseDirectory`）：`{ "ApiBaseUrl": "http://localhost:5000/api/" }` | 默认 `http://localhost:5000/api/`；仅允许绝对 `http`/`https` 地址（拒绝查询串与 `#`），自动规范末尾为 `/api/`；点击测试连接会向 `{ApiBaseUrl}Health` 发起 4 秒超时探测并校验 `service == "DailyApp.Api"`。文件缺失或损坏时回退默认值；若安装在只读目录（如 `Program Files`），保存会提示权限错误而不会崩溃 |

## 技术栈与项目结构

- **后端（`DailyApp.Api`，`net8.0`）**：ASP.NET Core Web API、`Microsoft.EntityFrameworkCore.SqlServer 8.0.0`、`AutoMapper 13.0.1`、`Swashbuckle.AspNetCore 6.6.2`。
- **前端（`DailyApp.WPF`，`net8.0-windows7.0`）**：WPF、`Prism.DryIoc 8.1.97`、`MaterialDesignThemes 4.9.0`、`RestSharp 106.15.0`、`Newtonsoft.Json 13.0.3`。

```text
MyToDo/
├── DailyApp/
│   ├── DailyApp.slnx                 # 解决方案（相对路径；CLI 直接指定 .csproj 可从根目录运行）
│   ├── DailyApp.Api/                 # ASP.NET Core Web API（Controllers / DataModel / DTOs / Migrations）
│   │   └── .config/dotnet-tools.json # dotnet-ef 8.0.0 清单（需在 DailyApp/DailyApp.Api/ 下执行）
│   └── DailyApp.WPF/                 # WPF 客户端（Views / ViewModels / Service / HttpClients / DTOs）
├── README.md
├── LICENSE.txt
├── .gitignore
└── .gitattributes
```

> 关键说明：WPF 通过单例 `IAppSettingsService`（`AppSettingsService`）和单例 `HttpRestClient` 管理后端基址，登录页与系统设置页复用 `ServerConfigPanelViewModel`。

<details>
<summary>目录结构演进参考（对齐标准 .NET 仓库布局）</summary>

当前结构保持简洁以便学习；若后续扩展为长期维护或团队协作项目，可逐步演进为：
- 将 `DailyApp.slnx` 与 `.config/dotnet-tools.json` 提升到仓库根目录，方便根目录直接执行 `dotnet build` / `dotnet tool restore`；
- 按 `src/`（`DailyApp.Api`、`DailyApp.WPF`、共享 `DailyApp.Contracts` DTO/枚举库）、`tests/`（xUnit 单元与集成测试）、`docs/`（架构/部署/截图）拆分；
- 补充 `.editorconfig`、`Directory.Build.props`、`global.json` 与 `.github/workflows/` CI。

</details>

<details>
<summary>完整 API 接口参考（15 个接口）</summary>

除健康检查外，控制器使用 `[Route("api/[controller]/[action]")]`，所有业务结果当前均返回 HTTP `200 OK` 并包装为 `{ "resultCode": 1, "msg": "...", "resultData": ... }`。

**`ResultCode` 约定**：`1` 成功 · `-1` 业务校验失败（已注册 / 账号密码错误 / 待办更新删除或备忘录删除 ID 不存在） · `-97` `EditMemo` 备忘录 ID 不存在 · `-98` 受影响行数不为 1（含无变化更新） · `-99` 异常或客户端请求失败。

| 模块 | 方法 | 路由 | 参数 / 请求体 | `resultData` 说明 |
|---|---|---|---|---|
| Health | `GET` | `/api/Health` | 无 | `{ status: "healthy", service: "DailyApp.Api", timestamp }` |
| Account | `POST` | `/api/Account/Reg` | Body: `AccountInfoDTO { name, account, pwd }` | `null` |
| Account | `GET` | `/api/Account/Login` | Query: `account`, `pwd`（客户端传 MD5） | `AccountInfo` 实体（含 `accountId`, `name`, `account`, `pwd`） |
| Wait | `GET` | `/api/Wait/StatWait` | 无 | `StatWaitDTO { totalCount, finishCount, finishPercent }` |
| Wait | `POST` | `/api/Wait/AddWait` | Body: `WaitInfoDTO { waitId, title, content, status }` | `null` |
| Wait | `GET` | `/api/Wait/GetWaiting` | 无 | `WaitInfo[]`（`status == 0`） |
| Wait | `PUT` | `/api/Wait/UpDateStatus` | Body: `WaitInfoDTO { waitId, status }` | `null` |
| Wait | `PUT` | `/api/Wait/UpDateWaitInfo` | Body: `WaitInfoDTO { waitId, title, content, status }` | `null` |
| Wait | `GET` | `/api/Wait/QueryWait` | Query: `title?`, `status?` | `WaitInfoDTO[]` |
| Wait | `DELETE` | `/api/Wait/DelWait` | Query: `waitId` | `null` |
| Memo | `GET` | `/api/Memo/StatMemo` | 无 | `int`（总数） |
| Memo | `POST` | `/api/Memo/AddMemo` | Body: `MemoInfoDTO { memoId, title, content }` | `null` |
| Memo | `GET` | `/api/Memo/QueryMemo` | Query: `title?` | `MemoInfoDTO[]` |
| Memo | `PUT` | `/api/Memo/EditMemo` | Body: `MemoInfoDTO { memoId, title, content }` | `null` |
| Memo | `DELETE` | `/api/Memo/DelMemo` | Query: `memoId` | `null` |

</details>

## 安全与已知限制

> [!WARNING]
> 本项目仅用于**学习与演示**，请勿在完成安全加固前直接部署到生产环境。

- **Git 历史旧密码提醒**：历史提交的 `appsettings.json` 曾包含硬编码 SQL Server `sa` 密码；如果对应数据库实例仍在运行或可达，请立即轮换凭据。
- **无认证授权与数据隔离**：`Program.cs` 未配置 JWT / Cookie 认证与 `[Authorize]`，`WaitInfo`、`MemoInfo` 无 `AccountId` 外键，所有用户共享同一份全局数据且 CRUD 接口可匿名访问。
- **弱登录与密码处理**：`GET /api/Account/Login` 通过明文 HTTP 未编码查询参数传输账号与密码；客户端 `Md5Helper.cs` 使用**无盐 MD5**，后端原样存储并在登录响应中返回包含 `Pwd` 的完整 `AccountInfo` 实体。
- **信息暴露与缺失防护**：`Program.cs` 第 38–39 行在所有环境无条件启用 Swagger UI；`WaitController` / `MemoController` 在 `catch` 中将完整 `ex` 返回到 `Msg`；无 HTTPS 重定向与 CORS 策略。
- **依赖包安全告警**：`AutoMapper 13.0.1` 触发 3 条 `NU1903` 高危漏洞告警（`GHSA-6vhm-j9h7-f9gh`、`GHSA-gpwp-5797-mjff`、`GHSA-rvv3-g6hj-g44x`），建议评估升级。
- **已知运行时缺陷**：
  - 后端使用同步 EF 调用（`QueryMemo` / `QueryWait` / `GetWaiting` 返回未物化 `IQueryable`，`StatWait` 双次 `.ToList()`）；WPF 除登录/注册外均为同步 HTTP 调用，会阻塞 UI 线程。
  - `LoginUCViewModel.cs` 原地覆盖双向绑定的 `Pwd` / `ConfirmPwd`（失败重试导致二次 MD5）；`Reg()` 的 `catch` 块在 `async void` 中盲目重试请求。
  - `HomeUC.xaml` 将 `int Status` 直接绑定至 `ToggleButton.IsChecked`（缺少转换器）；`EditWaitUCViewModel` / `EditMemoUCViewModel` 直接绑定原 DTO 引用（取消不回滚，状态变更对比始终为 `false`）。
  - `StatWaitDTO` 为 `internal` 且判断 `FinishCount == 0` 而非 `TotalCount == 0`（异常数据时可返回 `"Infinity%"`）；`GetWaiting` 未投影 `CreateTime` 导致返回当前时间；查询词未 URL 编码；深色主题下部分页面存在对比度硬编码。
- **历史命名与仓库卫生**：为保持兼容暂保留 `DaliyDbContext.cs`、`AutoMapperSettingscs.cs`、`MemoInfoDTO .cs`（文件名含尾随空格）、`UpDateStatus` / `UpDateWaitInfo`；`DailyApp.Api.http` 仍指向旧模板 `http://localhost:5157/weatherforecast/`；`Images/user.png` 与 `Images/登录.png` 未引用，`login.png`（~1.08 MB）与 `头像.png`（~863 KB）体积偏大。

## 后续计划

- [ ] 接入 JWT / Cookie 认证、`POST` 登录、服务端加盐慢哈希与 `AccountId` 多用户隔离
- [ ] 前后端全面 `async`/`await`、统一 HTTP 状态码与 `ApiResponse<T>`、全局异常处理与 `ILogger`
- [ ] 补全 `WaitUC` / `MemoUC` 编辑与状态切换、主题持久化、深色模式对比度修复与忘记密码流程
- [ ] 补充单元测试、GitHub Actions CI、升级 `AutoMapper` 并清理历史拼写与过期 `.http` 文件

## 许可证

本项目基于 [MIT 许可证](LICENSE.txt) 开源（`Copyright (c) 2025-2026 AMianSleepy`）。
