//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Data;

namespace DotNet.Util
{
    /// <summary>
    ///	DbUtil
    /// 通用基类
    ///
    /// 修改记录
    ///
    ///		2012.02.05 版本：1.0	JiRiGaLa 分离程序。
    ///
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2012.02.05</date>
    /// </author>
    /// </summary>
    public partial class DbUtil
    {
        #region public static int GetCount(this IDbHelper dbHelper, string tableName, List<KeyValuePair<string, object>> parameters, KeyValuePair<string, object> parameter = new KeyValuePair<string, object>(), int commandTimeout = 30) 获取记录数
        /// <summary>
        /// 获取记录数
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="tableName">目标表名</param>
        /// <param name="parameters">目标字段,值</param>
        /// <param name="parameter">参数</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>行数</returns>
        public static int GetCount(this IDbHelper dbHelper, string tableName, List<KeyValuePair<string, object>> parameters, KeyValuePair<string, object> parameter = new KeyValuePair<string, object>(), int commandTimeout = 30)
        {
            var result = 0;
            var sb = PoolUtil.StringBuilder.Get();
            sb.Append("SELECT COUNT(*) FROM " + tableName + " WHERE " + GetWhereString(dbHelper, parameters, BaseUtil.SqlLogicConditional));

            if (!parameter.Key.IsNullOrEmpty())
            {
                if (parameter.Value != null)
                {
                    //修复：对值进行转义，防止 SQL 注入
                    sb.Append(BaseUtil.SqlLogicConditional + parameter.Key + " <> '" + SqlSafe(Convert.ToString(parameter.Value)) + "' ");
                }
                else
                {
                    sb.Append(BaseUtil.SqlLogicConditional + parameter.Key + " IS NOT NULL ");
                }
            }

            object obj = null;
            if (parameters != null)
            {
                obj = dbHelper.ExecuteScalar(sb.Return(), dbHelper.MakeParameters(parameters), commandTimeout: commandTimeout);
            }
            else
            {
                obj = dbHelper.ExecuteScalar(sb.Return(), commandTimeout: commandTimeout);
            }
            if (obj != null)
            {
                result = obj.ToInt();
            }
            return result;
        }
        #endregion

        #region public static int GetCount(this IDbHelper dbHelper, string tableName, string condition = null, IDbDataParameter[] dbParameters = null, string currentIndex = null, int commandTimeout = 30) 获取记录个数

        /// <summary>
        /// 获取记录个数
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="tableName">目标表名</param>
        /// <param name="condition">条件</param>
        /// <param name="dbParameters">参数</param>
        /// <param name="currentIndex"></param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>行数</returns>
        public static int GetCount(this IDbHelper dbHelper, string tableName, string condition = null, IDbDataParameter[] dbParameters = null, string currentIndex = null, int commandTimeout = 30)
        {
            var result = 0;
            var sb = PoolUtil.StringBuilder.Get();
            if (currentIndex == null)
            {
                currentIndex = string.Empty;
            }
            sb.Append("SELECT " + currentIndex + " COUNT(*) FROM " + tableName);
            if (!condition.IsNullOrEmpty())
            {
                sb.Append(" WHERE " + condition);
            }
            var obj = dbHelper.ExecuteScalar(sb.Return(), dbParameters: dbParameters, commandTimeout: commandTimeout);
            if (obj != null && obj != DBNull.Value)
            {
                result = obj.ToInt();
            }

            return result;
        }
        #endregion

        #region public static bool TableExists(this IDbHelper dbHelper, string tableName, int commandTimeout = 30) 表是否存在

