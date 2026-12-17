using NewLife.Collections;
using System;
using System.IO;
using System.Text;
using System.Threading;

namespace DotNet.Util
{
    /// <summary>对象池</summary>
    /// <remarks>
    /// 文档 https://www.yuque.com/smartstone/nx/object_pool
    /// </remarks>
    public static partial class PoolUtil
    {
        #region StringBuilder
        /// <summary>字符串构建器池</summary>
        public static IPool<StringBuilder> StringBuilder { get; set; } = new StringBuilderPool();

        /// <summary>归还一个字符串构建器到对象池</summary>
        /// <param name="sb">StringBuilder</param>
        /// <param name="returnResult">是否需要返回结果</param>
        /// <returns></returns>
        public static String Return(this StringBuilder sb, Boolean returnResult = true)
        {
            if (sb == null) return null;

            var str = returnResult ? sb.ToString() : null;

            PoolUtil.StringBuilder.Return(sb);

            return str;
        }

        #region StringBuilderPool

        /// <summary>字符串构建器池</summary>
        public class StringBuilderPool : Pool<StringBuilder>
        {
            /// <summary>初始容量。默认最大字符数的初始值100</summary>
            public Int32 InitialCapacity { get; set; } = 100;

            /// <summary>最大容量。超过该大小时不进入池内，默认4k</summary>
            public Int32 MaximumCapacity { get; set; } = 4 * 1024;

            /// <summary>创建</summary>
            /// <returns></returns>
            protected override StringBuilder OnCreate() => new(InitialCapacity);

            /// <summary>归还</summary>
            /// <param name="sb"></param>
            /// <returns></returns>
            public override Boolean Return(StringBuilder sb)
            {
                if (sb == null) return false;

                if (sb.Capacity > MaximumCapacity)
                {
                    return false;
                }

                sb.Clear();

                // 修复 P-1：必须调用 base.Return 才会真正放回池内。
                // NewLife 的 Pool<T>.Return 是 virtual 且其实现本身就是「写入热点槽/内部数组」，
                // 覆写后若不调用 base，池永远为空，Get() 每次都会走 OnCreate() 新建实例，
                // 使对象池完全失效（实测 272 B/次分配、池内驻留 0）。
                return base.Return(sb);
            }
        }

        #endregion

        #endregion

        #region MemoryStream
        /// <summary>内存流池</summary>
        public static IPool<MemoryStream> MemoryStream { get; set; } = new MemoryStreamPool();

        /// <summary>归还一个内存流到对象池</summary>
        /// <param name="ms"></param>
        /// <param name="returnResult">是否需要返回结果</param>
        /// <returns></returns>
        public static Byte[] Return(this MemoryStream ms, Boolean returnResult = true)
        {
            if (ms == null)
            {
                return null;
            }

            var buf = returnResult ? ms.ToArray() : null;

            //修复：归还到本类自定义池 PoolUtil.MemoryStream（原误用 NewLife 默认全局池 Pool.MemoryStream，导致自定义池策略失效）
            PoolUtil.MemoryStream.Return(ms);

            return buf;
        }

        #region MemoryStreamPool

        /// <summary>内存流池</summary>
        public class MemoryStreamPool : Pool<MemoryStream>
        {
            /// <summary>初始容量。默认1024个</summary>
            public Int32 InitialCapacity { get; set; } = 1024;

            /// <summary>最大容量。超过该大小时不进入池内，默认64k</summary>
            public Int32 MaximumCapacity { get; set; } = 64 * 1024;

            /// <summary>创建</summary>
            /// <returns></returns>
            protected override MemoryStream OnCreate() => new(InitialCapacity);

            /// <summary>归还</summary>
            /// <param name="ms"></param>
            /// <returns></returns>
            public override Boolean Return(MemoryStream ms)
            {
                if (ms == null) return false;

                if (ms.Capacity > MaximumCapacity) return false;

                ms.Position = 0;
                ms.SetLength(0);

                // 修复 P-1：同 StringBuilderPool，必须调用 base.Return 才会真正放回池内。
                return base.Return(ms);
            }
        }


        #endregion

        #endregion
    }
}