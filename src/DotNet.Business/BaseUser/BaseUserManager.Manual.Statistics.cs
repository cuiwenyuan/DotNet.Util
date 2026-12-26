//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;

namespace DotNet.Business
{
    using Model;
    using Util;

    /// <summary>
    /// BaseUserManager
    /// 用户管理
    /// 
    /// 修改记录
    ///
    ///     2020.12.08 版本：1.5 Troy.Cui 使用CacheUtil缓存
    ///		2016.01.18 版本：1.0 JiRiGaLa	主键整理。
    /// 
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2016.01.18</date>
    /// </author> 
    /// </summary>
    public partial class BaseUserManager : BaseManager
    {
        /// <summary>
        /// 获取最近一个月登录系统的用户，从缓存服务器，登录接口获取，这样僵尸账户就会可以过滤了。
        /// </summary>
        /// <returns>影响行数</returns>
        public int GetActiveUsers()
        {
            var result = 0;

            // 先把用户来源都修改为 空。
            var commandText = "UPDATE " + BaseUserEntity.CurrentTableName + " SET " + BaseUserEntity.FieldUserFrom + " = NULL WHERE " + BaseUserEntity.FieldUserFrom + " = 'Base'";
            result = ExecuteNonQuery(commandText);
            // 通过中天登录的，都设置为 "Base";
            var key = string.Empty;
            result = 0;
            var i = 0;

            key = "Logon:UserCount:" + DateTime.Now.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            // 修复 R15-2：LogonStatistics 写入的是 HashSet<string>（用户主键字符串集合），
            // 原实现按 List<int> 读取，缓存未命中时为 null（foreach 抛 NRE），命中时类型不匹配会抛 InvalidCastException。
            var list = CacheUtil.Get<HashSet<string>>(key);
            if (list == null)
            {
                return result;
            }
            foreach (var id in list)
            {
                if (!int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var userId))
                {
                    continue;
                }
                i++;
                commandText = "UPDATE " + BaseUserEntity.CurrentTableName + " SET " + BaseUserEntity.FieldUserFrom + " = 'Base' WHERE " + BaseUserEntity.FieldId + " = " + userId;
                result += ExecuteNonQuery(commandText);
                Console.WriteLine("Count:" + i + "/" + list.Count + " Id:" + userId);
            }

            return result;
        }

        /// <summary>
        /// 登录次数统计功能（通过缓存高速实时统计、统计键值还是有些问题、进行了改进）
        /// 2016-03-28 吉日嘎拉
        /// </summary>
        /// <param name="userInfo">用户</param>
        public static void LogonStatistics(BaseUserInfo userInfo)
        {
            if (!BaseSystemInfo.LogonStatistics || userInfo == null)
            {
                return;
            }
            // 缓存过期设为1年（原实现定义了 cacheTime 却未传给 CacheUtil.Set，实际落到默认 1 毫秒 TTL，统计值写入即过期）
            var cacheTime = TimeSpan.FromMilliseconds(31536000000);
            // 1: 登录次数统计
            // 1-1：当月的登录人数增加一，
            var key = "Logon:Count:" + DateTime.Now.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            IncreaseLogonCount(key, cacheTime);
            // 1-2：当天的登录人数增加一，
            key = "Logon:Count:" + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            IncreaseLogonCount(key, cacheTime);
            // 1-3：当前小时的登录人数加一。
            key = "Logon:Count:" + DateTime.Now.ToString("yyyy-MM-dd:HH", CultureInfo.InvariantCulture);
            IncreaseLogonCount(key, cacheTime);

            var userId = userInfo.Id.ToString();
            // 2：不重复的登录统计
            // 2-1：当月的不重复登录人数增加一。
            key = "Logon:UserCount:" + DateTime.Now.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            AddLogonUniqueUser(key, userId, cacheTime);
            // 2-2：当天的不重复登录人数增加一。
            key = "Logon:UserCount:" + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            AddLogonUniqueUser(key, userId, cacheTime);
            // 2-3：当前小时的不重复登录人数增加一。
            key = "Logon:UserCount:" + DateTime.Now.ToString("yyyy-MM-dd:HH", CultureInfo.InvariantCulture);
            AddLogonUniqueUser(key, userId, cacheTime);

            // 3：不重复的网点登录统计
            // 3-1：每天有多少个公司在登录系统
            key = "Logon:CompanyCount:" + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            AddLogonUniqueUser(key, userInfo.CompanyId.ToString(), cacheTime);
        }

        /// <summary>
        /// 登录计数加一（修复 R15-2：显式传入缓存时间，避免使用默认 1 毫秒 TTL）
        /// </summary>
        private static void IncreaseLogonCount(string key, TimeSpan cacheTime)
        {
            CacheUtil.Set(key, CacheUtil.Get<int>(key) + 1, cacheTime);
        }

        /// <summary>
        /// 不重复登录用户去重集合累加（修复 R15-2：原实现把 HashSet.Add 返回的 bool 写回缓存，且缓存未命中时 HashSet 为 null 会 NRE）
        /// </summary>
        private static void AddLogonUniqueUser(string key, string value, TimeSpan cacheTime)
        {
            if (value.IsNullOrEmpty())
            {
                return;
            }
            var set = CacheUtil.Get<HashSet<string>>(key);
            if (set == null)
            {
                set = new HashSet<string>();
            }
            lock (set)
            {
                set.Add(value);
            }
            CacheUtil.Set(key, set, cacheTime);
        }
    }
}
