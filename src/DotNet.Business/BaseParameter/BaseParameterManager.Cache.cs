//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Text.RegularExpressions;

namespace DotNet.Business
{
    using Model;
    using Util;

    /// <remarks>
    /// BaseParameterManager
    /// 参数表缓存
    /// 
    /// 修改记录
    /// 
    ///     2016.03.01 版本：1.0 JiRiGaLa 创建。
    ///	
    /// <author>  
    ///		<name>Troy.Cui</name>
    ///		<date>2016.03.01</date>
    /// </author> 
    /// </remarks>
    public partial class BaseParameterManager
    {
        #region 删除缓存

        /// <summary>
        /// 删除缓存
        /// </summary>
        /// <returns></returns>
        public override bool RemoveCache()
        {
            // 修复：原 override 未调用基类 RemoveCache()，GetDataTable 按公司缓存的
            // "Dt.<表名>.<companyId>.<0|1>" 键在参数变更后不会失效；同时清理 Parameter:<表名>: 前缀的键值缓存。
            var result = base.RemoveCache();
            var cacheKey = "Dt." + CurrentTableName;
            var cacheKeyTree = "Dt." + CurrentTableName + ".List";

            CacheUtil.Remove(cacheKeyTree);
            CacheUtil.RemoveByRegex("^Parameter:" + Regex.Escape(CurrentTableName) + ":");
            if (CacheUtil.Remove(cacheKey))
            {
                result = true;
            }
            return result;
        }
        #endregion

        #region public static void SetParameterByCache(string tableName, BaseParameterEntity entity)

        /// <summary>
        /// 设置缓存
        /// </summary>
        /// <param name="tableName"></param>
        /// <param name="entity"></param>
        public static void SetParameterByCache(string tableName, BaseParameterEntity entity)
        {
            var key = "Parameter:" + tableName + ":" + entity.CategoryCode + ":" + entity.ParameterId + ":" + entity.ParameterCode;
            CacheUtil.Set<string>(key, entity.ParameterContent);
        }

        #endregion

        #region public static string GetParameterByCache(string tableName, string categoryCode, string parameterId, string parameterCode, bool refreshCache = false)
        /// <summary>
        /// 从缓存获取
        /// </summary>
        /// <param name="tableName"></param>
        /// <param name="categoryCode"></param>
        /// <param name="parameterId"></param>
        /// <param name="parameterCode"></param>
        /// <param name="refreshCache"></param>
        /// <returns></returns>
        public static string GetParameterByCache(string tableName, string categoryCode, string parameterId, string parameterCode, bool refreshCache = false)
        {
            var result = string.Empty;

            if (!tableName.IsNullOrEmpty() && !categoryCode.IsNullOrEmpty() && !parameterId.IsNullOrEmpty() && !parameterCode.IsNullOrEmpty())
            {
                var key = "Parameter:" + tableName + ":" + categoryCode + ":" + parameterId + ":" + parameterCode;
                result = CacheUtil.Cache(key, () => new BaseParameterManager(tableName).GetParameter(tableName, categoryCode, parameterId, parameterCode), true, refreshCache);
            }

            return result;
        }

        #endregion
    }
}