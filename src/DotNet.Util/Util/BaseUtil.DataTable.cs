//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace DotNet.Util
{
    /// <summary>
    ///	BaseUtil
    /// 通用基类
    /// 
    /// 这个类可是修改了很多次啊，已经比较经典了，随着专业的提升，人也会不断提高，技术也会越来越精湛。
    /// 
    /// 修改记录
    /// 
    ///		2012.04.05 版本：1.0	JiRiGaLa 改进 GetPermissionScope(string[] organizationIds)。
    ///	
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2012.04.05</date>
    /// </author> 
    /// </summary>
    public partial class BaseUtil
    {
        #region public static string GetDateTime(DataRow dr, string name) 获取日期时间
        /// <summary>
        /// 获取日期时间
        /// </summary>
        /// <param name="dr">数据行</param>
        /// <param name="name">字段名</param>
        /// <returns>日期时间</returns>
        public static string GetDateTime(DataRow dr, string name)
        {
            var result = string.Empty;
            if (!dr.IsNull(name))
            {
                var dateTime = dr[name].ToDateTime();
                result = dateTime.ToString(BaseSystemInfo.DateFormat);
            }
            return result;
        }
        #endregion

        #region public const string FieldToList(DataTable dt) 表格字段转换为字符串列表
        /// <summary>
        /// 表格字段转换为字符串列表
        /// </summary>
        /// <param name="dt">数据表</param>
        /// <returns>字段值字符串</returns>
        public static string FieldToList(DataTable dt)
        {
            return FieldToList(dt, FieldId);
        }
        #endregion

        #region public const string FieldToList(DataTable dt, string name) 表格字段转换为字符串列表
        /// <summary>
        /// 表格字段转换为字符串列表
        /// </summary>
        /// <param name="dt">数据表</param>
        /// <param name="name">列名</param>
        /// <returns>字段值字符串</returns>
        public static string FieldToList(DataTable dt, string name)
        {
            // 修复 P-7：循环内不再逐次 result +=，改为 StringBuilder 一次成型
            var sb = PoolUtil.StringBuilder.Get();
            sb.Append("'");
            var rowCount = 0;
            foreach (DataRow dr in dt.Rows)
            {
                rowCount++;
                sb.Append(dr[name]);
                sb.Append("', '");
            }
            if (rowCount == 0)
            {
                sb.Return(false);
                return "''";
            }
            // 去掉末尾多余的 "', '"（3 个字符），与原 result.Substring(0, result.Length - 3) 等价
            var text = sb.ToString(0, sb.Length - 3);
            sb.Return(false);
            return text;
        }
        #endregion

        #region public static string[] FieldToArray(DataTable dt, string field) dt某列转换为字符串数组
        /// <summary>
        /// dt某列转换为字符串数组
        /// </summary>
        /// <param name="dt">数据表</param>
        /// <param name="field">列名</param>
        /// <returns>字段值数组</returns>
        public static string[] FieldToArray(DataTable dt, string field)
        {
            // 修复 P-8：原实现 dt.Select() 会为整表构建一次行数组（含排序/索引引擎开销），
            // 这里直接遍历 dt.Rows，输出与原实现完全一致（保持首次出现顺序、Ordinal 去重、丢弃空串）。
            var result = new List<string>();
            var exists = new HashSet<string>();
            foreach (DataRow dr in dt.Rows)
            {
                var value = dr[field].ToString();
                if (value.IsNullOrEmpty()) continue;
                if (exists.Add(value)) result.Add(value);
            }
            return result.ToArray();
        }
        #endregion

        #region Filter对数据表进行过滤
        /// <summary>
        /// 对数据表进行过滤
        /// </summary>
        /// <param name="dt">数据表</param>
        /// <param name="where">查询条件</param>
        /// <returns>数据权限</returns>
        public static DataTable Filter(DataTable dt, string where)
        {
            var dtNew = dt.Clone();
            var filterExpression = string.Empty;
            if (!where.IsNullOrEmpty())
            {
                var row = dt.Select(where);
                for (var i = 0; i < row.Length; i++)
                {
                    dtNew.ImportRow(row[i]);
                }
            }
            return dtNew;
        }
        #endregion

        #region Filter对数据表进行过滤
        /// <summary>
        /// 对数据表进行过滤
        /// </summary>
        /// <param name="dt">数据表</param>
        /// <param name="fieldName">字段名</param>
        /// <param name="fieldValue">字段值</param>
        /// <returns>数据权限</returns>
        public static DataTable Filter(DataTable dt, string fieldName, string fieldValue)
        {
            var dtNew = dt.Clone();
            var filterExpression = string.Empty;
            if (!fieldName.IsNullOrEmpty() && !fieldValue.IsNullOrEmpty())
            {
                filterExpression = fieldName + " = '" + fieldValue + "'";
                var row = dt.Select(filterExpression);
                for (var i = 0; i < row.Length; i++)
                {
                    dtNew.ImportRow(row[i]);
                }
            }
            return dtNew;
        }
        #endregion

        #region public static DataTable SetFilter(DataTable dt, string fieldName, string fieldValue, bool equals = false) 对数据表进行过滤
        /// <summary>
        /// 对数据表进行过滤
        /// </summary>
        /// <param name="dt">数据表</param>
        /// <param name="fieldName">字段名</param>
        /// <param name="fieldValue">字段值</param>
        /// <param name="equals">相等</param>
        /// <returns>数据权限</returns>
        public static DataTable SetFilter(DataTable dt, string fieldName, string fieldValue, bool equals = false)
        {
            // 先收集待删除行，避免在 foreach (dt.Rows) 枚举期间调用 dr.Delete()
            // 触发 InvalidOperationException: Collection was modified; enumeration operation might not execute
            var toDelete = new List<DataRow>();
            foreach (DataRow dr in dt.Rows)
            {
                // 要求把相等的删除掉
                if (equals)
                {
                    if (fieldValue.IsNullOrEmpty())
                    {
                        if (dr[fieldName].ToString().IsNullOrEmpty())
                        {
                            toDelete.Add(dr);
                        }
                    }
                    else
                    {
                        if (dr[fieldName].ToString().Equals(fieldValue, StringComparison.OrdinalIgnoreCase))
                        {
                            toDelete.Add(dr);
                        }
                    }
                }
                else
                {
                    if (fieldValue.IsNullOrEmpty())
                    {
                        if (!dr[fieldName].ToString().IsNullOrEmpty())
                        {
                            toDelete.Add(dr);
                        }
                    }
                    else
                    {
                        if (!dr[fieldName].ToString().Equals(fieldValue, StringComparison.OrdinalIgnoreCase))
                        {
                            toDelete.Add(dr);
                        }
                    }
                }
            }
            foreach (var dr in toDelete)
            {
                dr.Delete();
            }
            dt.AcceptChanges();
            return dt;
        }
        #endregion

        #region public static string GetProperty(DataTable dt, string id, string targetField) 读取一个属性
        /// <summary>
        /// 读取一个属性
        /// </summary>
        /// <param name="dt">数据表</param>
        /// <param name="id">主键</param>
        /// <param name="targetField">目标字段</param>
        /// <returns>目标值</returns>
        public static string GetProperty(DataTable dt, string id, string targetField)
        {
            return GetProperty(dt, FieldId, id, targetField);
        }
        /// <summary>
        /// GetPropertyDyn
        /// </summary>
        /// <param name="lstT"></param>
        /// <param name="id"></param>
        /// <param name="targetField">目标字段</param>
        /// <returns></returns>
        public static string GetPropertyDyn(dynamic lstT, string id, string targetField)
        {
            return GetPropertyDyn(lstT, FieldId, id, targetField);
        }
        /// <summary>
        /// GetPropertyDyn
        /// </summary>
        /// <param name="lstT"></param>
        /// <param name="fieldName"></param>
        /// <param name="fieldValue"></param>
        /// <param name="targetField">目标字段</param>
        /// <returns></returns>
        public static string GetPropertyDyn(dynamic lstT, string fieldName, string fieldValue, string targetField)
        {
            var result = string.Empty;
            foreach (var t in lstT)
            {
                if (ReflectionUtil.GetProperty(t, fieldName).ToString().Equals(fieldValue))
                {
                    result = ReflectionUtil.GetProperty(t, targetField).ToString();
                    break;
                }
            }
            return result;
        }
        #endregion

        #region public static string GetProperty(DataTable dt, string fieldName, string fieldValue, string targetField) 读取一个属性
        /// <summary>
        /// 读取一个属性
        /// </summary>
        /// <param name="dt">数据表</param>
        /// <param name="fieldName">字段</param>
        /// <param name="fieldValue">值</param>
        /// <param name="targetField">目标字段</param>
        /// <returns>目标值</returns>
        public static string GetProperty(DataTable dt, string fieldName, string fieldValue, string targetField)
        {
            var result = string.Empty;
            foreach (DataRow dr in dt.Rows)
            {
                if (dr[fieldName].ToString().Trim().Equals(fieldValue))
                {
                    result = dr[targetField].ToString();
                    break;
                }
            }
            return result;
        }
        #endregion

        #region public static int SetProperty(DataTable dt, string id, string targetField, object targetValue) 设置一个属性
        /// <summary>
        /// 设置一个属性
        /// </summary>
        /// <param name="dt">数据表</param>
        /// <param name="id">主键</param>
        /// <param name="targetField">更新字段</param>
        /// <param name="targetValue">目标值</param>
        /// <returns>影响行数</returns>
        public static int SetProperty(DataTable dt, string id, string targetField, object targetValue)
        {
            return SetProperty(dt, FieldId, id, targetField, targetValue);
        }
        /// <summary>
        /// 设置一个属性
        /// </summary>
        /// <param name="lstT"></param>
        /// <param name="id">主键</param>
        /// <param name="targetField">更新字段</param>
        /// <param name="targetValue">目标值</param>
        /// <returns></returns>
        public static int SetPropertyDyn(dynamic lstT, string id, string targetField, object targetValue)
        {
            return SetPropertyDyn(lstT, FieldId, id, targetField, targetValue);
        }
        #endregion

        #region public static int SetProperty(DataTable dt, string fieldName, string fieldValue, string targetField, object targetValue) 设置一个属性
        /// <summary>
        /// 设置一个属性
        /// </summary>        
        /// <param name="dt">数据表</param>
        /// <param name="fieldName">字段</param>
        /// <param name="fieldValue">值</param>
        /// <param name="targetField">更新字段</param>
        /// <param name="targetValue">目标值</param>
        /// <returns>影响行数</returns>
        public static int SetProperty(DataTable dt, string fieldName, string fieldValue, string targetField, object targetValue)
        {
            var result = 0;
            foreach (DataRow dr in dt.Rows)
            {
                if (dr.RowState != DataRowState.Deleted)
                {
                    if (dr[fieldName].ToString().Equals(fieldValue, StringComparison.OrdinalIgnoreCase))
                    {
                        dr[targetField] = targetValue;
                        result++;
                        // break;
                    }
                }
            }
            return result;
        }
        /// <summary>
        /// SetPropertyDyn
        /// </summary>
        /// <param name="lstT"></param>
        /// <param name="fieldName"></param>
        /// <param name="fieldValue"></param>
        /// <param name="targetField">目标字段</param>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        public static int SetPropertyDyn(dynamic lstT, string fieldName, string fieldValue, string targetField, object targetValue)
        {
            var result = 0;
            for (var i = 0; i < lstT.Count; i++)
            {
                var t = lstT[i];
                if (ReflectionUtil.GetProperty(t, fieldName).ToString().Equals(fieldValue))
                {
                    ReflectionUtil.SetProperty(t, targetField, targetValue);
                    lstT[i] = t;
                    result++;
                    // break;
                }
            }
            return result;
        }
        #endregion

        #region public static int Delete(DataTable dt, string id) 删除记录
        /// <summary>
        /// 删除一条记录
        /// </summary>        
        /// <param name="dt">数据表名</param>
        /// <param name="id">主键</param>
        /// <returns>影响行数</returns>
        public static int Delete(DataTable dt, string id)
        {
            return Delete(dt, FieldId, id);
        }
        #endregion

        #region public static int Delete(DataTable dt, string fieldName, string fieldValue) 删除记录
        /// <summary>
        /// 删除一条记录
        /// </summary>        
        /// <param name="dt">数据表名</param>
        /// <param name="fieldName">字段</param>
        /// <param name="fieldValue">值</param>
        /// <returns>影响行数</returns>
        public static int Delete(DataTable dt, string fieldName, string fieldValue)
        {
            var result = 0;
            foreach (DataRow dr in dt.Rows)
            {
                if (dr[fieldName].ToString().Equals(fieldValue, StringComparison.OrdinalIgnoreCase))
                {
                    dr.Delete();
                    result++;
                    break;
                }
            }
            return result;
        }
        #endregion

        #region public static DataRow GetDataRow(DataTable dt, string id) 从数据权限读取一行数据
        /// <summary>
        /// 从数据权限读取一行数据
        /// </summary>        
        /// <param name="dt">数据表</param>
        /// <param name="id">主键</param>
        /// <returns>数据行</returns>
        public static DataRow GetDataRow(DataTable dt, string id)
        {
            return GetDataRow(dt, FieldId, id);
        }
        #endregion

        #region public static DataRow GetDataRow(DataTable dt, string fieldName, string fieldValue) 从数据权限读取一行数据
        /// <summary>
        /// 从数据权限读取一行数据
        /// </summary>        
        /// <param name="dt">数据表</param>
        /// <param name="fieldName">字段</param>
        /// <param name="fieldValue">值</param>
        /// <returns>数据行</returns>
        public static DataRow GetDataRow(DataTable dt, string fieldName, string fieldValue)
        {
            DataRow result = null;
            foreach (DataRow dr in dt.Rows)
            {
                if (dr.RowState != DataRowState.Deleted)
                {
                    if (dr[fieldName].ToString().Equals(fieldValue, StringComparison.OrdinalIgnoreCase))
                    {
                        result = dr;
                        break;
                    }
                }
            }
            return result;
        }
        #endregion
    }
}