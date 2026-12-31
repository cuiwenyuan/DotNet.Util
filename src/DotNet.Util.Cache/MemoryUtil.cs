using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
#if NET462_OR_GREATER
using System.Web;
using System.Web.Caching;
#elif NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER
using Microsoft.Extensions.Caching.Memory;
#endif
namespace DotNet.Util
{
    /// <summary>
    /// MemoryCache缓存辅助类
    /// </summary>
    public static class MemoryUtil
    {
#if NET462_OR_GREATER
        //HttpRuntime.Cache可用于Web和WinForm
        static readonly Cache Cache = HttpRuntime.Cache;
#elif NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER
        static MemoryCache Cache = new MemoryCache(new MemoryCacheOptions());
#endif
        /// <summary>
        /// 是否存在指定CacheKey
        /// </summary>
        /// <param name="cacheKey">缓存的key</param>
        /// <returns></returns>
        public static bool Contains(string cacheKey)
        {
#if NET462_OR_GREATER
            return !cacheKey.IsNullOrEmpty() && Cache[cacheKey] != null;
#elif NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER
            object obj = null;
            if (!cacheKey.IsNullOrEmpty() && Cache.TryGetValue(cacheKey, out obj))
            {
                return true;
            }
            else
            {
                return false;
            }
#endif
        }

        /// <summary>
        /// 获取当前应用程序指定CacheKey的Cache值
        /// </summary>
        /// <param name="cacheKey">缓存的key</param>
        /// <returns></returns>
        public static object Get(string cacheKey)
        {
#if NET462_OR_GREATER
            // 兼容性修复：net4x 的 HttpRuntime.Cache 索引器/Remove 对 null key 抛 ArgumentNullException，
            // 而 netstandard/net5+ 分支对空 key 返回 default/false，此处统一为空 key 返回 null
            if (cacheKey.IsNullOrEmpty())
            {
                return null;
            }
            return Cache[cacheKey];
#elif NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER
            object obj = null;
            if (!cacheKey.IsNullOrEmpty() && Cache.TryGetValue(cacheKey, out obj))
            {
                return obj;
            }
            else
            {
                return default(object);
            }
#endif
        }

        /// <summary>
        /// 获取当前应用程序指定CacheKey的Cache值
        /// </summary>
        /// <param name="cacheKey">缓存的key</param>
        /// <returns></returns>
        public static T Get<T>(string cacheKey)
        {
            var obj = Get(cacheKey);
            return obj == null ? default(T) : (T)obj;
        }

        /// <summary>
        /// 设置当前应用程序指定CacheKey的Cache值
        /// </summary>
        /// <param name="cacheKey">缓存的key</param>
        /// <param name="cacheValue">缓存的对象</param>
        public static void Set(string cacheKey, object cacheValue)
        {
            //向cacheKey对象插入项,使用此方法改写具有相同cacheKey的现有cacheKey项。
#if NET462_OR_GREATER
            Cache.Insert(cacheKey, cacheValue);
#elif NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER
            //修复：原分支漏写 || NET5_0_OR_GREATER，导致 net5.0+（含 net8.0）下该方法体为空、Set 静默不生效
            Cache.Set(cacheKey, cacheValue);
#endif
        }
#if NET462_OR_GREATER
        /// <summary>
        /// 设置当前应用程序指定CacheKey的Cache值
        /// </summary>
        /// <param name="cacheKey"></param>
        /// <param name="cacheValue"></param>
        /// <param name="slidingExpiration">弹性过期</param>
        public static void Set(string cacheKey, object cacheValue, TimeSpan slidingExpiration)
        {
            //注意两种过期策略只能使用其中一种
            Cache.Insert(cacheKey, cacheValue, null, Cache.NoAbsoluteExpiration, slidingExpiration, CacheItemPriority.High, CacheItemRemovedCallback);
        }

        /// <summary>
        /// 设置当前应用程序指定CacheKey的Cache值
        /// </summary>
        /// <param name="cacheKey"></param>
        /// <param name="t"></param>
        /// <param name="slidingExpiration">弹性过期</param>
        public static void Set<T>(string cacheKey, T t, TimeSpan slidingExpiration)
        {
            //注意两种过期策略只能使用其中一种
            Cache.Insert(cacheKey, t, null, Cache.NoAbsoluteExpiration, slidingExpiration, CacheItemPriority.High, CacheItemRemovedCallback);
        }

