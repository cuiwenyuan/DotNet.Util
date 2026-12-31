using System;

namespace DotNet.Util
{
    /// <summary>
    /// 缓存工厂类
    /// </summary>
    public class CacheUtil
    {
        /// <summary>
        /// 是否启用Redis
        /// </summary>
        public static bool redisEnabled = BaseSystemInfo.RedisEnabled && !BaseSystemInfo.RedisServer.IsNullOrEmpty();

        #region 缓存（创建或刷新）
        /// <summary>
        /// 缓存（创建或刷新）
        /// </summary>
        /// <typeparam name="T">泛型</typeparam>
        /// <param name="cacheKey">缓存的Key</param>
        /// <param name="proc">泛型委托</param>
        /// <param name="isFromCache">是否从缓存获取</param>
        /// <param name="refreshCache">是否强制刷新缓存</param>
        /// <param name="cacheTime">缓存时间（默认1分钟）</param>
        /// <param name="isRedis">是否为Redis</param>
        /// <returns></returns>
        public static T Cache<T>(string cacheKey, Func<T> proc, bool isFromCache = true, bool refreshCache = false, TimeSpan cacheTime = default(TimeSpan), bool isRedis = false)
        {
            if (isRedis && redisEnabled)
            {
                if (cacheTime == default(TimeSpan))
                {
                    //设置默认Redis缓存1毫秒
                    cacheTime = TimeSpan.FromMilliseconds(BaseSystemInfo.RedisCacheMillisecond);
                }
                return RedisCache<T>(cacheKey, proc, isFromCache, refreshCache, cacheTime);
            }
            else
            {
                if (cacheTime == default(TimeSpan))
                {
                    //设置默认Memory缓存1毫秒
                    cacheTime = TimeSpan.FromMilliseconds(BaseSystemInfo.MemoryCacheMillisecond);
                }
                return MemoryCache<T>(cacheKey, proc, isFromCache, refreshCache, cacheTime);
            }
        }
        #endregion

        #region 获取缓存Set

        /// <summary>
        /// 获取缓存
        /// </summary>
        /// <param name="cacheKey">缓存的Key</param>
        /// <param name="t"></param>
        /// <param name="cacheTime"></param>
        /// <param name="isRedis">是否为Redis</param>
        /// <returns></returns>
        public static bool Set<T>(string cacheKey, T t, TimeSpan cacheTime = default(TimeSpan), bool isRedis = false)
        {
            if (isRedis && redisEnabled)
            {
                if (cacheTime == default(TimeSpan))
                {
                    //设置默认Redis缓存1毫秒
                    cacheTime = TimeSpan.FromMilliseconds(BaseSystemInfo.RedisCacheMillisecond);
                }
                return RedisUtil.Set<T>(cacheKey, t, cacheTime);
            }
            else
            {
                if (cacheTime == default(TimeSpan))
                {
                    //设置默认Redis缓存1毫秒
                    cacheTime = TimeSpan.FromMilliseconds(BaseSystemInfo.MemoryCacheMillisecond);
                }
                MemoryUtil.Set<T>(cacheKey, t, cacheTime);
                return true;
            }
        }

        #endregion

        #region 获取缓存GetCache

        /// <summary>
        /// 获取缓存
        /// </summary>
        /// <param name="cacheKey">缓存的Key</param>
        /// <param name="isRedis">是否为Redis</param>
        /// <returns></returns>
        public static T Get<T>(string cacheKey, bool isRedis = false)
        {
            if (isRedis && redisEnabled)
            {
                return RedisUtil.Get<T>(cacheKey);
            }
            else
            {
                return MemoryUtil.Get<T>(cacheKey);
            }
        }

        #endregion

        #region 删除缓存Remove
        /// <summary>
        /// 删除缓存
        /// </summary>
        /// <param name="cacheKey">缓存的Key</param>
        /// <param name="isRedis">是否为Redis</param>
        /// <returns></returns>
        public static bool Remove(string cacheKey, bool isRedis = false)
        {
            if (isRedis && redisEnabled)
            {
                return RedisUtil.Remove(cacheKey);
            }
            else
            {
                return MemoryUtil.Remove(cacheKey);
            }
        }

        /// <summary>
        /// 删除全部缓存
        /// </summary>
        /// <param name="isRedis">是否为Redis</param>
        /// <returns></returns>
        public static void RemoveAllCache(bool isRedis = false)
        {
            if (isRedis && redisEnabled)
            {
                RedisUtil.RemoveAll();
            }
            else
            {
                MemoryUtil.RemoveAll();
            }
        }

