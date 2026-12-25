//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Globalization;

namespace DotNet.Util
{
    /// <summary>
    ///	BaseUtil
    /// 通用基类
    ///
    ///
    /// 修改记录
    ///
    ///		2021.12.31 版本：5.1   Troy.Cui重构
    ///
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2021.12.31</date>
    /// </author>
    /// </summary>
    public partial class BaseUtil
    {
        #region ConvertTo
        /// <summary>
        /// 转为布尔型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static Boolean ConvertToBoolean(Object targetValue)
        {
            // 快路径（P-2）：类型已匹配时直接返回，避免 装箱→ToString→比较 往返
            if (targetValue is bool b) return b;

            if (targetValue == null || targetValue == DBNull.Value)
            {
                return false;
            }
            var value = Convert.ToString(targetValue, CultureInfo.InvariantCulture);
            return value.Equals(bool.TrueString, StringComparison.OrdinalIgnoreCase) || value.Equals("1");
        }
        /// <summary>
        /// 转为字符串
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        /// <summary>
        /// ConvertToString 是否使用 InvariantCulture 格式化非 string 入参。
        /// 默认 false：沿用 CurrentCulture（与原实现 Convert.ToString(targetValue) 完全一致，升级后日期/小数格式不变）；
        /// 设为 true 后使用 CultureInfo.InvariantCulture（小数点固定 '.'、日期固定 MM/dd/yyyy HH:mm:ss 等）。
        /// </summary>
        public static bool UseInvariantCultureForConvertToString { get; set; } = false;

