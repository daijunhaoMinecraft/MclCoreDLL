using System.Threading.Tasks;
using System.Windows;
using Mcl.Core.Dotnetdetour.Dialogs.Login;
using Mcl.Core.DotNetTranstor.Tools;
using Mcl.Core.Tools.Login;

namespace Mcl.Core.Dotnetdetour.Modules;

public class BetterLogin
{
    public enum LoginSelectionOption
    {
        OriginalAccount,
        CustomLogin
    }

    public static string LoginOtpFix(string sauthJsonBody)
    {
        if (WpfConfig.EnableCustomLogin)
        {
            bool wantsCustomLogin = false;
            
            Application.Current.Dispatcher.Invoke(() =>
            {
                var choice = LoginSelectionDialog.Show("请选择登录方式", "启动选择");
                if (choice == LoginSelectionOption.CustomLogin) wantsCustomLogin = true;
            });

            if (!wantsCustomLogin) return sauthJsonBody;

            // 使用死循环包围：如果报错就弹窗提示，继续执行循环让用户重选
            while (true)
            {
                AccountItem selectedAccount = null;
                
                // 1. 打开账号管理页面 (主线程)
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var managerDialog = new AccountManagerDialog();
                    if (managerDialog.ShowDialog() == true)
                    {
                        selectedAccount = managerDialog.SelectedLoginAccount;
                    }
                });

                // 2. 如果用户关闭了管理器页面，退出拦截循环，返回原始包
                if (selectedAccount == null) break;

                // 更新使用时间并保存
                AccountManager.UpdateLastUsed(selectedAccount.Id);

                // 3. 开始在后台同步执行具体的登录逻辑
                if (selectedAccount.Type == AccountType.SauthJson)
                {
                    return selectedAccount.Data;
                }
                else if (selectedAccount.Type == AccountType.Netease4399)
                {
                    // 使用 Task.Run 包装异步逻辑避免死锁
                    var result = Task.Run(() => _4399.LoginAsync(selectedAccount.Username, selectedAccount.Data))
                                     .GetAwaiter().GetResult();

                    if (result.Success) return result.SauthJson;
                    
                    // 登录失败，主线程弹窗提示，并执行 continue 回到循环头部重新打开账号管理器
                    Application.Current.Dispatcher.Invoke(() => MessageBox.Show($"4399 登录失败: {result.ErrorMessage}", "登录错误"));
                    continue;
                }
                else if (selectedAccount.Type == AccountType.Phone)
                {
                    string sauthJson = MpayPhoneLogin.FullLoginFlow(selectedAccount.Username);
                    if (!string.IsNullOrEmpty(sauthJson)) return sauthJson;
                    
                    // 登录失败/取消，重新回到账号管理器
                    Application.Current.Dispatcher.Invoke(() => MessageBox.Show("手机号登录失败或被取消", "登录错误"));
                    continue;
                }
            }
        }

        return sauthJsonBody;
    }
}