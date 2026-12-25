//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Data;
using DotNet.Util;

namespace DotNet.Model
{
    /// <summary>
    /// DrDataReader
    /// </summary>
    public class DrDataReader : IDataRow
    {
        private readonly IDataReader _dr;

        /// <summary>
        /// 字段名 → 列序号 的懒建缓存
        /// </summary>
        private Dictionary<string, int> _ordinals;

        /// <summary>
        /// 建立 _ordinals 时的列数，用于在 reader 切换结果集后使缓存失效
        /// </summary>
        private int _ordinalsFieldCount = -1;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="dr"></param>
        public DrDataReader(IDataReader dr)
        {
            _dr = dr;
        }

        #region P-3 列序缓存
        /// <summary>
        /// 字段名 → 列序号 映射。
        /// 修复 P-3：原实现 ContainsColumn 每次调用都对全部列做一遍线性扫描（GetName + OrdinalIgnoreCase 比较），
        /// 而 this[name] 又会触发 provider 侧 GetOrdinal 再扫一遍，实体映射时每行每字段就是 2×列数 次字符串比较。
        /// 改为按实例懒建字典，之后 ContainsColumn / 索引器都是 O(1) 哈希查找。
        /// 比较语义保持 OrdinalIgnoreCase，与原 ContainsColumn 一致；重名列取首个，与原线性扫描的「首个命中」一致。
        /// </summary>
        private Dictionary<string, int> Ordinals
        {
            get
            {
                var fieldCount = _dr.FieldCount;
                var map = _ordinals;
                if (map != null && _ordinalsFieldCount == fieldCount)
                {
                    return map;
                }

                map = new Dictionary<string, int>(fieldCount, StringComparer.OrdinalIgnoreCase);
                for (var i = 0; i < fieldCount; i++)
                {
                    var name = _dr.GetName(i);
                    // 重名列保留首个，与原实现线性扫描的首个命中一致
                    if (!map.ContainsKey(name))
                    {
                        map[name] = i;
                    }
                }

                _ordinals = map;
                _ordinalsFieldCount = fieldCount;
                return map;
            }
        }

        /// <summary>
        /// 列类型不缓存：直接读 provider 的实时元数据（O(1) 索引查询且不装箱），避免跨结果集切换后拿旧类型去调硬类型 Get 方法抛异常。
        /// </summary>
        private Type FieldType(int ordinal)
        {
            return _dr.GetFieldType(ordinal) ?? typeof(object);
        }

        /// <summary>
        /// 清空「字段名 → 列序号」缓存。若直接在外部对底层 IDataReader 调了 NextResult()，复用本包装器前须先调用本方法（或改用 <see cref="NextResult"/>）。
        /// </summary>
        public void ClearCache()
        {
            _ordinals = null;
            _ordinalsFieldCount = -1;
        }

        /// <summary>
        /// 切换底层读取器的下一个结果集，并同时清空列序号缓存。列数相同的不同结果集也不会串用旧列序号。
        /// </summary>
        public bool NextResult()
        {
            var result = _dr.NextResult();
            ClearCache();
            return result;
        }
        #endregion

        #region IDataRow 成员
        /// <summary>
        /// this
        /// </summary>
        /// <param name="name">名称</param>
        /// <returns></returns>
        public object this[string name]
        {
            get
            {
                // 命中缓存走 O(1) 按序号取值；
                // 未命中时回退给 provider 的按名取值，由它抛出与原实现完全一致的异常
                // （各 provider 抛的类型并不统一：SqlDataReader 抛 IndexOutOfRangeException，
                //   DataTableReader 抛 ArgumentException，因此不能在此硬编码异常类型）。
                return Ordinals.TryGetValue(name, out var ordinal) ? _dr[ordinal] : _dr[name];
            }
        }

        /// <summary>
        /// this
        /// </summary>
        /// <param name="i"></param>
        /// <returns></returns>
        public object this[int i] => _dr[i];

        /// <summary>
        /// 判断是否含有指定字段
        /// </summary>
        /// <param name="columnName">字段名字</param>
        /// <returns></returns>
        public bool ContainsColumn(string columnName)
        {
            // 2015-09-15 吉日嘎拉 这个需要大小写问题注意，Oracle 里会会自动变成大写
            return Ordinals.ContainsKey(columnName);
        }
        #endregion

        /// <summary>
        /// 列存在时按序号读取字符串。DBNull 得到 null。列不存在返回 false。
        /// </summary>
        public bool TryReadString(string columnName, out string value)
        {
            if (!Ordinals.TryGetValue(columnName, out var ordinal))
            {
                value = null;
                return false;
            }

            if (_dr.IsDBNull(ordinal))
            {
                value = null;
                return true;
            }

            if (FieldType(ordinal) == typeof(string))
            {
                value = _dr.GetString(ordinal);
                return true;
            }

            value = BaseUtil.ConvertToString(_dr.GetValue(ordinal));
            return true;
        }

