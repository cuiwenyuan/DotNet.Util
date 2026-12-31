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
    /// BaseUserManager
    /// 用户缓存管理
    ///
    /// 修改记录
    ///
    ///     2020.12.08 版本：1.5 Troy.Cui   使用CacheUtil缓存
    ///	版本：1.3 2016.01.18    JiRiGaLa    读写分离，配置文件优化。
    ///	版本：1.2 2016.01.07    JiRiGaLa    缓存服务器，读写分离。
    ///	版本：1.1 2015.06.15    JiRiGaLa    增加强制刷新缓存的功能。
    ///	版本：1.0 2015.01.06    JiRiGaLa    缓存优化。
    ///
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2016.01.18</date>
    /// </author>
    /// </remarks>
    public partial class BaseUserManager
    {
        /// <summary>
        /// 获取缓存
        /// 20151007 吉日嘎拉，需要在一个连接上进行大量的操作
        /// </summary>
        /// <param name="key">缓存主键</param>
        /// <returns>用户信息</returns>
        public static BaseUserEntity GetCacheByKey(string key)
        {
            BaseUserEntity result = null;

            if (!string.IsNullOrWhiteSpace(key))
            {
                result = CacheUtil.Get<BaseUserEntity>(key);
            }

            return result;
        }

        /// <summary>
        /// 通过唯一用户名从Reids中获取
        /// </summary>
        /// <param name="nickName"></param>
        /// <returns></returns>
        public static BaseUserEntity GetEntityByNickNameByCache(string nickName)
        {
            // 2016-01-25 黄斌 添加, 从缓存中 通过唯一用户名获取
            BaseUserEntity result = null;
            if (nickName.IsNullOrEmpty())
            {
                return result;
            }
            var key = "User:ByNickName:" + nickName.ToLowerInvariant();
            result = CacheUtil.Cache(key, () => new BaseUserManager().GetEntityByNickName(nickName), true);
            return result;
        }

        /// <summary>
        /// 设置缓存
        /// 20151007 吉日嘎拉，需要在一个连接上进行大量的操作
        /// 20160128 吉日嘎拉，一些空调间的判断。
        /// </summary>
        /// <param name="entity">用户实体</param>
        public static void SetCache(BaseUserEntity entity)
        {
            var key = string.Empty;

            if (entity != null && entity.Id > 0)
            {
                key = "User:" + entity.Id;
                CacheUtil.Set<BaseUserEntity>(key, entity);

                if (!entity.NickName.IsNullOrEmpty())
                {
                    key = "User:ByNickName:" + entity.NickName.ToLowerInvariant();
                    //修复：该键的读取方期望 BaseUserEntity，原来写入 string 造成类型不一致/缓存失效
                    CacheUtil.Set<BaseUserEntity>(key, entity);
                }

                if (!entity.Code.IsNullOrEmpty())
                {
                    key = "User:ByCode:" + entity.Code;
                    CacheUtil.Set<BaseUserEntity>(key, entity);

                    key = "User:ByCompanyId:ByCode" + entity.CompanyId + ":" + entity.Code;
                    CacheUtil.Set<BaseUserEntity>(key, entity);
                }

                //修复：User:ByCompanyCode:ByCode 键由 IsInOrganizationByCode 用作 bool 缓存，
                //此处不再写入 string，避免类型不一致污染缓存（该缓存按需自动生成）
                //var companyCode = BaseOrganizationManager.GetCodeByCache(entity.CompanyId.ToString());
                //if (!companyCode.IsNullOrEmpty())
                //{
                //    key = "User:ByCompanyCode:ByCode" + companyCode + ":" + entity.Code;
                //    CacheUtil.Set<string>(key, entity.Id.ToString());
                //}
            }
        }

        /// <summary>
        /// 从缓存获取获取实体
        /// 20151007 吉日嘎拉，需要在一个连接上进行大量的操作
        /// </summary>
        /// <param name="id">主键</param>
        /// <param name="refreshCache">刷新缓存</param>
        /// <returns>实体</returns>
        public static BaseUserEntity GetEntityByCache(string id, bool refreshCache = false)
        {
            BaseUserEntity result = null;

            if (!ValidateUtil.IsInt(id))
            {
                return result;
            }

            var key = "User:" + id;
            result = CacheUtil.Cache(key, () => new BaseUserManager().GetEntity(id), true, refreshCache);

            return result;
        }

        /// <summary>
        /// 从缓存中获取用户实体
        /// </summary>
        /// <param name="userCode"></param>
        /// <returns></returns>
        public static BaseUserEntity GetEntityByCodeByCache(string userCode)
        {
            BaseUserEntity result = null;

            var key = "User:ByCode:" + userCode;
            result = CacheUtil.Cache(key, () => new BaseUserManager().GetEntityByCode(userCode), true);
            return result;
        }

        /// <summary>
        /// 从缓存中获取用户编号
        /// </summary>
        /// <param name="userCode"></param>
        /// <returns></returns>
        public static string GetIdByCodeByCache(string userCode)
        {
            string result = null;

            var userEntity = GetEntityByCodeByCache(userCode);
            if (userEntity != null)
            {
                result = userEntity.Id.ToString();
            }

            return result;
        }

        /// <summary>
        /// 根据公司编号和用户编码获取用户实体
        /// </summary>
        /// <param name="companyId"></param>
        /// <param name="userCode"></param>
        /// <returns></returns>
        public static BaseUserEntity GetEntityByCompanyIdByCodeByCache(string companyId, string userCode)
        {
            BaseUserEntity result = null;
            // 检查参数有效性
            if (string.IsNullOrWhiteSpace(companyId) || string.IsNullOrWhiteSpace(userCode))
            {
                return result;
            }
            var key = "User:ByCompanyId:ByCode" + companyId + ":" + userCode;
            result = CacheUtil.Cache(key, () => new BaseUserManager().GetEntityByCompanyIdByCode(companyId, userCode), true);

            return result;
        }

        /// <summary>
        /// 用户是否在公司里
        /// </summary>
        /// <param name="companyCode">公司编号</param>
        /// <param name="userCode">用户编号</param>
        /// <returns></returns>
        public static bool IsInOrganizationByCode(string companyCode, string userCode)
        {
            // 返回值
            var result = false;

            // 检查参数有效性
            if (string.IsNullOrWhiteSpace(companyCode) || string.IsNullOrWhiteSpace(userCode))
            {
                return result;
            }
            var key = "User:ByCompanyCode:ByCode" + companyCode + ":" + userCode;
            result = CacheUtil.Cache(key, () => new BaseUserManager().GetEntityByCompanyCodeByCode(companyCode, userCode) != null, true);

            return result;
        }

        /// <summary>
        /// 通过 openId 获取用户信息
        /// </summary>
        /// <param name="openId">唯一键</param>
        /// <returns>用户实体</returns>
        public static BaseUserEntity GetEntityByOpenIdByCache(string openId)
        {
            BaseUserEntity result = null;
            var userId = string.Empty;

            var key = "OpenId";
            if (!string.IsNullOrWhiteSpace(openId))
            {

                key += openId;

                result = CacheUtil.Cache(key, () =>
                {
                    // 到数据库里查一次
                    userId = new BaseUserLogonManager().GetIdByOpenId(openId);
                    if (!string.IsNullOrWhiteSpace(userId))
                    {
                        return new BaseUserManager().GetEntity(userId);
                    }
                    else
                    {
                        return null;
                    }
                }, true);



            }
            return result;
        }

        /// <summary>
        /// 设置缓存
        /// </summary>
        /// <param name="entity">用户实体</param>
        public static void CachePreheatingSpelling(BaseUserEntity entity)
        {
            double score = entity.SortCode;
            CachePreheatingSpelling(entity, score);
        }
        /// <summary>
        /// 设置缓存
        /// </summary>
        /// <param name="userEntity"></param>
        /// <param name="score"></param>
        public static void CachePreheatingSpelling(BaseUserEntity userEntity, double score = 0)
        {
            // 修复（缓存性能）：原实现外层三段循环里仅拼接从未使用的 key（Substring + ToLowerInvariant，每次更新用户产生 O(n²) 字符串垃圾），
            // 实际写入缓存/Redis 的语句全部被注释，最后还向控制台输出；对缓存没有任何效果。
            // 保留方法签名兼容外部调用，不再做无意义的字符串分配与 Console 阻塞输出。
            if (userEntity == null)
            {
                return;
            }
        }

        #region public static int RefreshCache(string userId)

        /// <summary>
        /// 刷新缓存
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public static int RefreshCache(string userId)
        {
            var result = 0;

            // 刷新用户的缓存
            var userEntity = GetEntityByCache(userId, true);
            if (userEntity != null)
            {
                // 刷新用户的登录限制 用户名的限制

                // 刷新用户的登录限制
                ResetIpAddressByCache(userId);
                ResetMacAddressByCache(userId);
                // 刷新组织机构缓存
                BaseOrganizationManager.GetEntityByCache(userEntity.CompanyId.ToString(), true);
                // 2016-02-18 吉日嘎拉 刷新拒绝权限(把用户的权限放在一起方便直接移除、刷新)
                var key = "User:IsAuthorized:" + userId;
                CacheUtil.Remove(key);

                // 2016-05-24 吉日嘎拉 解除登录限制的方法，防止一天都登录不上的问题发生
                //if (!(userEntity.NickName).IsNullOrEmpty())
                //{
                //    key = "u:" + userEntity.NickName;
                //    PooledRedisHelper.CallLimitRemove(key);
                //}
                //if (!(userEntity.Code).IsNullOrEmpty())
                //{
                //    key = "u:" + userEntity.Code;
                //    PooledRedisHelper.CallLimitRemove(key);
                //}

                // 每个子系统都可以循环一次
                var systemCodes = BaseSystemManager.GetSystemCodes();
                foreach (var entity in systemCodes)
                {
                    BasePermissionManager.ResetPermissionByCache(entity.ItemKey, userId, null);
                }
            }

            return result;
        }

        #endregion
    }
}
