//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace DotNet.Business
{
    using Model;
    using Util;

    /// <remarks>
    /// BaseModuleManager
    /// 模块表缓存
    /// 
    /// 修改记录
    ///
    ///     2020.12.08 版本：1.5 Troy.Cui 使用CacheUtil缓存
    ///		2016.02.26 版本：1.4 JiRiGaLa 独立缓存库。
    ///		2015.12.03 版本：1.3 JiRiGaLa List读写方法改进。
    ///     2015.07.30 版本：1.0 JiRiGaLa 创建。
    ///	
    /// <author>  
    ///		<name>Troy.Cui</name>
    ///		<date>2016.02.26</date>
    /// </author> 
    /// </remarks>
    public partial class BaseModuleManager
    {
        #region 删除缓存

        /// <summary>
        /// 删除缓存
        /// </summary>
        /// <returns></returns>
        public override bool RemoveCache()
        {
            // 修复：原实现只删 "Dt.<表名>" 与（UserInfo 非空时）"Dt.<sys>.ModuleTree"，
            // 而模块列表缓存键是 "List.<sys>.<模块表名>"、模块树缓存键是 "Dt.<模块表名>Tree.<isMenu>"，
            // 基类按公司缓存的 "Dt.<表名>.<companyId>.<0|1>" 也未清理，模块变更后最长 1 天仍读旧数据。
            var result = base.RemoveCache();

            var cacheKey = "Dt." + CurrentTableName;
            if (CacheUtil.Remove(cacheKey))
            {
                result = true;
            }

            var effectiveSystemCode = UserInfo != null ? UserInfo.SystemCode : null;
            if (string.IsNullOrEmpty(effectiveSystemCode))
            {
                effectiveSystemCode = BaseSystemInfo.SystemCode;
            }
            if (string.IsNullOrEmpty(effectiveSystemCode))
            {
                effectiveSystemCode = "Base";
            }

            // 兼容历史模块树缓存键
            CacheUtil.Remove("Dt." + effectiveSystemCode + ".ModuleTree");

            ClearModuleListCache("Base");
            if (!string.Equals(effectiveSystemCode, "Base", StringComparison.OrdinalIgnoreCase))
            {
                ClearModuleListCache(effectiveSystemCode);
            }
            return result;
        }

        private static void ClearModuleListCache(string systemCode)
        {
            var moduleTableName = GetModuleTableName(systemCode);
            CacheUtil.Remove("List." + systemCode + "." + moduleTableName);
            CacheUtil.RemoveByRegex("^Dt\\." + Regex.Escape(moduleTableName) + "Tree\\.");
        }
        #endregion

        #region public override bool RemoveCache(string key) 删除缓存
        /// <summary>
        /// 删除缓存
        /// </summary>
        /// <param name="key">键</param>
        /// <returns></returns>
        public override bool RemoveCache(string key)
        {
            var result = false;

            if (!string.IsNullOrWhiteSpace(key))
            {
                result = CacheUtil.Remove(key);
            }

            return result;
        }

        #endregion

        #region public static BaseModuleEntity GetCacheByKey(string key) 根据Key获取缓存
        /// <summary>
        /// 根据Key获取缓存
        /// </summary>
        /// <param name="key">键</param>
        /// <returns></returns>
        public static BaseModuleEntity GetCacheByKey(string key)
        {
            BaseModuleEntity result = null;

            if (!string.IsNullOrWhiteSpace(key))
            {
                result = CacheUtil.Get<BaseModuleEntity>(key);
            }

            return result;
        }

        #endregion

        #region private static void SetCache(string systemCode, BaseModuleEntity entity) 设置缓存
        /// <summary>
        /// 设置缓存
        /// </summary>
        /// <param name="systemCode">系统编码</param>
        /// <param name="entity"></param>
        private static void SetCache(string systemCode, BaseModuleEntity entity)
        {
            if (systemCode.IsNullOrEmpty())
            {
                systemCode = "Base";
            }

            if (entity != null && !entity.Id.ToString().IsNullOrEmpty())
            {
                var key = GetModuleTableName(systemCode) + "." + entity.Id;
                CacheUtil.Set<BaseModuleEntity>(key, entity);

                key = GetModuleTableName(systemCode) + "." + entity.Code;
                CacheUtil.Set<BaseModuleEntity>(key, entity);
            }
        }

        #endregion

        #region private static void SetListCache(string key, List<BaseModuleEntity> list) 设置List缓存
        /// <summary>
        /// 设置List缓存
        /// </summary>
        /// <param name="key">键</param>
        /// <param name="list"></param>
        private static void SetListCache(string key, List<BaseModuleEntity> list)
        {
            if (!string.IsNullOrWhiteSpace(key) && list != null)
            {
                CacheUtil.Set<List<BaseModuleEntity>>(key, list);
            }
        }
        #endregion

        #region private static List<BaseModuleEntity> GetListCache(string key) 获取List缓存

        /// <summary>
        /// 获取List缓存
        /// </summary>
        /// <param name="key">键</param>
        /// <returns></returns>
        private static List<BaseModuleEntity> GetListCache(string key)
        {
            List<BaseModuleEntity> result = null;

            if (!string.IsNullOrWhiteSpace(key))
            {
                result = CacheUtil.Get<List<BaseModuleEntity>>(key);
            }

            return result;
        }

        #endregion
    }
}
