//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Reflection;
using System.Text;

namespace DotNet.Util
{
    /// <summary>
    /// DataReader扩展
    /// </summary>
    public static partial class DataReaderExtension
    {
        #region 底层使用DotNet.Business的用法

        /// <summary>
        /// 转List
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="dataReader"></param>
        /// <returns></returns>
        public static List<T> ToList<T>(this IDataReader dataReader) where T : new()
        {
            var entities = new List<T>();
            if (dataReader != null && !dataReader.IsClosed)
            {
                while (dataReader.Read())
                {
                    entities.Add(dataReader.ToEntity<T>());
                }

                dataReader.Close();
            }

            return entities;
        }

        /// <summary>
        /// 转对象(必须实现了GetFrom(dr))
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="dr"></param>
        /// <returns></returns>
        public static T ToEntity<T>(this IDataReader dr) where T : new()
        {
            dynamic dynTemp = new T();
            return dynTemp.GetFrom(dr);
        }

        #endregion

        #region 反射方式，可任意使用

        // 修复 P1：按 (Type, 列名序列) 缓存 PropertyInfo[]，消除每行每列 t.GetProperty(...) 反射查找与字典查找。
        // 使用 System.Tuple 而非 ValueTuple，保证 net462 无 System.ValueTuple 依赖也能编译。
        private const BindingFlags PropertyLookupFlags = BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;
        private static readonly ConcurrentDictionary<Tuple<Type, string>, PropertyInfo[]> MappingCache
            = new ConcurrentDictionary<Tuple<Type, string>, PropertyInfo[]>();

        private static PropertyInfo[] GetCachedMapping(Type type, IDataReader reader)
        {
            var count = reader.FieldCount;
            var names = new string[count];
            var keyText = new StringBuilder();
            for (var i = 0; i < count; i++)
            {
                names[i] = reader.GetName(i);
                if (i > 0) keyText.Append('\0');
                keyText.Append(names[i]);
            }
            return MappingCache.GetOrAdd(Tuple.Create(type, keyText.ToString()), _ =>
            {
                var props = new PropertyInfo[count];
                for (var i = 0; i < count; i++)
                {
                    props[i] = type.GetProperty(names[i], PropertyLookupFlags);
                }
                return props;
            });
        }

        /// <summary>
        /// IDataReader转泛型IList(纯反射，无需定义Entity的GetFrom)
        /// </summary>
        /// <typeparam name="T">泛型实体T</typeparam>
        /// <param name="dataReader">DataReader对象</param>
        /// <returns></returns>
        public static List<T> ToAnyList<T>(this IDataReader dataReader) where T : class, new()
        {
            var ls = new List<T>();
            //获取传入的数据类型
            var t = typeof(T);
            if (dataReader != null && !dataReader.IsClosed)
            {
                var props = GetCachedMapping(t, dataReader);
                //遍历DataReader对象
                while (dataReader.Read())
                {
                    //使用与指定参数匹配最高的构造函数，来创建指定类型的实例
                    var entity = Activator.CreateInstance<T>();
                    for (var i = 0; i < props.Length; i++)
                    {
                        // 单次读取字段值，避免重复调用 dataReader[i]
                        var value = dataReader[i];
                        //判断字段值是否为空或不存在的值
                        if (!BaseUtil.IsNullOrDbNull(value))
                        {
                            var pi = props[i];
                            if (pi != null)
                            {
                                //绑定实体对象中同名的字段
                                pi.SetValue(entity, BaseUtil.ChangeType(value, pi.PropertyType), null);
                            }
                        }
                    }
                    ls.Add(entity);
                }
                dataReader.Close();
            }
            return ls;
        }

        /// <summary>
        /// IDataReader(while (dataReader.Read()){}中使用)循环读取转实体(纯反射，无需定义Entity的GetFrom)
        /// </summary>
        /// <typeparam name="T">T</typeparam>
        /// <param name="dataReader">IDataReader对象</param>
        /// <returns></returns>
        public static T ToAnyEntity<T>(this IDataReader dataReader)
        {
            if (dataReader != null && !dataReader.IsClosed)
            {
                var entity = Activator.CreateInstance<T>();
                //修复：此方法设计为在调用方 while (dataReader.Read()){} 循环内逐行使用，
                //只读取当前行，不再自行循环读取所有行并关闭 reader（否则会吞掉整个结果集并返回最后一行）
                if (dataReader.Read())
                {
                    var props = GetCachedMapping(typeof(T), dataReader);
                    for (var i = 0; i < props.Length; i++)
                    {
                        var value = dataReader[i];
                        if (!BaseUtil.IsNullOrDbNull(value))
                        {
                            var pi = props[i];
                            if (pi != null)
                            {
                                pi.SetValue(entity, BaseUtil.ChangeType(value, pi.PropertyType), null);
                            }
                        }
                    }
                }
                return entity;
            }
            else
            {
                return default(T);
            }
        }

        #endregion

        #region 是否包含某列

        /// <summary>
        /// 判断 DataReader 里面是否包含指定的列
        /// </summary>
        /// <param name="dataReader">IDataReader对象</param>
        /// <param name="columnName">字段名</param>
        /// <returns></returns>
        public static bool ReaderExists(this IDataReader dataReader, string columnName)
        {
            var result = false;
            if (dataReader != null && !dataReader.IsClosed)
            {
                var count = dataReader.FieldCount;
                for (var i = 0; i < count; i++)
                {
                    if (dataReader.GetName(i).Equals(columnName))
                    {
                        result = true;
                    }
                }
            }

            return result;
        }

        #endregion

    }
}
