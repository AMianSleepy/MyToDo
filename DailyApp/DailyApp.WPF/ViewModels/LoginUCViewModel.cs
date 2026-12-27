using DailyApp.WPF.DTOs;
using DailyApp.WPF.HttpClients;
using DailyApp.WPF.Service;
using Newtonsoft.Json;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace DailyApp.WPF.ViewModels
{
    /// <summary>
    /// 登录视图模型
    /// </summary>
    class LoginUCViewModel : BindableBase,IDialogAware// 实现对话框服务的接口
    {
        public string Title { get; set; } = "DailyApp Login";

        public event Action<IDialogResult> RequestClose;

        private readonly HttpRestClient HttpRestClient;

        private readonly IEventAggregator Aggregator;

        private readonly IAppSettingsService AppSettingsService;

        /// <summary>
        /// 登录命令
        /// </summary>
        public DelegateCommand LoginCmm { get; set; }

        /// <summary>
        /// 服务器地址配置视图模型
        /// </summary>
        public ServerConfigPanelViewModel ServerConfig { get; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public LoginUCViewModel(HttpRestClient _HttpRestClient, IEventAggregator _Aggregator, IAppSettingsService _AppSettingsService)
        {
            // 登录命令
            LoginCmm = new DelegateCommand(Login);

            // 显示注册内容命令
            ShowRegInfoCmm = new DelegateCommand(ShowRegInfo);
            // 显示登录内容命令
            ShowLoginInfoCmm = new DelegateCommand(ShowLoginInfo);
            // 显示服务器设置命令
            ShowServerSetInfoCmm = new DelegateCommand(ShowServerSetInfo);
            // 注册命令
            RegCmm = new DelegateCommand(Reg);
            // 实例化注册信息
            AccountInfoDTO = new AccountInfoDTO();
            // 请求client
            HttpRestClient = _HttpRestClient;
            // 发布订阅
            Aggregator = _Aggregator;
            // 配置服务
            AppSettingsService = _AppSettingsService;
            // 服务器配置子视图模型（复用 MsgEvent Snackbar 提示）
            ServerConfig = new ServerConfigPanelViewModel(_AppSettingsService, _HttpRestClient, msg =>
            {
                Aggregator.GetEvent<MsgEvents.MsgEvent>().Publish(msg);
            });
        }

        /// <summary>
        /// 登录方法
        /// </summary>
        private async void Login()
        {
            // 此处测试传入的Password
            //string testInput = Pwd;

            if (string.IsNullOrEmpty(Account) || string.IsNullOrEmpty(Pwd))
            {
                Aggregator.GetEvent<MsgEvents.MsgEvent>().Publish("登录信息不全！");
                return;
            }

            Pwd = Md5Helper.GetMd5(Pwd);


            // 调用Api
            ApiRequest apiRequest = new()
            {
                Method = RestSharp.Method.GET,
                //控制器名/方法名
                Route = $"Account/Login?account={Account}&pwd={Pwd}"
            };

            try
            {
                // 异步调用 API
                ApiResponse response = await Task.Run(() => HttpRestClient.Execute(apiRequest));

                if (response.ResultCode == 1)
                {
                    // 将json格式反序列化成对象
                    AccountInfoDTO accountInfoDTO = JsonConvert.DeserializeObject<AccountInfoDTO>(response.ResultData.ToString());

                    // 通过对话框将参数从登录界面传至主界面
                    DialogParameters pairs = new();
                    pairs.Add("LoginName", accountInfoDTO.Name);

                    RequestClose?.Invoke(new DialogResult(ButtonResult.OK, pairs));
                }
                else
                {
                    Aggregator.GetEvent<MsgEvents.MsgEvent>().Publish("登录失败！");
                }
            }
            catch (Exception ex)
            {
                Aggregator.GetEvent<MsgEvents.MsgEvent>().Publish($"登录时发生错误：{ex.Message}");
            }

        }

        #region 注册
        // 注册命令
        public DelegateCommand RegCmm { get; set; }
        /// <summary>
        /// 注册方法
        /// </summary>
        private async void Reg()
        {
            if (string.IsNullOrEmpty(AccountInfoDTO.Name) || string.IsNullOrEmpty(AccountInfoDTO.Account) || string.IsNullOrEmpty(AccountInfoDTO.Pwd) || string.IsNullOrEmpty(AccountInfoDTO.ConfirmPwd))
            {
                Aggregator.GetEvent<MsgEvents.MsgEvent>().Publish("注册信息不全！");
                //MessageBox.Show("注册信息不全！", "警告！");
                return;
            }
            else if (AccountInfoDTO.Pwd != AccountInfoDTO.ConfirmPwd)
            {
                Aggregator.GetEvent<MsgEvents.MsgEvent>().Publish("两次输入密码不一致！");
                //MessageBox.Show("两次输入密码不一致！", "警告！");
                return;
            }
            else if (AccountInfoDTO.Pwd.Length < 4)
            {
                Aggregator.GetEvent<MsgEvents.MsgEvent>().Publish("密码长度小于4！");
                //MessageBox.Show("密码长度小于4！", "警告！");
                return;
            }

            // 调用Api
            ApiRequest apiRequest = new ApiRequest();
            apiRequest.Method = RestSharp.Method.POST;
            apiRequest.Route = "Account/Reg";

            // 密码处理
            AccountInfoDTO.Pwd = Md5Helper.GetMd5(AccountInfoDTO.Pwd);
            AccountInfoDTO.ConfirmPwd = Md5Helper.GetMd5(AccountInfoDTO.ConfirmPwd);

            apiRequest.Parameters = AccountInfoDTO;

            try
            {
                ApiResponse response = await Task.Run(() => HttpRestClient.Execute(apiRequest));// 请求API
                if (response.ResultCode == 1)
                {
                    Aggregator.GetEvent<MsgEvents.MsgEvent>().Publish(response.Msg);
                    //MessageBox.Show(response.Msg);
                    SelectedIndex = 0;// 切换到登陆
                }
                else
                {
                    Aggregator.GetEvent<MsgEvents.MsgEvent>().Publish(response.Msg);
                    //MessageBox.Show(response.Msg);
                }
            }
            catch (Exception)
            {
                await Task.Run(() => HttpRestClient.Execute(apiRequest));
            }
        }

        /// <summary>
        /// 注册信息
        /// </summary>
        private AccountInfoDTO _AccountInfoDTO;
        /// <summary>
        /// 注册信息
        /// </summary>
        public AccountInfoDTO AccountInfoDTO
        {
            get { return _AccountInfoDTO; }
            set
            {
                _AccountInfoDTO = value;
                RaisePropertyChanged();
            }
        }
        #endregion

        #region 登录信息
        /// <summary>
        /// 账号
        /// </summary>
        private string _Account;
        /// <summary>
        /// 账号
        /// </summary>
        public string Account
        {
            get { return _Account; }
            set 
            {
                _Account = value;
                RaisePropertyChanged();
            }
        }
        /// <summary>
        /// 密码
        /// </summary>
        private string _Pwd;
        /// <summary>
        /// 密码
        /// </summary>
        public string Pwd
        {
            get { return _Pwd; }
            set
            {
                _Pwd = value;
                RaisePropertyChanged();
            }
        }
        #endregion

        /// <summary>
        /// 是否能够关闭对话框
        /// </summary>
        /// <returns></returns>
        public bool CanCloseDialog()
        {
            return true;
        }

        public void OnDialogClosed()
        {
            
        }

        public void OnDialogOpened(IDialogParameters parameters)
        {
            if (!string.IsNullOrWhiteSpace(AppSettingsService.LastLoadWarning))
            {
                Aggregator.GetEvent<MsgEvents.MsgEvent>().Publish(AppSettingsService.LastLoadWarning);
            }
        }

        #region 显示内容的索引
        /// <summary>
        /// 显示内容的索引
        /// </summary>
        private int _SelectedIndex;
        /// <summary>
        /// 显示内容的索引
        /// </summary>
        public int SelectedIndex
        {
            get { return _SelectedIndex; }
            set 
            { 
                _SelectedIndex = value;
                RaisePropertyChanged();
            }
        }

        /// <summary>
        /// 显示注册信息
        /// </summary>
        public DelegateCommand ShowRegInfoCmm { get; set; }
        /// <summary>
        /// 显示注册信息
        /// </summary>
        private void ShowRegInfo()
        {
            SelectedIndex = 1;
        }

        /// <summary>
        /// 显示登录信息
        /// </summary>
        public DelegateCommand ShowLoginInfoCmm { get; set; }
        /// <summary>
        /// 显示登录信息
        /// </summary>
        private void ShowLoginInfo()
        {
            SelectedIndex = 0;
        }

        /// <summary>
        /// 显示服务器设置命令
        /// </summary>
        public DelegateCommand ShowServerSetInfoCmm { get; set; }
        /// <summary>
        /// 显示服务器设置
        /// </summary>
        private void ShowServerSetInfo()
        {
            ServerConfig.ReloadCurrentUrl();
            SelectedIndex = 2;
        }
        #endregion



    }
}