        /// <summary>
        /// 表是否存在
        /// </summary>
        /// <param name="dbHelper">dbHelper</param>
        /// <param name="tableName">表名</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns></returns>
        public static bool TableExists(this IDbHelper dbHelper, string tableName, int commandTimeout = 30)
        {
            var result = false;
            var sb = PoolUtil.StringBuilder.Get();
            if (dbHelper.CurrentDbType == CurrentDbType.SqlServer)
            {
                sb.Append(string.Format("SELECT COUNT(*) FROM sysobjects WHERE id = object_id(N'[{0}]') AND OBJECTPROPERTY(id, N'IsUserTable') = 1", tableName));
            }
            else if (dbHelper.CurrentDbType == CurrentDbType.Oracle)
            {
                sb.Append(string.Format("SELECT COUNT(*) FROM User_tables WHERE table_name = '{0}'", tableName.ToUpperInvariant()));
            }
            else if (dbHelper.CurrentDbType == CurrentDbType.MySql)
            {
                sb.Append(string.Format("SELECT COUNT(*) FROM information_schema.TABLES WHERE table_name = '{0}'", tableName));
            }
            else if (dbHelper.CurrentDbType == CurrentDbType.SQLite)
            {
                sb.Append(string.Format("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name = '{0}'", tableName));
            }
            //其他方言（PostgreSql/Db2/Ase/Access）不支持时不执行空SQL，避免抛异常
            if (sb.Length == 0)
            {
                return false;
            }
            var obj = dbHelper.ExecuteScalar(sb.Return(), commandTimeout: commandTimeout);
            if (obj != null && obj != DBNull.Value)
            {
                result = obj.ToInt() > 0;
            }
            return result;
        }
        #endregion

        #region public static bool SequenceExists(this IDbHelper dbHelper, string sequenceName, bool autoCreate = true, int commandTimeout = 30) Oracle序列是否存在

        /// <summary>
        /// Oracle序列是否存在
        /// </summary>
        /// <param name="dbHelper">dbHelper</param>
        /// <param name="sequenceName">表名</param>
        /// <param name="autoCreate">自动创建</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns></returns>
        public static bool SequenceExists(this IDbHelper dbHelper, string sequenceName, bool autoCreate = true, int commandTimeout = 30)
        {
            var result = false;
            var sb = PoolUtil.StringBuilder.Get();
            if (dbHelper.CurrentDbType == CurrentDbType.Oracle)
            {
                sb.Append($"SELECT COUNT(*) FROM USER_SEQUENCES WHERE SEQUENCE_NAME = '{sequenceName.ToUpperInvariant()}'");
            }
            else if (dbHelper.CurrentDbType == CurrentDbType.Db2)
            {
                // TODO
            }
            //其他方言不支持时不执行空SQL，避免抛异常
            if (sb.Length == 0)
            {
                return false;
            }
            var obj = dbHelper.ExecuteScalar(sb.Return(), commandTimeout: commandTimeout);
            if (obj != null && obj != DBNull.Value)
            {
                result = obj.ToInt() > 0;
            }
            if (!result && dbHelper.CurrentDbType == CurrentDbType.Oracle && autoCreate)
            {
                dbHelper.ExecuteNonQuery($"CREATE SEQUENCE {sequenceName.ToUpperInvariant()} START WITH 1 INCREMENT BY 1", commandTimeout: commandTimeout);
            }
            return result;
        }
        #endregion

        #region public static bool Exists(this IDbHelper dbHelper, string tableName, List<KeyValuePair<string, object>> parameters, KeyValuePair<string, object> parameter = new KeyValuePair<string, object>(), int commandTimeout = 30) 记录是否存在

        /// <summary>
        /// 记录是否存在
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="tableName">目标表名</param>
        /// <param name="parameters">参数</param>
        /// <param name="parameter">参数</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>存在</returns>
        public static bool Exists(this IDbHelper dbHelper, string tableName, List<KeyValuePair<string, object>> parameters, KeyValuePair<string, object> parameter = new KeyValuePair<string, object>(), int commandTimeout = 30)
        {
            return GetCount(dbHelper, tableName, parameters, parameter, commandTimeout: commandTimeout) > 0;
        }
        #endregion
    }
}
