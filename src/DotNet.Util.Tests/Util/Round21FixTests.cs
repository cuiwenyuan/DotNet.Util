using System;
using System.Threading;
using DotNet.Business;
using DotNet.Model;
using DotNet.Util;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    /// <summary>
    /// 第 21 轮复查修复回归测试（缓存性能与缓存一致性专题）。
    /// 仅覆盖纯缓存/无数据库依赖路径；涉及数据库的失效路径通过预置缓存键验证。
    /// </summary>
    [Collection(CompatibilitySwitchTestCollection.Name)]
    public class Round21FixTests
    {
        [Fact]
        public void CacheUtil_Cache_TypeMismatch_HealsCacheAndInvokesProcOnce()
        {
            var key = "round21:typemismatch:" + Guid.NewGuid().ToString("N");
            var ttl = TimeSpan.FromMinutes(5);
            try
            {
                // 模拟历史遗留的同名异类型脏缓存（如字符串写入了期望实体的键）
                CacheUtil.Set(key, "stale-string", ttl);

                var calls = 0;
                var first = CacheUtil.Cache(key, () => { calls++; return new DemoEntity { Id = 1 }; }, cacheTime: ttl);
                var second = CacheUtil.Cache(key, () => { calls++; return new DemoEntity { Id = 2 }; }, cacheTime: ttl);

                Assert.NotNull(first);
                Assert.Equal(1, first!.Id);
                Assert.Equal(1, calls); // 修复前：脏缓存导致每次调用都执行 proc（calls=2）
                Assert.Same(first, second); // 修复前：脏缓存从未被覆盖
                Assert.IsType<DemoEntity>(MemoryUtil.Get(key)); // 修复前：缓存中仍是 string
            }
            finally
            {
                CacheUtil.Remove(key);
            }
        }

        [Fact]
        public void MemoryUtil_NullOrEmptyKey_ReturnsNullAndFalse()
        {
            Assert.Null(MemoryUtil.Get(null));
            Assert.Null(MemoryUtil.Get(string.Empty));
            Assert.Null(MemoryUtil.Get<DemoEntity>(null));
            Assert.False(MemoryUtil.Remove(null));
            Assert.False(MemoryUtil.Remove(string.Empty));
            Assert.False(MemoryUtil.Contains(null));
            Assert.False(MemoryUtil.Contains(string.Empty));
        }

        [Fact]
        public void MemoryUtil_GetAllKeys_And_SearchByRegex_Works()
        {
            var prefix = "round21:mem:" + Guid.NewGuid().ToString("N");
            var k1 = prefix + ":a";
            var k2 = prefix + ":b";
            var ttl = TimeSpan.FromMinutes(5);
            try
            {
                MemoryUtil.Set(k1, "1", ttl);
                MemoryUtil.Set(k2, "2", ttl);

                var keys = MemoryUtil.GetAllKeys();
                Assert.Contains(k1, keys);
                Assert.Contains(k2, keys);

                var matched = MemoryUtil.SearchByRegex("^" + prefix + ":");
                Assert.Equal(2, matched.Count);

                MemoryUtil.RemoveByRegex("^" + prefix + ":");
                Assert.False(MemoryUtil.Contains(k1));
                Assert.False(MemoryUtil.Contains(k2));
            }
            finally
            {
                MemoryUtil.Remove(k1);
                MemoryUtil.Remove(k2);
            }
        }

        [Fact]
        public void BasePermissionManager_GetUserPermissionList_UsesUserIdAndCachesLongerThan1ms()
        {
            // userId 传非数字：GetPermissionListByUser 会直接返回空列表，不会访问数据库
            var userId = "round21-nonint-" + Guid.NewGuid().ToString("N");
            var key = "P.Base." + userId;
            try
            {
                var manager = new BasePermissionManager();
                // 修复前：lambda 内取 userInfo.Id，userInfo 为 null 直接抛 NullReferenceException；
                // 且声明的 1 天 cacheTime 未传给 CacheUtil.Cache，默认仅 1ms TTL。
                var list = manager.GetUserPermissionList(null, userId, "Base");
                Assert.NotNull(list);
                Assert.Empty(list);

                // 超过默认 1ms TTL 后仍应命中缓存（说明显式传了 1 天 TTL）
                Thread.Sleep(80);
                Assert.True(MemoryUtil.Contains(key));
            }
            finally
            {
                MemoryUtil.Remove(key);
            }
        }

        [Fact]
        public void BasePermissionManager_IsAuthorizedByCache_KeyIncludesUserId()
        {
            var systemCode = "Base";
            var permissionCode = "Round21Perm." + Guid.NewGuid().ToString("N");
            var userA = "7001";
            var userB = "7002";
            var ttl = TimeSpan.FromMinutes(5);
            var keyNewA = "User:IsAuthorized:" + userA + ":" + systemCode + ":" + permissionCode;
            var keyNewB = "User:IsAuthorized:" + userB + ":" + systemCode + ":" + permissionCode;
            var keyLegacy = systemCode + ":" + permissionCode;
            try
            {
                CacheUtil.Set(keyNewA, true, ttl);
                CacheUtil.Set(keyNewB, false, ttl);
                CacheUtil.Set(keyLegacy, false, ttl);

                // 修复前：两个用户都读取旧键 systemCode:permissionCode → A 得到 false
                Assert.True(BasePermissionManager.IsAuthorizedByCache(systemCode, userA, permissionCode));
                Assert.False(BasePermissionManager.IsAuthorizedByCache(systemCode, userB, permissionCode));
            }
            finally
            {
                CacheUtil.Remove(keyNewA);
                CacheUtil.Remove(keyNewB);
                CacheUtil.Remove(keyLegacy);
            }
        }

        [Fact]
        public void BasePermissionManager_GetPermissionIdsByCache_KeyIncludesRoleIds()
        {
            var systemCode = "Base";
            var roleA = "9101";
            var roleB = "9102";
            var keyWithRoles = "Permission:" + systemCode + ":Role:" + roleA + "," + roleB;
            var legacyKey = "Permission:" + systemCode + ":Role:";
            var ttl = TimeSpan.FromMinutes(5);
            try
            {
                CacheUtil.Set(keyWithRoles, new[] { "p1", "p2" }, ttl);
                CacheUtil.Set(legacyKey, new[] { "legacy" }, ttl);

                // 传入顺序打乱，验证按键内角色编号排序归一化
                // 修复前：缓存键恒为 "Permission:Base:Role:"，直接命中 legacy 数据
                var actual = BasePermissionManager.GetPermissionIdsByCache(systemCode, new[] { roleB, roleA });
                Assert.Equal(new[] { "p1", "p2" }, actual);
            }
            finally
            {
                CacheUtil.Remove(keyWithRoles);
                CacheUtil.Remove(legacyKey);
            }
        }

        [Fact]
        public void BaseOrganizationManager_SetCache_StoresEntityUnderCodeAndNameKeys()
        {
            var oldMillisecond = BaseSystemInfo.MemoryCacheMillisecond;
            BaseSystemInfo.MemoryCacheMillisecond = 60000;
            var suffix = Guid.NewGuid().ToString("N");
            var entity = new BaseOrganizationEntity { Id = 9001, Code = "R21C" + suffix, Name = "R21N" + suffix };
            try
            {
                BaseOrganizationManager.SetCache(entity);

                // 修复前：GetCacheByKey 丢弃返回值恒为 null
                var byKey = BaseOrganizationManager.GetCacheByKey("O:" + entity.Id);
                Assert.NotNull(byKey);
                Assert.Equal(entity.Id, byKey!.Id);

                // 修复前：OBC:/OBN: 写入的是 string，读取方期望实体
                Assert.IsType<BaseOrganizationEntity>(MemoryUtil.Get("OBC:" + entity.Code));
                Assert.IsType<BaseOrganizationEntity>(MemoryUtil.Get("OBN:" + entity.Name));
                Assert.Same(entity, BaseOrganizationManager.GetEntityByCodeByCache(entity.Code));
                Assert.Same(entity, BaseOrganizationManager.GetEntityByNameByCache(entity.Name));
            }
            finally
            {
                CacheUtil.Remove("O:" + entity.Id);
                CacheUtil.Remove("OBC:" + entity.Code);
                CacheUtil.Remove("OBN:" + entity.Name);
                BaseSystemInfo.MemoryCacheMillisecond = oldMillisecond;
            }
        }

        [Fact]
        public void BaseRoleManager_RemoveCache_ClearsActualListAndCompanyTableCache()
        {
            var ttl = TimeSpan.FromMinutes(5);
            var listKey = "List.Base.BaseRole";
            var tableKey = "Dt.BaseRole.5.0";
            var legacyListKey = "List.Base.Role";
            try
            {
                CacheUtil.Set(listKey, "list", ttl);
                CacheUtil.Set(tableKey, "table", ttl);
                CacheUtil.Set(legacyListKey, "legacy", ttl);

                var manager = new BaseRoleManager(new BaseUserInfo { Id = "1", CompanyId = "5" }) { CurrentTableName = "BaseRole" };
                manager.RemoveCache();

                Assert.False(CacheUtil.Contains(listKey));
                Assert.False(CacheUtil.Contains(tableKey));
                Assert.False(CacheUtil.Contains(legacyListKey));
            }
            finally
            {
                CacheUtil.Remove(listKey);
                CacheUtil.Remove(tableKey);
                CacheUtil.Remove(legacyListKey);
            }
        }

        [Fact]
        public void BaseModuleManager_RemoveCache_ClearsModuleListAndTreeCache()
        {
            var ttl = TimeSpan.FromMinutes(5);
            var listKey = "List.Base.BaseModule";
            var treeKey1 = "Dt.BaseModuleTree.1";
            var treeKey0 = "Dt.BaseModuleTree.0";
            try
            {
                CacheUtil.Set(listKey, "list", ttl);
                CacheUtil.Set(treeKey1, "tree1", ttl);
                CacheUtil.Set(treeKey0, "tree0", ttl);

                var manager = new BaseModuleManager { CurrentTableName = "BaseModule" };
                manager.RemoveCache();

                Assert.False(CacheUtil.Contains(listKey));
                Assert.False(CacheUtil.Contains(treeKey1));
                Assert.False(CacheUtil.Contains(treeKey0));
            }
            finally
            {
                CacheUtil.Remove(listKey);
                CacheUtil.Remove(treeKey1);
                CacheUtil.Remove(treeKey0);
            }
        }

        [Fact]
        public void BaseParameterManager_RemoveCache_ClearsCompanyTableAndParameterPrefix()
        {
            var ttl = TimeSpan.FromMinutes(5);
            var tableName = "Round21Parameter";
            var tableKey = "Dt." + tableName + ".7.0";
            var parameterKey = "Parameter:" + tableName + ":Cat:1:Code";
            var lookalikeKey = "Parameter:Round21ParameterX:Cat:1:Code";
            try
            {
                CacheUtil.Set(tableKey, "table", ttl);
                CacheUtil.Set(parameterKey, "value", ttl);
                CacheUtil.Set(lookalikeKey, "other", ttl);

                var manager = new BaseParameterManager(new BaseUserInfo { Id = "1", CompanyId = "7" }) { CurrentTableName = tableName };
                manager.RemoveCache();

                Assert.False(CacheUtil.Contains(tableKey));
                Assert.False(CacheUtil.Contains(parameterKey));
                Assert.True(CacheUtil.Contains(lookalikeKey)); // 不能误删其它表的 Parameter 缓存
            }
            finally
            {
                CacheUtil.Remove(tableKey);
                CacheUtil.Remove(parameterKey);
                CacheUtil.Remove(lookalikeKey);
            }
        }

        [Fact]
        public void BaseUserRoleManager_RemoveCache_ClearsCompanyTableCache()
        {
            var ttl = TimeSpan.FromMinutes(5);
            var tableKey = "Dt.Round21UserRole.8.0";
            var permissionKey = "P.Base.55";
            var otherSystemPermissionKey = "P.OtherSys.55";
            try
            {
                CacheUtil.Set(tableKey, "table", ttl);
                CacheUtil.Set(permissionKey, "perm", ttl);
                CacheUtil.Set(otherSystemPermissionKey, "perm-other", ttl);

                var manager = new BaseUserRoleManager(new BaseUserInfo { Id = "3", CompanyId = "8", SystemCode = "Base" }) { CurrentTableName = "Round21UserRole" };
                manager.RemoveCache();

                Assert.False(CacheUtil.Contains(tableKey));
                Assert.False(CacheUtil.Contains(permissionKey));
                Assert.True(CacheUtil.Contains(otherSystemPermissionKey)); // 不误删其它子系统的权限缓存
            }
            finally
            {
                CacheUtil.Remove(tableKey);
                CacheUtil.Remove(permissionKey);
                CacheUtil.Remove(otherSystemPermissionKey);
            }
        }

        private sealed class DemoEntity
        {
            public int Id { get; set; }
        }
    }
}
