//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Data;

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
    }
}