        /// <summary>
        /// 删除缓存
        /// </summary>
        /// <param name="pattern">正则</param>
        /// <param name="isRedis">是否为Redis</param>
        /// <returns></returns>
        public static void RemoveByRegex(string pattern, bool isRedis = false)
        {
            if (isRedis && redisEnabled)
            {
                RedisUtil.RemoveByRegex(pattern);
            }
            else
            {
                MemoryUtil.RemoveByRegex(pattern);
            }
        }
        #endregion

        #region Contains
        /// <summary>
        /// 包含
        /// </summary>
        /// <param name="cacheKey">缓存的Key</param>
        /// <param name="isRedis">是否为Redis</param>
        /// <returns></returns>
        public static bool Contains(string cacheKey, bool isRedis = false)
        {
            if (isRedis && redisEnabled)
            {
                return RedisUtil.Contains(cacheKey);
            }
            else
            {
                return MemoryUtil.Contains(cacheKey);
            }
        }

        #endregion

        #region MemoryCache
        /// <summary>
        /// 内存缓存处理 微软
        /// </summary>
        /// <param name="cacheKey">缓存的Key</param>
        /// <param name="proc">处理函数</param>
        /// <param name="isFromCache">是否从缓存读取</param>
        /// <param name="refreshCache">是否强制刷新</param>
        /// <param name="cacheTime"></param>
        /// <returns></returns>
        private static T MemoryCache<T>(string cacheKey, Func<T> proc, bool isFromCache = true, bool refreshCache = false, TimeSpan cacheTime = default(TimeSpan))
        {
            T result;
            // 修复：原实现先 MemoryUtil.Get 判空、再 MemoryUtil.Get 取值，命中路径重复读取两次；
            // 类型不匹配时强转抛 InvalidCastException 被 catch 后每次都重新执行 proc 并刷异常日志（且不修正缓存）。
            // 现单次读取 + 类型判断，类型不匹配视为脏缓存删除后重算。
            var cached = MemoryUtil.Get(cacheKey);
            if (cached != null) //判断是否有缓存
            {
                //已经缓存
                if (refreshCache)//是否强制刷新缓存
                {
                    //强制刷新
                    result = proc();
                    if (result != null)
                    {
                        MemoryUtil.Set(cacheKey, result, cacheTime);
                    }
                }
                else if (cached is T typed)
                {
                    //不强制刷新
                    result = typed;
                }
                else
                {
                    //类型不匹配的脏缓存：删除后按未命中重新计算，避免后续每次调用都走异常分支重复查库
                    MemoryUtil.Remove(cacheKey);
                    result = proc();
                    if (result != null)
                    {
                        MemoryUtil.Set(cacheKey, result, cacheTime);
                    }
                }
            }
            else
            {
                //未缓存
                result = proc();
                if (result != null)
                {
                    MemoryUtil.Set(cacheKey, result, cacheTime);
                }
            }
            return result;
        }
        #endregion

        #region RedisCache
        /// <summary>
        /// 缓存处理 Redis
        /// </summary>
        /// <param name="cacheKey">缓存的Key</param>
        /// <param name="proc">处理函数</param>
        /// <param name="isFromCache">是否从缓存读取</param>
        /// <param name="refreshCache">是否强制刷新</param>
        /// <param name="cacheTime"></param>
        /// <returns></returns>
        private static T RedisCache<T>(string cacheKey, Func<T> proc, bool isFromCache = true, bool refreshCache = false, TimeSpan cacheTime = default(TimeSpan))
        {
            if (cacheTime == default(TimeSpan))
            {
                cacheTime = TimeSpan.FromMilliseconds(30 * 1000);//设置默认缓存30秒
            }
            T result;
            if (isFromCache)
            {
                // 修复：原实现先 RedisUtil.Get<T> 判空、再 RedisUtil.Get<T> 取值，命中路径每次要走两次 Redis 网络往返；
                // 现改为单次读取，缓存命中直接返回（Redis 场景下命中延迟约减半）。
                var cached = RedisUtil.Get<T>(cacheKey);
                if (cached != null) //判断是否有缓存
                {
                    //已经缓存
                    if (refreshCache)//是否强制刷新缓存
                    {
                        //强制刷新
                        result = proc();
                        if (result != null)
                        {
                            RedisUtil.Set(cacheKey, result, cacheTime);
                        }
                    }
                    else
                    {
                        //不强制刷新
                        result = cached;
                    }
                }
                else
                {
                    //未缓存
                    result = proc();
                    if (result != null)
                    {
                        RedisUtil.Set(cacheKey, result, cacheTime);
                    }
                }
            }
            else
            {
                result = proc();
            }
            return result;
        }
        #endregion

    }
}
