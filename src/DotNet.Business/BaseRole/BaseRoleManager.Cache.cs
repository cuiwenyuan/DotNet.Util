//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace DotNet.Business
{
    using Model;
    using Util;

    /// <remarks>
    /// BaseRoleManager
    /// 角色缓存
    /// 
    /// 修改记录
    /// 
    ///     2015.12.10 版本：1.0 JiRiGaLa  创建。
    ///	
    /// <author>  
    ///		<name>Troy.Cui</name>
    ///		<date>2015.12.10</date>
    /// </author> 
    /// </remarks>
    public partial class BaseRoleManager
    {
        #region public override bool RemoveCache() 删除缓存

        /// <summary>
        /// 删除缓存
        /// </summary>
        /// <returns></returns>
        public override bool RemoveCache()
        {
            // 修复：原实现只删 "List.Base.Role" / "List.<BaseSystemInfo.SystemCode>.Role" 与 "Dt.<表名>"，
            // 但角色列表实际缓存键为 "List.<systemCode>.<角色表名>"（如 "List.Base.BaseRole"），
            // 且未调用基类 RemoveCache() 清理按公司缓存的 "Dt.<表名>.<companyId>.<0|1>"，
            // 角色变更后最长 1 天仍读到旧的角色列表。
            var result = base.RemoveCache();

            // 兼容历史列表缓存键
            CacheUtil.Remove("List.Base.Role");
            CacheUtil.Remove("List." + BaseSystemInfo.SystemCode + ".Role");

            var effectiveSystemCode = UserInfo != null ? UserInfo.SystemCode : null;
            if (string.IsNullOrEmpty(effectiveSystemCode))
            {
                effectiveSystemCode = BaseSystemInfo.SystemCode;
            }
            if (string.IsNullOrEmpty(effectiveSystemCode))
            {
                effectiveSystemCode = "Base";
            }

            ClearRoleListCache("Base");
            if (!string.Equals(effectiveSystemCode, "Base", StringComparison.OrdinalIgnoreCase))
            {
                ClearRoleListCache(effectiveSystemCode);
            }
            return result;
        }

        private static void ClearRoleListCache(string systemCode)
        {
            CacheUtil.Remove("List." + systemCode + "." + GetRoleTableName(systemCode));
        }
        #endregion

        #region public static BaseRoleEntity GetCacheByKey(string key) 从缓存中获取
        /// <summary>
        /// 从缓存中获取
        /// </summary>
        /// <param name="key">键</param>
        /// <returns></returns>
        public static BaseRoleEntity GetCacheByKey(string key)
        {
            BaseRoleEntity result = null;

            if (!string.IsNullOrWhiteSpace(key))
            {
                result = CacheUtil.Get<BaseRoleEntity>(key);
            }

            return result;
        }

        #endregion

        #region private static void SetCache(string systemCode, BaseRoleEntity entity) 设置缓存
        /// <summary>
        /// 设置缓存
        /// </summary>
        /// <param name="systemCode"></param>
        /// <param name="entity"></param>
        private static void SetCache(string systemCode, BaseRoleEntity entity)
        {
            if (string.IsNullOrWhiteSpace(systemCode))
            {
                systemCode = "Base";
            }

            if (entity != null && !entity.Id.ToString().IsNullOrEmpty())
            {
                var key = string.Empty;
                key = GetRoleTableName(systemCode) + "." + entity.Id;
                CacheUtil.Set<BaseRoleEntity>(key, entity);

                key = GetRoleTableName(systemCode) + "." + entity.Code;
                CacheUtil.Set<BaseRoleEntity>(key, entity);
            }
        }

        #endregion

        #region public static void ClearCache() 清除缓存
        /// <summary>
        /// 清除缓存
        /// </summary>
        public static void ClearCache()
        {
        }
        #endregion
    }
}
