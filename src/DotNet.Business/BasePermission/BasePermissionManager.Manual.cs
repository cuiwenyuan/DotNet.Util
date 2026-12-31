//-----------------------------------------------------------------------
// <copyright file="BasePermissionManager.cs" company="DotNet">
//     Copyright (c) 2026, All rights reserved.
// </copyright>
//-----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace DotNet.Business
{
    using Model;
    using System.Reflection;
    using Util;

    /// <summary>
    /// BasePermissionManager
    /// 资源权限管理，操作权限管理（这里实现了用户操作权限，角色的操作权限）
    /// 
    /// 修改记录
    ///
    ///     2021.12.06 版本：1.0 Troy.Cui 创建。
    ///     
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2021.12.06</date>
    /// </author>
    /// </summary>
    public partial class BasePermissionManager : BaseManager
    {
        // 修复：原共用全局 BaseSystemInfo.UserLock，与缓存/人员等互不相关操作互相阻塞；改为本类独立锁
        private static readonly object _permissionLock = new object();

        #region public bool IsAuthorized(string permissionCode, string permissionName = null) 是否有相应的权限

        /// <summary>
        /// 是否有相应的权限
        /// </summary>
        /// <param name="permissionCode">权限编码</param>
        /// <param name="userId">用户编号</param>
        /// <returns>是否有权限</returns>
        public bool IsAuthorized(string permissionCode, string userId = null, string systemCode = null)
        {
            if (UserInfo != null && UserInfo.IsAdministrator)
            {
                return true;
            }
            if (UserInfo != null && userId.IsNullOrEmpty())
            {
                userId = UserInfo.Id.ToString();
            }
            return GetUserPermissionList(UserInfo, userId, systemCode)?.Count(entity => !entity.Code.IsNullOrEmpty() && entity.Code.Equals(permissionCode, StringComparison.OrdinalIgnoreCase)) > 0;
        }
        #endregion

        #region public static List<BaseModuleEntity> GetUserPermissionList(BaseUserInfo userInfo, string userId = null) 获用户拥有的操作权限列表
        /// <summary>
        /// 获用户拥有的操作权限列表
        /// </summary>
        /// <param name="userInfo">当前操作员</param>
        /// <param name="userId">用户主键</param>
        /// <param name="systemCode">子系统编码</param>
        public List<BaseModuleEntity> GetUserPermissionList(BaseUserInfo userInfo, string userId = null, string systemCode = null)
        {
            if (userId.IsNullOrEmpty())
            {
                userId = userInfo.Id.ToString();
            }
            if (systemCode.IsNullOrEmpty())
            {
                systemCode = BaseSystemInfo.SystemCode;
            }
            var cacheKey = "P." + systemCode + "." + userId;
            var cacheTime = TimeSpan.FromMilliseconds(86400000);

            // 修复（缓存性能）：原实现在每次权限判断（含缓存命中）时都先抢占全局 static 锁，
            // 全站所有页面的权限校验被串行化；且声明了 cacheTime 却未传给 CacheUtil.Cache，
            // 实际落到默认 1 毫秒 TTL，导致权限列表几乎每次都要重新查询数据库。
            // 现：命中路径完全无锁；未命中时加锁并二次检查，防止缓存击穿；显式传入 1 天 TTL。
            var ls = MemoryUtil.Get(cacheKey) as List<BaseModuleEntity>;
            if (ls != null)
            {
                return ls;
            }
            lock (_permissionLock)
            {
                ls = MemoryUtil.Get(cacheKey) as List<BaseModuleEntity>;
                if (ls != null)
                {
                    return ls;
                }
                // 修复：原实现 lambda 内用 userInfo.Id / userInfo.CompanyId，忽略传入的 userId 且 userInfo 为空时 NRE，
                // 导致缓存键是 userId、实际数据却按 userInfo.Id 查询（张冠李戴）。
                ls = CacheUtil.Cache(cacheKey, () => GetPermissionListByUser(systemCode, userId, companyId: userInfo?.CompanyId, fromCache: true), true, false, cacheTime);
            }
            return ls;
        }
        #endregion

        /// <summary>
        /// 清理指定用户的操作权限列表缓存（P.&lt;systemCode&gt;.&lt;userId&gt;）与用户权限主键缓存
        /// </summary>
        /// <param name="systemCode">系统编码</param>
        /// <param name="userId">用户编号</param>
        private static void RemoveUserPermissionCache(string systemCode, string userId)
        {
            if (!string.IsNullOrEmpty(systemCode) && !string.IsNullOrEmpty(userId))
            {
                CacheUtil.Remove("P." + systemCode + "." + userId);
                CacheUtil.Remove("Permission:" + systemCode + ":User:" + userId);
            }
        }

        /// <summary>
        /// 清理指定子系统下所有用户的操作权限列表缓存与角色权限缓存
        /// （角色授权/撤权会影响所有拥有该角色的用户）
        /// </summary>
        /// <param name="systemCode">系统编码</param>
        private static void RemoveRolePermissionCache(string systemCode)
        {
            if (!string.IsNullOrEmpty(systemCode))
            {
                var escapedSystemCode = Regex.Escape(systemCode);
                CacheUtil.RemoveByRegex("^P\\." + escapedSystemCode + "\\.");
                CacheUtil.RemoveByRegex("^Permission:" + escapedSystemCode + ":Role:");
                CacheUtil.RemoveByRegex("^Permission:" + escapedSystemCode + ":User:");
            }
        }

        #region 新增或激活 AddOrActive
        /// <summary>
        /// 新增或激活
        /// </summary>
        /// <param name="entity">实体</param>
        /// <returns></returns>
        public string AddOrActive(BasePermissionEntity entity)
        {
            var result = string.Empty;
            var whereParameters = new List<KeyValuePair<string, object>>
            {
                new KeyValuePair<string, object>(BasePermissionEntity.FieldSystemCode, entity.SystemCode),
                new KeyValuePair<string, object>(BasePermissionEntity.FieldResourceCategory, entity.ResourceCategory),
                new KeyValuePair<string, object>(BasePermissionEntity.FieldResourceId, entity.ResourceId),
                new KeyValuePair<string, object>(BasePermissionEntity.FieldPermissionId, entity.PermissionId)
            };
            var entityOld = GetEntity(whereParameters);
            if (entityOld != null)
            {
                result = entityOld.Id.ToString();
                entity.Id = entityOld.Id;
                entity.Enabled = 1;
                entity.Deleted = 0;
                //激活
                UpdateEntity(entity);

                #region 记录日志

                var baseChangeLogEntity = new BaseChangeLogEntity
                {
                    TableName = GetPermissionTableName(entity.SystemCode),
                    RecordKey = result,
                    ColumnName = BaseChangeLogEntity.FieldDeleted,
                    ColumnDescription = "激活",
                    OldValue = "1",
                    NewValue = "0",
                    SortCode = 1 // 不要排序了，加快写入速度
                };
                new BaseChangeLogManager(UserInfo).Add(baseChangeLogEntity, true, false);

                #endregion
            }
            else
            {
                result = AddEntity(entity);
                if (!result.IsNullOrEmpty())
                {
                    #region 记录日志

                    var baseChangeLogEntity = new BaseChangeLogEntity
                    {
                        SystemCode = entity.SystemCode,
                        TableName = GetPermissionTableName(entity.SystemCode),
                        TableDescription = CurrentTableDescription,
                        RecordKey = result,
                        OldValue = null,
                        NewValue = "{" + BasePermissionEntity.FieldResourceId + ":" + entity.ResourceId + "," + BasePermissionEntity.FieldPermissionId + ":" + entity.PermissionId + "}",
                        SortCode = 1 // 不要排序了，加快写入速度
                    };
                    new BaseChangeLogManager(UserInfo).Add(baseChangeLogEntity, true, false);

                    #endregion

                    //运行成功
                    Status = Status.OkAdd;
                    StatusCode = Status.OkAdd.ToString();
                    StatusMessage = Status.OkAdd.ToDescription();
                }
                else
                {
                    //保存失败
                    Status = Status.DbError;
                    StatusCode = Status.DbError.ToString();
                    StatusMessage = Status.DbError.ToDescription();
                }
            }

            return result;
        }
        #endregion        

        #region 获取角色拥有的权限列表
        /// <summary>
        /// 获取角色拥有的权限列表
        /// </summary>
        /// <param name="systemCode">系统编号</param>
        /// <param name="roleId">角色主键</param>
        /// <param name="resourceCategory">资源类别（User,Role）</param>
        /// <returns>列表</returns>
        public List<BaseModuleEntity> GetPermissionList(string systemCode, string roleId, string resourceCategory)
        {
            List<BaseModuleEntity> result = null;

            var permissionIds = GetPermissionIds(systemCode, roleId, resourceCategory);
            if (permissionIds != null && permissionIds.Length > 0)
            {
                var parameters = new List<KeyValuePair<string, object>>
                {
                    new KeyValuePair<string, object>(BaseModuleEntity.FieldSystemCode, systemCode),
                    new KeyValuePair<string, object>(BaseModuleEntity.FieldId, permissionIds),
                    new KeyValuePair<string, object>(BaseModuleEntity.FieldEnabled, 1),
                    new KeyValuePair<string, object>(BaseModuleEntity.FieldDeleted, 0)
                };

                var moduleTableName = GetModuleTableName(systemCode);
                var moduleManager = new BaseModuleManager(DbHelper, UserInfo, moduleTableName);
                result = moduleManager.GetList<BaseModuleEntity>(parameters);
            }

            return result;
        }

        #endregion

        #region public string[] GetPermissionIds(string systemCode, string roleId, string resourceCategory) 获取角色的权限主键数组
        /// <summary>
        /// 获取角色的权限主键数组
        /// </summary>
        /// <param name="systemCode">系统编号</param>
        /// <param name="roleId">角色主键</param>
        /// <param name="resourceCategory">资源类别（User,Role）</param>
        /// <returns>主键数组</returns>
        public string[] GetPermissionIds(string systemCode, string roleId, string resourceCategory)
        {
            string[] result = null;

            CurrentTableName = GetPermissionTableName(systemCode);
            resourceCategory = systemCode + resourceCategory;
            var parameters = new List<KeyValuePair<string, object>>
            {
                new KeyValuePair<string, object>(BasePermissionEntity.FieldSystemCode, systemCode),
                new KeyValuePair<string, object>(BasePermissionEntity.FieldResourceCategory, resourceCategory),
                new KeyValuePair<string, object>(BasePermissionEntity.FieldResourceId, roleId),
                new KeyValuePair<string, object>(BasePermissionEntity.FieldEnabled, 1),
                new KeyValuePair<string, object>(BasePermissionEntity.FieldDeleted, 0)
            };

            result = GetProperties(parameters, BasePermissionEntity.FieldPermissionId);

            return result;
        }
        #endregion
    }
}