        /// <summary>
        /// 列存在时按序号读取整数。DBNull 得到 0，与 ConvertToInt 一致。
        /// </summary>
        public bool TryReadInt32(string columnName, out int value)
        {
            if (!Ordinals.TryGetValue(columnName, out var ordinal))
            {
                value = 0;
                return false;
            }

            if (_dr.IsDBNull(ordinal))
            {
                value = 0;
                return true;
            }

            var type = FieldType(ordinal);
            if (type == typeof(int))
            {
                value = _dr.GetInt32(ordinal);
                return true;
            }

            if (type == typeof(short))
            {
                value = _dr.GetInt16(ordinal);
                return true;
            }

            if (type == typeof(byte))
            {
                value = _dr.GetByte(ordinal);
                return true;
            }

            if (type == typeof(long))
            {
                var number = _dr.GetInt64(ordinal);
                value = number >= int.MinValue && number <= int.MaxValue ? (int)number : 0;
                return true;
            }

            value = BaseUtil.ConvertToInt(_dr.GetValue(ordinal));
            return true;
        }

        /// <summary>
        /// 列存在时按序号读取可空整数。DBNull 得到 null。
        /// </summary>
        public bool TryReadNullableInt32(string columnName, out int? value)
        {
            if (!Ordinals.TryGetValue(columnName, out var ordinal))
            {
                value = null;
                return false;
            }

            if (_dr.IsDBNull(ordinal))
            {
                value = null;
                return true;
            }

            var type = FieldType(ordinal);
            if (type == typeof(int))
            {
                value = _dr.GetInt32(ordinal);
                return true;
            }

            if (type == typeof(short))
            {
                value = _dr.GetInt16(ordinal);
                return true;
            }

            if (type == typeof(byte))
            {
                value = _dr.GetByte(ordinal);
                return true;
            }

            if (type == typeof(long))
            {
                var number = _dr.GetInt64(ordinal);
                value = number >= int.MinValue && number <= int.MaxValue ? (int)number : (int?)null;
                return true;
            }

            value = BaseUtil.ConvertToNullableInt(_dr.GetValue(ordinal));
            return true;
        }

        /// <summary>
        /// 列存在时按序号读取可空字节。越界得到 null，与 ConvertToNullableByteInt 一致。
        /// </summary>
        public bool TryReadNullableByte(string columnName, out byte? value)
        {
            if (!Ordinals.TryGetValue(columnName, out var ordinal))
            {
                value = null;
                return false;
            }

            if (_dr.IsDBNull(ordinal))
            {
                value = null;
                return true;
            }

            var type = FieldType(ordinal);
            if (type == typeof(byte))
            {
                value = _dr.GetByte(ordinal);
                return true;
            }

            if (type == typeof(int))
            {
                var number = _dr.GetInt32(ordinal);
                value = number >= 0 && number <= byte.MaxValue ? (byte)number : (byte?)null;
                return true;
            }

            value = BaseUtil.ConvertToNullableByteInt(_dr.GetValue(ordinal));
            return true;
        }

        /// <summary>
        /// 列存在时按序号读取时间。DBNull 得到 DateTime.MinValue，与 ConvertToDateTime 一致。
        /// </summary>
        public bool TryReadDateTime(string columnName, out DateTime value)
        {
            if (!Ordinals.TryGetValue(columnName, out var ordinal))
            {
                value = default;
                return false;
            }

            if (_dr.IsDBNull(ordinal))
            {
                value = DateTime.MinValue;
                return true;
            }

            if (FieldType(ordinal) == typeof(DateTime))
            {
                value = _dr.GetDateTime(ordinal);
                return true;
            }

            value = BaseUtil.ConvertToDateTime(_dr.GetValue(ordinal));
            return true;
        }

        /// <summary>
        /// 列存在时按序号读取可空时间。DBNull 得到 null。
        /// </summary>
        public bool TryReadNullableDateTime(string columnName, out DateTime? value)
        {
            if (!Ordinals.TryGetValue(columnName, out var ordinal))
            {
                value = null;
                return false;
            }

            if (_dr.IsDBNull(ordinal))
            {
                value = null;
                return true;
            }

            if (FieldType(ordinal) == typeof(DateTime))
            {
                value = _dr.GetDateTime(ordinal);
                return true;
            }

            value = BaseUtil.ConvertToNullableDateTime(_dr.GetValue(ordinal));
            return true;
        }

        /// <summary>
        /// 列存在时按序号读取可空小数。DBNull 得到 null。
        /// </summary>
        public bool TryReadNullableDecimal(string columnName, out decimal? value)
        {
            if (!Ordinals.TryGetValue(columnName, out var ordinal))
            {
                value = null;
                return false;
            }

            if (_dr.IsDBNull(ordinal))
            {
                value = null;
                return true;
            }

            if (FieldType(ordinal) == typeof(decimal))
            {
                value = _dr.GetDecimal(ordinal);
                return true;
            }

            value = BaseUtil.ConvertToNullableDecimal(_dr.GetValue(ordinal));
            return true;
        }
    }
}