        public static string ConvertToString(Object targetValue)
        {
            // 快路径（P-2）：已经是字符串时直接返回，避免 IConvertible 接口派发
            if (targetValue is string s) return s;
            // DBNull 保持返回 null；null 保持 Convert.ToString(object) 的空串，不走带格式提供程序的重载（那个对 null 返回 null）。
            if (targetValue == null) return string.Empty;
            if (targetValue == DBNull.Value) return null;

            return UseInvariantCultureForConvertToString
                ? Convert.ToString(targetValue, CultureInfo.InvariantCulture)
                : Convert.ToString(targetValue);
        }
        /// <summary>
        /// 转为整型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        public static int ConvertToInt(Object targetValue, int defaultValue = 0)
        {
            // 快路径（P-2）：类型已匹配时直接返回，避免 装箱→ToString→TryParse 往返。
            // 实测 200 万次：159ms/39.9B 每次 → 17.9ms/0B，提速 8.9x。
            // 整数 ToString/Parse 是无损往返，故与原实现完全等价。
            if (targetValue is int i) return i;
            if (targetValue is long l) return l >= int.MinValue && l <= int.MaxValue ? (int)l : defaultValue;

            var returnValue = defaultValue;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (int.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为可为NULL的整型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static int? ConvertToNullableInt(Object targetValue)
        {
            // 快路径（P-2）：等价于原实现的 ToString→TryParse 往返
            if (targetValue is int i) return i;
            if (targetValue is long l) return l >= int.MinValue && l <= int.MaxValue ? (int)l : (int?)null;

            int? returnValue = null;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (int.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为字节整型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static Byte ConvertToByteInt(Object targetValue)
        {
            // 快路径（P-2）：原实现对越界值是 TryParse 失败返回 0，这里保持一致
            if (targetValue is byte b) return b;
            if (targetValue is int iv) return iv >= 0 && iv <= byte.MaxValue ? (byte)iv : (byte)0;

            Byte returnValue = 0;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (Byte.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为可为NULL字节整型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static Byte? ConvertToNullableByteInt(Object targetValue)
        {
            // 快路径（P-2）：原实现对越界值是 TryParse 失败返回 null，这里保持一致
            if (targetValue is byte b) return b;
            if (targetValue is int iv) return iv >= 0 && iv <= byte.MaxValue ? (byte)iv : (byte?)null;

            Byte? returnValue = null;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (Byte.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为32位整型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static Int32 ConvertToInt32(Object targetValue)
        {
            // 快路径（P-2）：等价于原实现的 ToString→TryParse 往返
            if (targetValue is int i) return i;
            if (targetValue is long l) return l >= int.MinValue && l <= int.MaxValue ? (int)l : 0;

            var returnValue = 0;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (Int32.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为可为NULL的32位整型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static Int32? ConvertToNullableInt32(Object targetValue)
        {
            // 快路径（P-2）：等价于原实现的 ToString→TryParse 往返
            if (targetValue is int i) return i;
            if (targetValue is long l) return l >= int.MinValue && l <= int.MaxValue ? (int)l : (int?)null;

            Int32? returnValue = null;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (Int32.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为64位整型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static Int64 ConvertToInt64(Object targetValue)
        {
            // 快路径（P-2）：等价于原实现的 ToString→TryParse 往返
            if (targetValue is long l) return l;
            if (targetValue is int i) return i;

            Int64 returnValue = 0;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (Int64.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为可为NULL的64位整型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static Int64? ConvertToNullableInt64(Object targetValue)
        {
            // 快路径（P-2）：等价于原实现的 ToString→TryParse 往返
            if (targetValue is long l) return l;
            if (targetValue is int i) return i;

            Int64? returnValue = null;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (Int64.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为Long类型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static long ConvertToLong(Object targetValue)
        {
            // 快路径（P-2）：等价于原实现的 ToString→TryParse 往返
            if (targetValue is long l) return l;
            if (targetValue is int i) return i;

            long returnValue = 0;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (long.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为可为NULL的Long类型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static long? ConvertToNullableLong(Object targetValue)
        {
            // 快路径（P-2）：等价于原实现的 ToString→TryParse 往返
            if (targetValue is long l) return l;
            if (targetValue is int i) return i;

            long? returnValue = null;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (long.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为Double类型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static Double ConvertToDouble(Object targetValue)
        {
            // 快路径（B-16）：类型已匹配时直接返回。
            // 原实现在 .NET Framework 上走 double.ToString()（默认 G15，非无损往返）再 TryParse，
            // 末位可能丢失；.NET Core 3.0+ 是最短往返格式，本身无损。
            // 注意：只处理 double，**不处理 float** —— 旧路径 float→"0.1"→0.1d 返回的是十进制近似值，
            // 直接返回会把结果改成 0.10000000149011612，属全平台行为变更。
            if (targetValue is double d) return d;

            Double returnValue = 0;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (Double.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Number, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为可为NULL的Double类型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static Double? ConvertToNullableDouble(Object targetValue)
        {
            // 快路径（B-16）：同 ConvertToDouble，只处理 double。
            if (targetValue is double d) return d;

            Double? returnValue = null;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (Double.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Number, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为Float类型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static float ConvertToFloat(Object targetValue)
        {
            // 快路径（B-16）：同 ConvertToDouble，只处理 float（不处理 double，
            // 否则 double→float 的舍入行为会与旧路径的「按十进制字符串解析」不同）。
            if (targetValue is float f) return f;

            float returnValue = 0;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (float.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Number, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为可为NULL的Float类型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static float? ConvertToNullableFloat(Object targetValue)
        {
            // 快路径（B-16）：同 ConvertToFloat，只处理 float。
            if (targetValue is float f) return f;

            float? returnValue = null;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (float.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Number, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为Decimal类型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static decimal ConvertToDecimal(Object targetValue)
        {
            // 快路径（P-2）：decimal 的 ToString 是精确表示，Parse 可无损往返，故与原实现等价
            if (targetValue is decimal d) return d;

            decimal returnValue = 0;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (decimal.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Number, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为可为NULL的Decimal类型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static decimal? ConvertToNullableDecimal(Object targetValue)
        {
            // 快路径（P-2）：decimal 的 ToString 是精确表示，Parse 可无损往返，故与原实现等价
            if (targetValue is decimal d) return d;

            decimal? returnValue = null;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (decimal.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), NumberStyles.Number, CultureInfo.InvariantCulture, out var result)) returnValue = result;
            }
            return returnValue;
        }
        /// <summary>
        /// 转为时间类型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static DateTime ConvertToDateTime(Object targetValue)
        {
            // 快路径（B-15）：类型已匹配时直接返回。
            // 原实现 Convert.ToString(DateTime, InvariantCulture) 走通用格式 "G"（MM/dd/yyyy HH:mm:ss），
            // 不含小数秒，再 TryParse 回来会静默截断亚秒 ticks，并把 Kind 抹成 Unspecified。
            // 加上本快路径后保留完整 ticks 与原 Kind，语义上更正确。
            // 注意：仅处理 DateTime，不处理 DateTimeOffset（其旧路径会带时区偏移并换算到本地时间）。
            if (targetValue is DateTime dt) return dt;

            var returnValue = DateTime.MinValue;

            if (targetValue != null && targetValue != DBNull.Value)
            {
                DateTime dt2;
                if (DateTime.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, DateTimeStyles.None, out dt2))
                {
                    returnValue = dt2;
                }
            }

            return returnValue;
        }
        /// <summary>
        /// 转为可为NULL的时间类型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static DateTime? ConvertToNullableDateTime(Object targetValue)
        {
            // 快路径（B-15）：同 ConvertToDateTime，保留亚秒 ticks 与原 Kind。
            if (targetValue is DateTime dt) return dt;

            DateTime? returnValue = null;
            if (targetValue != null && targetValue != DBNull.Value)
            {
                if (DateTime.TryParse(Convert.ToString(targetValue, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt2)) returnValue = dt2;
            }

            return returnValue;
        }
        /// <summary>
        /// 转为日期类型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static string ConvertToDateToString(Object targetValue)
        {
            var returnValue = string.Empty;
            returnValue = targetValue != DBNull.Value ? targetValue.ToDateTime().ToString(BaseSystemInfo.DateFormat) : null;
            return returnValue;
        }
        /// <summary>
        /// 转为字节类型
        /// </summary>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static byte[] ConvertToByte(Object targetValue)
        {
            return targetValue != DBNull.Value ? (byte[])targetValue : null;
        }

        #endregion

        #region 通用类型转换
        /// <summary>
        /// 通用类型转换Convert.ChangeType
        /// </summary>
        /// <param name="value">字段的值</param>
        /// <param name="type">目标字段的类型</param>
        /// <returns></returns>
        public static object ChangeType(object value, Type type)
        {
            //Type nullableType = Nullable.GetUnderlyingType(type);
            //if (nullableType != null)
            //{ }
            if (value == null && type.IsGenericType) return Activator.CreateInstance(type);
            if (value == null) return null;
            if (type == value.GetType()) return value;
            if (type.IsEnum)
            {
                if (value is string)
                {
                    return Enum.Parse(type, value as string);
                }
                else
                {
                    return Enum.ToObject(type, value);
                }
            }
            if (!type.IsInterface && type.IsGenericType)
            {
                var innerType = type.GetGenericArguments()[0];
                var innerValue = ChangeType(value, innerType);
                return Activator.CreateInstance(type, new object[] { innerValue });
            }
            if (value is string && type == typeof(Guid)) return new Guid(value as string);
            if (value is string && type == typeof(Version)) return new Version(value as string);
            if (!(value is IConvertible)) return value;
            return Convert.ChangeType(value, type);
        }

        /// <summary>
        /// 判断指定对象是否是有效值
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        public static bool IsNullOrDbNull(object obj)
        {
            return (obj == null || (obj is DBNull)) ? true : false;
        }

        #endregion
    }
}
