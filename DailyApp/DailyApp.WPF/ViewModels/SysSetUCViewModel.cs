using DailyApp.WPF.HttpClients;
using DailyApp.WPF.Service;
using Prism.Mvvm;
using Prism.Regions;

namespace DailyApp.WPF.ViewModels
{
    /// <summary>
    /// 系统设置视图模型
    /// </summary>
    internal class SysSetUCViewModel : BindableBase, INavigationAware
    {
        public ServerConfigPanelViewModel ServerConfig { get; }

        public SysSetUCViewModel(IAppSettingsService settingsService, HttpRestClient httpRestClient)
        {
            ServerConfig = new ServerConfigPanelViewModel(settingsService, httpRestClient);
        }

        public void OnNavigatedTo(NavigationContext navigationContext)
        {
            ServerConfig.ReloadCurrentUrl();
        }

        public bool IsNavigationTarget(NavigationContext navigationContext)
        {
            return true;
        }

        public void OnNavigatedFrom(NavigationContext navigationContext)
        {
        }
    }
}