        /// <summary>
        /// 设置当前应用程序指定CacheKey的Cache值
        /// </summary>
        /// <param name="cacheKey"></param>
        /// <param name="cacheValue"></param>
        /// <param name="absoluteExpiration">绝对过期</param>
        public static void Set(string cacheKey, object cacheValue, DateTime absoluteExpiration)
        {
            Cache.Insert(cacheKey, cacheValue, null, absoluteExpiration, TimeSpan.Zero, CacheItemPriority.High, CacheItemRemovedCallback);
        }

        /// <summary>
        /// 设置当前应用程序指定CacheKey的Cache值
        /// </summary>
        /// <param name="cacheKey"></param>
        /// <param name="cacheValue"></param>
        /// <param name="dependencies"></param>
        /// <param name="absoluteExpiration">绝对过期</param>
        /// <param name="slidingExpiration">弹性过期</param>
        /// <param name="cacheItemPriority"></param>
        /// <param name="onRemoveCallback"></param>
        public static void Set(string cacheKey, object cacheValue, CacheDependency dependencies, DateTime absoluteExpiration, TimeSpan slidingExpiration, CacheItemPriority cacheItemPriority, CacheItemRemovedCallback onRemoveCallback)
        {
            //将指定项添加到 Cache 对象，该对象具有依赖项、过期和优先级策略以及一个委托（可用于在从 Cache 移除插入项时通知应用程序）。如果 Cache 中已保存了具有相同 key 参数的项，则对此方法的调用将失败。若要使用相同的 key 参数改写现有的 Cache 项，请使用 Insert 方法.
            // 修复 C7：原实现丢弃 dependencies 且用 Cache.Add（同名 key 已存在时不会覆盖）；
            // Set 语义应为 Insert（覆盖同名 key），并尊重传入的 dependencies / slidingExpiration。
            Cache.Insert(cacheKey, cacheValue, dependencies, absoluteExpiration, slidingExpiration, cacheItemPriority, onRemoveCallback);
        }

        /// <summary>
        /// 移除缓存
        /// </summary>
        /// <param name="cacheKey"></param>
        public static bool Remove(string cacheKey)
        {
            // 兼容性修复：与 netstandard/net5+ 分支一致，空 key 直接返回 false，
            // 避免 net4x 的 Cache.Remove(null) 抛 ArgumentNullException
            return !cacheKey.IsNullOrEmpty() && Cache.Remove(cacheKey) != null;
        }
        /// <summary>
        /// 这个不能固定  
        /// </summary>
        public static object UserLock = new object();
        /// <summary>
        /// 缓存失效回调
        /// </summary>
        /// <param name="cacheKey">缓存key值</param>
        /// <param name="cacheValue">缓存的对象</param>
        /// <param name="reasonToRemove">缓存移出原因</param>
        public static void CacheItemRemovedCallback(string cacheKey, object cacheValue, CacheItemRemovedReason reasonToRemove)
        {
            if (BaseSystemInfo.LogCache)
            {
                var sb = PoolUtil.StringBuilder.Get();
                sb.Append(
                    string.Format("Cache Key: {0} invalid at {1} with reason {2}",
                        new object[]
                        {
                            cacheKey, DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture),
                            reasonToRemove.ToString()
                        }));
                LogUtil.WriteLog(sb.Return(), "Cache", null, "Cache");
            }
        }
#elif NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER
        /// <summary>
        /// 设置当前应用程序指定CacheKey的Cache值
        /// </summary>
        /// <param name="cacheKey"></param>
        /// <param name="cacheValue"></param>
        /// <param name="slidingExpiration">弹性过期</param>
        /// <param name="cacheItemPriority">优先级</param>
        public static void Set(string cacheKey, object cacheValue, TimeSpan slidingExpiration, CacheItemPriority cacheItemPriority = CacheItemPriority.High)
        {
            Cache.Set(cacheKey, cacheValue, CreateSlidingOptions(slidingExpiration, cacheItemPriority));
        }

