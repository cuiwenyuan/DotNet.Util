//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace DotNet.Util
{
    /// <summary>
    /// BaseSystemInfo
    /// 这是系统的核心基础信息部分
    ///
    /// 修改记录
    ///
    ///     2014.07.31 版本：3.9 lhy        增加历史登录用户属性
    ///     2012.02.02 版本：3.8 zhangyi    修改OrganizationDynamicLoading = true。
    ///     2011.10.07 版本：2.3 JiRihGaLa  每个数据库都支持多类型数据库。
    ///     2011.07.15 版本：2.2 JiRiGaLa   参数信息整理，获取硬件信息的功能部分进行分离。
    ///     2011.07.07 版本：2.1 zgl        优化获取IP地址和Mac地址的方法
    ///		2010.09.19 版本：2.0 JiRiGaLa   彻底进行重构。
    ///		2007.04.02 版本：1.2 JiRiGaLa   进行主键优化。
    ///		2007.01.02 版本：1.1 JiRiGaLa   进行主键优化。
    ///		2006.02.05 版本：1.1 JiRiGaLa	重新调整主键的规范化。
    ///		2004.11.19 版本：1.0 JiRiGaLa	主键创建。
    ///
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2011.10.07</date>
    /// </author>
    /// </summary>
    public partial class BaseSystemInfo
    {
        /// <summary>
        /// 用户锁
        /// </summary>
        public static readonly object UserLock = new object();

        /// <summary>
        /// 登录信息实时统计
        /// </summary>
        public static bool LogonStatistics = true;

        /// <summary>
        /// 用户是否已经成功登录系统
        /// </summary>
        public static bool UserIsLogon = false;

        /// <summary>
        /// 系统登录时间、当前系统登录时间记录
        /// </summary>
        public static DateTime UserLogonTime = DateTime.Now;

        /// <summary>
        /// 最后一次检查升级版本的时间
        /// </summary>
        public static DateTime UpgradeCheckTime = DateTime.Now;

        /// <summary>
        /// 用户在线状态
        /// </summary>
        public static int UserOnlineState = 0;

        /// <summary>
        /// 当前网站的安装地址
        /// </summary>
        public static string StartupPath = string.Empty;

        /// <summary>
        /// 当前版本
        /// </summary>
        public static string Version = "5.0";

        /// <summary>
        /// 每个操作是否进行信息提示。
        /// </summary>
        public static bool ShowInformation = true;

        /// <summary>
        /// 时间格式
        /// </summary>
        public static string TimeFormat = "HH:mm:ss";

        /// <summary>
        /// 日期短格式
        /// </summary>
        public static string DateFormat = "yyyy-MM-dd";

        /// <summary>
        /// 日期时间格式
        /// </summary>
        public static string DateTimeFormat = "yyyy-MM-dd HH:mm:ss";

        /// <summary>
        /// 日期时间长格式
        /// </summary>
        public static string DateTimeLongFormat = "yyyy-MM-dd HH:mm:ss.fffffff zzz";

        /// <summary>
        /// ConvertToString 是否使用 InvariantCulture 格式化非 string 入参。
        /// 默认 false：沿用 CurrentCulture（与原实现 Convert.ToString(targetValue) 完全一致）；
        /// 设为 true 后使用 CultureInfo.InvariantCulture（小数点固定 '.'、日期固定 MM/dd/yyyy HH:mm:ss 等）。
        /// 可通过配置键 UseInvariantCultureForConvertToString 变更（AppSettings 或 UserConfig XML，配置存在时覆盖代码值）。
        /// 注意：若使用 UserConfig XML（默认读取 StartupPath 下 {LogonTo}.xml，LogonTo 默认为 Config），可在 AppSettings 配置 ConfigurationFrom=UserConfig
        /// （GetSetting 入口会先预读该键切换来源）或代码先设 BaseSystemInfo.ConfigurationFrom = ConfigurationCategory.UserConfig，再调 BaseConfiguration.GetSetting()。
        /// </summary>
        public static bool UseInvariantCultureForConvertToString = false;

        /// <summary>
        /// 当前软件Id
        /// </summary>
        public static string SoftName = string.Empty;

        /// <summary>
        /// 软件的名称
        /// </summary>
        public static string SoftFullName = string.Empty;

        /// <summary>
        /// 系统图标文件
        /// </summary>
        // 修复 R12-4：跨平台路径拼接，取代硬编码反斜杠
        public static string AppIco = PathHelper.CombinePath("Resources", "Form.ico");

        /// <summary>
        /// RegistryKey、Configuration、UserConfig 注册表或者配置文件获取参数
        /// </summary>
        public static ConfigurationCategory ConfigurationFrom = ConfigurationCategory.Configuration;

        /// <summary>
        /// 系统是否在线，在网上
        /// </summary>
        public static bool OnInternet = true;
        /// <summary>
        /// CreateOpenId
        /// </summary>
        private static void CreateOpenId()
        {
            //修复：移除无意义的 10 秒硬编码延迟（前后无任何等待条件），OpenId 应立即获取，不再阻塞后台线程 10 秒
            var openId = string.Empty;
            var url = WebHost + @"/UserCenter/LogonService.ashx";
            //修复：WebClient 实现了 IDisposable，需释放避免句柄/连接泄漏
            using (var webClient = new WebClient())
            {
                var postValues = new NameValueCollection();
                postValues.Add("function", "CreateOpenId");
                postValues.Add("userInfo", UserInfo.Serialize());
                //向服务器发送POST数据
                var responseArray = webClient.UploadValues(url, postValues);
                openId = Encoding.UTF8.GetString(responseArray);
            }
            if (!string.IsNullOrWhiteSpace(openId))
            {
                UserInfo.OpenId = openId;
            }
            // return openId;
        }
        /// <summary>
        /// GetNewOpenId
        /// </summary>
        public static void GetNewOpenId()
        {
            // 修复 R12-1：后台线程 + 异常保护，避免网络异常成为未处理异常终止进程，
            // 或前台线程超时阻塞进程退出
            var thread = new Thread(() =>
            {
                try
                {
                    CreateOpenId();
                }
                catch (Exception ex)
                {
                    LogUtil.WriteException(ex, "BaseSystemInfo.GetNewOpenId failed");
                }
            })
            {
                IsBackground = true
            };
            thread.Start();
        }
    }
}
