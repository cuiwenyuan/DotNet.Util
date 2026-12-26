using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.DirectoryServices;

namespace DotNet.Util
{
    /// <summary>
    /// 域工具
    /// </summary>
    public static class DomainUtil
    {
        /// <summary>
        /// 获取域用户信息
        /// </summary>
        /// <param name="domainUserName"></param>
        /// <returns></returns>
        public static DomainUserInfo GetDomainUserInfo(string domainUserName)
        {
            try
            {
                if (domainUserName.IsNullOrEmpty())
                {
                    return null;
                }

                var userArr = domainUserName.Split(new[] { '\\' }, 2);
                if (userArr.Length < 2 || userArr[0].IsNullOrEmpty() || userArr[1].IsNullOrEmpty())
                {
                    // 修复 R15：原实现无 '\' 时 userArr[1] 越界（异常被吞后返回 null），补前置校验
                    return null;
                }
                var domain = userArr[0];
                var loginName = userArr[1];

                // 修复 R15：DirectoryEntry/DirectorySearcher 实现 IDisposable，原实现未释放
                using (var entry = new DirectoryEntry(string.Concat("LDAP://", domain)))
                using (var search = new DirectorySearcher(entry))
                {
                    search.Filter = string.Format("(SAMAccountName={0})", loginName);
                    search.PropertiesToLoad.Add("SAMAccountName");
                    search.PropertiesToLoad.Add("givenName");
                    search.PropertiesToLoad.Add("cn");
                    search.PropertiesToLoad.Add("mail");

                    var result = search.FindOne();
                    if (result != null)
                    {
                        // 修复 R15：某些属性（如 givenName/mail）可能不存在，原实现直接 [0] 越界导致整体返回 null
                        var info = new DomainUserInfo
                        {
                            SamAccountName = GetPropertyValue(result, "SAMAccountName"),
                            GivenName = GetPropertyValue(result, "givenName"),
                            Cn = GetPropertyValue(result, "cn"),
                            Email = GetPropertyValue(result, "mail")
                        };
                        return info;
                    }
                }
            }
            catch (Exception ex)
            {
                LogUtil.WriteException(ex);
            }

            return null;
        }

        /// <summary>
        /// 安全读取域用户属性值（属性不存在或为空时返回空串）
        /// </summary>
        private static string GetPropertyValue(SearchResult result, string propertyName)
        {
            if (result == null || result.Properties[propertyName] == null || result.Properties[propertyName].Count == 0)
            {
                return string.Empty;
            }
            return result.Properties[propertyName][0]?.ToString() ?? string.Empty;
        }
        /// <summary>
        /// 域用户信息
        /// </summary>
        public sealed class DomainUserInfo
        {
            /// <summary>
            /// SamAccountName
            /// </summary>
            public string SamAccountName;
            /// <summary>
            /// GivenName
            /// </summary>
            public string GivenName;
            /// <summary>
            /// CN
            /// </summary>
            public string Cn;
            /// <summary>
            /// Email
            /// </summary>
            public string Email;
        }
    }
}
