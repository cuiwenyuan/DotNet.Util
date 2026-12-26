#if NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER
using Microsoft.AspNetCore.Http;
using System;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;

namespace DotNet.Util
{

    /// <summary>
    /// HttpContext 上下文实用类
    /// </summary>
    //[SkipScan]
    public static class HttpContextUtil
    {
        private static Func<object> _asyncLocalAccessor;
        private static Tuple<Type, Func<object, object>> _valueAccessor;

        /// <summary>
        /// 获取当前 HttpContext 对象
        /// </summary>
        /// <returns>未注册 HttpContextAccessor 或无当前请求时返回 null</returns>
        public static HttpContext GetCurrentHttpContext()
        {
            var asyncLocal = (_asyncLocalAccessor ??= CreateAsyncLocalAccessor())();
            if (asyncLocal == null) return null;

            var asyncLocalType = asyncLocal.GetType();
            // 同时兼容 AsyncLocal&lt;HttpContext&gt;（Microsoft.AspNetCore.Http 2.x）与
            // AsyncLocal&lt;HttpContextHolder&gt;（ASP.NET Core 8+）两种内部实现
            var cached = Volatile.Read(ref _valueAccessor);
            if (cached == null || cached.Item1 != asyncLocalType)
            {
                cached = Tuple.Create(asyncLocalType, CreateValueAccessor(asyncLocalType));
                Volatile.Write(ref _valueAccessor, cached);
            }
            var value = cached.Item2(asyncLocal);
            if (value == null) return null;

            var context = value as HttpContext;
            if (context != null) return context;

            var field = value.GetType().GetField("Context", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return field?.GetValue(value) as HttpContext;
        }

        // 创建异步本地访问器
        private static Func<object> CreateAsyncLocalAccessor()
        {
            var fieldInfo = typeof(HttpContextAccessor).GetField("_httpContextCurrent", BindingFlags.Static | BindingFlags.NonPublic);
            if (fieldInfo == null) return () => null;
            var field = Expression.Field(null, fieldInfo);
            return Expression.Lambda<Func<object>>(Expression.Convert(field, typeof(object))).Compile();
        }

        // 创建 AsyncLocal<T>.Value 读取器
        private static Func<object, object> CreateValueAccessor(Type asyncLocalType)
        {
            if (!asyncLocalType.IsGenericType || asyncLocalType.GetGenericTypeDefinition() != typeof(AsyncLocal<>))
                return _ => null;
            var property = asyncLocalType.GetProperty("Value", BindingFlags.Instance | BindingFlags.Public);
            if (property == null) return _ => null;

            var target = Expression.Parameter(typeof(object));
            var getValue = Expression.Call(Expression.Convert(target, asyncLocalType), property.GetGetMethod());
            return Expression.Lambda<Func<object, object>>(Expression.Convert(getValue, typeof(object)), target).Compile();
        }
    }

}
#endif
