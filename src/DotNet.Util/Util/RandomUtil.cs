//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Security.Cryptography;

namespace DotNet.Util
{
    /// <summary>
    /// BaseRandom
    /// 产生随机数
    ///
    /// 随机数管理，最大值、最小值可以自己进行设定。
    ///
    /// 修改记录
    ///
    ///     2021.08.05 版本：4.0 Troy.Cui	简化方法名，去掉Random。
    ///     2009.07.08 版本：3.0 JiRiGaLa	更新完善程序，将方法修改为静态方法。
    ///		2007.06.30 版本：3.2 JiRiGaLa   产生随机字符。
    ///		2006.02.05 版本：3.1 JiRiGaLa   重新调整主键的规范化。
    ///		2004.11.12 版本：3.0 JiRiGaLa   最后修改，改进成以后可以扩展到多种数据库的结构形式。
    ///	    2004.11.12 版本：3.0 JiRiGaLa   一些方法改进，主键格式优化，基本上看上去还过得去了。
    ///     2005.03.07 版本：2.0 JiRiGaLa   2005.03.07 更新程序排版。
    ///     2005.08.13 版本：1.0 JiRiGaLa   参数格式标准化。
    ///
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2007.06.30</date>
    /// </author>
    /// </summary>
    /// <remarks>
    /// 使用加密安全的随机数源（RandomNumberGenerator），线程安全。
    /// </remarks>
    public partial class RandomUtil
    {
        /// <summary>
        /// 最小值
        /// </summary>
        public static int Minimum = 100000;
        /// <summary>
        /// 最大值
        /// </summary>
        public static int Maximal = 999999;
        /// <summary>
        /// 随机数长度
        /// </summary>
        public static int RandomLength = 6;

        private const string _randomString = "0123456789ABCDEFGHIJKLMNPQRSTUVWXYZ";
        private const string _randomNumber = "0123456789";
        private static readonly RandomNumberGenerator _rng = RandomNumberGenerator.Create();

        /// <summary>
        /// 生成 [minInclusive, maxExclusive) 范围内的加密安全随机整数。
        /// RandomNumberGenerator.GetInt32 仅 net6+ 可用，此处用字节重采样以兼容 net462/netstandard2.0。
        /// </summary>
        private static int NextInt(long minInclusive, long maxExclusive)
        {
            if (minInclusive >= maxExclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "max must be greater than min.");
            }
            // 修复 R19：minInclusive/maxExclusive 改为 long 计算跨度，避免 GetRandom(0, int.MaxValue) 上界 +1 溢出 int；
            // 完整 [int.MinValue, int.MaxValue] 的跨度可达 2^32，用 64 位随机数取模避免 (uint) 截断为 0 导致除零。
            var range = (ulong)(maxExclusive - minInclusive);
            var buffer = new byte[8];
            ulong value;
            // 拒绝采样以避免取模偏差
            var limit = ulong.MaxValue - (ulong.MaxValue % range);
            do
            {
                _rng.GetBytes(buffer);
                value = BitConverter.ToUInt64(buffer, 0);
            } while (value >= limit);
            return (int)(minInclusive + (long)(value % range));
        }

        #region public static string GetString() 产生随机字符
        /// <summary>
        /// 产生随机字符
        /// </summary>
        /// <returns>字符串</returns>
        public static string GetString(int length = 0)
        {
            if (length <= 0)
            {
                length = RandomLength;
            }
            //修复：用 StringBuilder 替代循环字符串拼接，避免 O(n²)
            var result = new System.Text.StringBuilder(length);
            for (var i = 0; i < length; i++)
            {
                var r = NextInt(0, _randomString.Length);
                result.Append(_randomString[r]);
            }
            return result.ToString();
        }
        #endregion

        #region public static string GetNumber() 产生随机整数
        /// <summary>
        /// 产生随机整数
        /// </summary>
        /// <returns>整数字符串</returns>
        public static string GetNumber(int length = 0)
        {
            if (length <= 0)
            {
                length = RandomLength;
            }
            //修复：用 StringBuilder 替代循环字符串拼接，避免 O(n²)
            var result = new System.Text.StringBuilder(length);
            for (var i = 0; i < length; i++)
            {
                var r = NextInt(0, _randomNumber.Length);
                result.Append(_randomNumber[r]);
            }
            return result.ToString();
        }
        #endregion

        #region public static int GetRandom()
        /// <summary>
        /// 产生随机数
        /// </summary>
        /// <returns>随机数</returns>
        public static int GetRandom()
        {
            //修复：NextInt 上界为开区间，需 +1 才能取到 Maximal（如 999999）；转 long 防 int.MaxValue 溢出
            return NextInt(Minimum, (long)Maximal + 1);
        }
        #endregion

        #region public static int GetRandom(int minimum, int maximal)
        /// <summary>
        /// 产生随机数
        /// </summary>
        /// <param name="minimum">最小值</param>
        /// <param name="maximal">最大值</param>
        /// <returns>随机数</returns>
        public static int GetRandom(int minimum, int maximal)
        {
            //修复：maximal 按文档含义为最大值（包含），NextInt 上界为开区间需 +1；转 long 防 int.MaxValue 溢出
            return NextInt(minimum, (long)maximal + 1);
        }
        #endregion
    }
}