        /// <summary>
        /// 设置当前应用程序指定CacheKey的Cache值
        /// </summary>
        /// <param name="cacheKey"></param>
        /// <param name="t"></param>
        /// <param name="slidingExpiration">弹性过期</param>
        /// <param name="cacheItemPriority">优先级</param>
        public static void Set<T>(string cacheKey, T t, TimeSpan slidingExpiration, CacheItemPriority cacheItemPriority = CacheItemPriority.High)
        {
            Cache.Set(cacheKey, t, CreateSlidingOptions(slidingExpiration, cacheItemPriority));
        }

        /// <summary>
        /// 设置当前应用程序指定CacheKey的Cache值
        /// </summary>
        /// <param name="cacheKey"></param>
        /// <param name="cacheValue"></param>
        /// <param name="absoluteExpiration">绝对过期</param>
        /// <param name="cacheItemPriority">优先级</param>
        public static void Set(string cacheKey, object cacheValue, DateTime absoluteExpiration, CacheItemPriority cacheItemPriority = CacheItemPriority.High)
        {
            Cache.Set(cacheKey, cacheValue, CreateAbsoluteOptions(absoluteExpiration, cacheItemPriority));
        }

        /// <summary>
        /// 设置当前应用程序指定CacheKey的Cache值
        /// </summary>
        /// <param name="cacheKey"></param>
        /// <param name="cacheValue"></param>
        /// <param name="absoluteExpiration">绝对过期</param>
        /// <param name="slidingExpiration">弹性过期</param>
        /// <param name="cacheItemPriority">优先级</param>
        public static void Set(string cacheKey, object cacheValue, DateTime absoluteExpiration, TimeSpan slidingExpiration, CacheItemPriority cacheItemPriority = CacheItemPriority.High)
        {
            Cache.Set(cacheKey, cacheValue, CreateExpirationOptions(absoluteExpiration, slidingExpiration, cacheItemPriority));
        }

        private static MemoryCacheEntryOptions CreateSlidingOptions(TimeSpan slidingExpiration, CacheItemPriority cacheItemPriority)
        {
            var options = new MemoryCacheEntryOptions
            {
                Priority = cacheItemPriority
            };
            if (slidingExpiration > TimeSpan.Zero)
            {
                options.SlidingExpiration = slidingExpiration;
            }
            return options.RegisterPostEvictionCallback(MyCallback);
        }

        private static MemoryCacheEntryOptions CreateAbsoluteOptions(DateTime absoluteExpiration, CacheItemPriority cacheItemPriority)
        {
            return CreateExpirationOptions(absoluteExpiration, TimeSpan.Zero, cacheItemPriority);
        }

        private static MemoryCacheEntryOptions CreateExpirationOptions(DateTime absoluteExpiration, TimeSpan slidingExpiration, CacheItemPriority cacheItemPriority)
        {
            var options = new MemoryCacheEntryOptions
            {
                Priority = cacheItemPriority
            };
            if (slidingExpiration > TimeSpan.Zero)
            {
                options.SlidingExpiration = slidingExpiration;
            }
            if (absoluteExpiration != DateTime.MaxValue && absoluteExpiration != DateTime.MinValue)
            {
                var kind = absoluteExpiration.Kind == DateTimeKind.Unspecified ? DateTimeKind.Local : absoluteExpiration.Kind;
                options.AbsoluteExpiration = new DateTimeOffset(DateTime.SpecifyKind(absoluteExpiration, kind));
            }
            return options.RegisterPostEvictionCallback(MyCallback);
        }

        /// <summary>
        /// 移除缓存
        /// </summary>
        /// <param name="cacheKey"></param>
        public static bool Remove(string cacheKey)
        {
            try
            {
                // 修复 C7：与 NET462 分支 "Cache.Remove(cacheKey) != null" 语义对齐，
                // 原实现无论 key 是否存在都返回 true，调用方无法判断缓存是否真的命中。
                if (cacheKey.IsNullOrEmpty()) return false;
                if (!Cache.TryGetValue(cacheKey, out _)) return false;
                Cache.Remove(cacheKey);
                return true;
            }
            catch (Exception ex)
            {
                LogUtil.WriteException(ex);
                return false;
            }

        }

        /// <summary>
        /// 缓存失效回调
        /// </summary>
        /// <param name="cacheKey">缓存key值</param>
        /// <param name="cacheValue">缓存的对象</param>
        /// <param name="reason">缓存移出原因</param>
        /// <param name="state"></param>
        private static void MyCallback(object cacheKey, object cacheValue, EvictionReason reason, object state)
        {
            // 修复 B-3：与 NET462 分支 CacheItemRemovedCallback 保持一致，
            // 缓存淘汰回调在未开启缓存日志时不应无条件拼串并写日志。
            if (!BaseSystemInfo.LogCache) return;

            var sb = PoolUtil.StringBuilder.Get();
            sb.Append(
            string.Format("Cache Key: {0} invalid at {1} with reason {2}",
                new object[]
                {
                    cacheKey, DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture), reason.ToString()
                }));
            LogUtil.WriteLog(sb.Return(), "Cache", null, "Cache");
        }
#endif
        /// <summary>
        /// 删除所有缓存
        /// </summary>
        public static void RemoveAll()
        {
#if NET462_OR_GREATER
            var keys = GetAllKeys();
            foreach (var key in keys)
            {
                Cache.Remove(key);
            }
#elif NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER
            Cache.Compact(1.0);
#endif
        }
        /// <summary>
        /// 删除匹配到的缓存
        /// </summary>
        /// <param name="pattern"></param>
        /// <returns></returns>
        public static void RemoveByRegex(string pattern)
        {
            var ils = SearchByRegex(pattern);
            foreach (var s in ils)
            {
                Remove(s);
            }
        }

        /// <summary>
        /// 搜索 匹配到的缓存
        /// </summary>
        /// <param name="pattern"></param>
        /// <returns></returns>
        // 修复 P3：缓存已编译的 Regex，避免每次 RemoveByRegex/SearchByRegex 都重新 JIT 编译模式串（实测 5.66x）。
        // 上限 64 条，超出时整体清空，防止动态 pattern 无限堆积。
        private static readonly ConcurrentDictionary<string, Regex> RegexCache = new ConcurrentDictionary<string, Regex>(StringComparer.Ordinal);
        private const int MaxCachedRegexes = 64;

        public static IList<string> SearchByRegex(string pattern)
        {
            var cacheKeys = GetAllKeys();
            var regex = RegexCache.GetOrAdd(pattern, p =>
            {
                if (RegexCache.Count >= MaxCachedRegexes)
                {
                    RegexCache.Clear();
                }
                // 修复 R14-10：与 RedisUtil.RemoveByRegex 一致加 1 秒超时，避免动态 pattern 长时间阻塞
                return new Regex(p, RegexOptions.Singleline | RegexOptions.Compiled | RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
            });
            var l = cacheKeys.Where(k => regex.IsMatch(k)).ToList();
            return l.AsReadOnly();
        }

        /// <summary>
        /// 获取所有缓存键
        /// </summary>
        /// <returns></returns>
        public static List<string> GetAllKeys()
        {
            var keys = new List<string>();
#if NET462_OR_GREATER
            var iDictionaryEnumerator = Cache.GetEnumerator();
            while (iDictionaryEnumerator.MoveNext())
            {
                keys.Add(Convert.ToString(iDictionaryEnumerator.Key));
            }
#elif NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER
            // 修复（缓存性能）：原实现每次 GetAllKeys 都重新反射查找字段、并把 _stringEntries / _nonStringEntries
            // 合并复制到临时 Dictionary（值全量拷贝）；现缓存反射结果，并直接遍历内部条目集合，不再复制条目。
            foreach (var entries in GetMemoryCacheEntryDictionaries())
            {
                foreach (DictionaryEntry cacheItem in entries)
                {
                    if (cacheItem.Key != null)
                    {
                        keys.Add(cacheItem.Key.ToString());
                    }
                }
            }
#endif
            return keys;
        }

#if NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER
        private static readonly object CacheAccessorLock = new object();
        private static bool _cacheAccessorResolved;
        private static FieldInfo _entriesField;
        private static FieldInfo _coherentStateField;
        private static FieldInfo _coherentEntriesField;
        private static PropertyInfo _entriesCollectionProperty;
        private static FieldInfo _stringEntriesField;
        private static FieldInfo _nonStringEntriesField;

        private static void ResolveCacheAccessors()
        {
            if (_cacheAccessorResolved)
            {
                return;
            }
            lock (CacheAccessorLock)
            {
                if (_cacheAccessorResolved)
                {
                    return;
                }
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var cacheType = Cache.GetType();
                _entriesField = cacheType.GetField("_entries", flags);
                _coherentStateField = cacheType.GetField("_coherentState", flags);
                var coherentState = _coherentStateField?.GetValue(Cache);
                var coherentType = coherentState?.GetType();
                if (coherentType != null)
                {
                    _coherentEntriesField = coherentType.GetField("_entries", flags);
                    _entriesCollectionProperty = coherentType.GetProperty("EntriesCollection", flags);
                    _stringEntriesField = coherentType.GetField("_stringEntries", flags);
                    _nonStringEntriesField = coherentType.GetField("_nonStringEntries", flags);
                }
                _cacheAccessorResolved = true;
            }
        }

        private static List<IDictionary> GetMemoryCacheEntryDictionaries()
        {
            ResolveCacheAccessors();

            // 路径 1：早期版本 MemoryCache 直接持有 _entries
            if (_entriesField != null && _entriesField.GetValue(Cache) is IDictionary directEntries)
            {
                return new List<IDictionary> { directEntries };
            }

            // 路径 2：_coherentState（MemoryCache+CoherentState）
            var coherentState = _coherentStateField?.GetValue(Cache);
            if (coherentState != null)
            {
                // 2a：旧版 CoherentState._entries / EntriesCollection
                if (_coherentEntriesField?.GetValue(coherentState) is IDictionary legacyFieldEntries)
                {
                    return new List<IDictionary> { legacyFieldEntries };
                }
                if (_entriesCollectionProperty?.GetValue(coherentState) is IDictionary legacyPropertyEntries)
                {
                    return new List<IDictionary> { legacyPropertyEntries };
                }

                // 2b：修复 B-12。Microsoft.Extensions.Caching.Memory 8.x / 10.x 已把条目拆成
                // _stringEntries（string 键）与 _nonStringEntries（非 string 键）两个 ConcurrentDictionary，
                // 不再有 _entries / EntriesCollection。原实现在这些版本上反射拿不到任何东西，
                // 静默返回 null → GetAllKeys() 返回空列表 → SearchByRegex 返回空 → RemoveByRegex 静默不删任何缓存。
                // 这里返回两个字典的引用列表直接遍历，不再合并复制整张字典。
                var dictionaries = new List<IDictionary>(2);
                if (_stringEntriesField?.GetValue(coherentState) is IDictionary stringEntries)
                {
                    dictionaries.Add(stringEntries);
                }
                if (_nonStringEntriesField?.GetValue(coherentState) is IDictionary nonStringEntries)
                {
                    dictionaries.Add(nonStringEntries);
                }
                if (dictionaries.Count > 0)
                {
                    return dictionaries;
                }
            }

            // 修复 B-12：反射路径全部失败时不再静默返回 null。
            // 静默返回 null 会让 RemoveByRegex 看起来执行成功、实际一条缓存都没删，
            // 这类失效在生产环境极难定位，因此这里改为显式抛异常。
            var cacheType = Cache.GetType();
            throw new InvalidOperationException(
                $"无法从 {cacheType.FullName}（程序集 {cacheType.Assembly.GetName().Name} {cacheType.Assembly.GetName().Version}）" +
                "反射取得内部缓存条目集合，已尝试：MemoryCache._entries、" +
                "CoherentState._entries、CoherentState.EntriesCollection、" +
                "CoherentState._stringEntries / CoherentState._nonStringEntries。" +
                "当前 Microsoft.Extensions.Caching.Memory 版本的内部结构可能已变更，" +
                "GetAllKeys / SearchByRegex / RemoveByRegex 无法工作，请升级本方法以适配新的内部结构。");
        }
#endif
    }
}
