//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Data;
using System.Data.Common;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DotNet.Util
{
    /// <summary>
    ///	DbUtil
    /// 通用基类
    ///
    /// 这个类可是修改了很多次啊，已经比较经典了，随着专业的提升，人也会不断提高，技术也会越来越精湛。
    ///
    /// 修改记录
    ///
    ///     2011.08.09 版本：4.9    张广梁   修改 public static bool IsModifed(DataRow dr, string oldUpdateUserId, DateTime? oldUpdateTime)的逻辑
    ///		2010.07.08 版本：4.8	JiRiGaLa 增加 Insert 方法。
    ///		2009.01.15 版本：4.7	JiRiGaLa 将方法修改为 static 静态的，提高运行速度。
    ///		2009.01.05 版本：4.6	JiRiGaLa MySql 获取前几个的错误进行修正。
    ///		2008.06.03 版本：4.5	JiRiGaLa IN SQL语句调试、修改错误。
    ///		2008.05.31 版本：4.4	JiRiGaLa 改进 参数名param去掉了，变量名首字母小写了。
    ///		2008.05.09 版本：4.3	JiRiGaLa 改进 树型结构的数据的获得函数部分。
    ///		2007.11.08 版本：4.2	JiRiGaLa 改进 DataTableToStringList 为 FieldToList。
    ///		2007.11.05 版本：4.1	JiRiGaLa 改进 GetDS、GetDataTable 功能，整体思路又上一个台阶，基类的又一次飞跃。
    ///		2007.11.05 版本：4.0	JiRiGaLa 改进 支持不是“Id”为字段的主键表。
    ///		2007.11.01 版本：3.9	JiRiGaLa 改进 BUOperatorInfo 去掉这个变量，可以提高性能，提高速度，基类的又一次飞跃。
    ///		2007.09.13 版本：3.8	JiRiGaLa 改进 BUBaseUtil.SQLLogicConditional 错误。
    ///		2007.08.14 版本：3.7	JiRiGaLa 改进 WebService 模式下 DataSet 传输数据的速度问题。
    ///		2007.07.20 版本：3.6	JiRiGaLa 改进 DataSet 修改为 DataTable 应该能提高一些速度吧。
    ///		2007.05.20 版本：3.6	JiRiGaLa 改进 GetList() 方法整理，这次又应该是一次升华，质的飞跃很不容易啊，身心都有提高了。
    ///		2007.05.20 版本：3.4	JiRiGaLa 改进 Exists() 方法整理。
    ///		2007.05.13 版本：3.3	JiRiGaLa 改进 GetProperty()，Update()，Delete() 方法整理。
    ///		2007.05.10 版本：3.2	JiRiGaLa 改进 GetList() 方法整理。
    ///		2007.04.10 版本：3.1	JiRiGaLa 添加 GetNextId，GetPreviousId 方法整理。
    ///		2007.03.03 版本：3.0	JiRiGaLa 进行了一次彻底的优化工作，方法的位置及功能整理。
    ///		2007.03.01 版本：2.0	JiRiGaLa 重新调整主键的规范化。
    ///		2006.02.05 版本：1.1	JiRiGaLa 重新调整主键的规范化。
    ///		2005.12.30 版本：1.0	JiRiGaLa 数据库连接方式都进行改进
    ///		2005.09.04 版本：1.0	JiRiGaLa 执行数据库脚本
    ///		2005.08.19 版本：1.0	JiRiGaLa 整理一下编排
    ///		2005.07.10 版本：1.0	JiRiGaLa 修改了程序，格式以及理念都有些提高，应该是一次大突破
    ///		2004.11.12 版本：1.0	JiRiGaLa 添加了最新的GetParent、GetChildren、GetParentChildren 方法
    ///		2004.07.21 版本：1.0	JiRiGaLa UpdateRecord、Delete、SetProperty、GetProperty、ExecuteNonQuery、GetRecord 方法进行改进。
    ///								还删除一些重复的主键，提取了最优化的方法，有时候写的主键真的是垃圾，可能自己也没有注意时就写出了垃圾。
    ///								GetRepeat、GetDayOfWeek、ExecuteProcedure、GetFromProcedure 方法进行改进，基本上把所有的方法都重新写了一遍。
    ///
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2009.01.15</date>
    /// </author>
    /// </summary>
    public partial class DbUtil
    {
        #region public static string ToTableName(this string tableName) 转换为表名，特别针对临时表、视图类
        /// <summary>
        /// 转换为表名，特别针对临时表、视图类
        /// </summary>
        /// <param name="tableName"></param>
        /// <returns></returns>
        public static string ToTableName(this string tableName)
        {
            var result = tableName;
            if (!result.IsNullOrEmpty())
            {
                if (!result.StartsWith("(", StringComparison.Ordinal) && !result.EndsWith(")", StringComparison.Ordinal) && IsSelectStatement(result))
                {
                    result = "(" + result + ")";
                }
            }
            return result;
        }

        /// <summary>
        /// 判断是否为 SELECT 查询或 WITH 公共表表达式语句。
        /// 要求 SELECT/WITH 是独立关键字（后跟空白、括号或注释），避免把名称里含 select 的普通表名（如 UserSelectList、SelectLog）误判成子查询加括号。
        /// </summary>
        public static bool IsSelectStatement(string tableName)
        {
            if (string.IsNullOrWhiteSpace(tableName))
            {
                return false;
            }
            var trimmed = tableName.TrimStart();
            if (trimmed.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed.Length == 6 || char.IsWhiteSpace(trimmed[6]) || trimmed[6] == '(' || trimmed[6] == '/';
            }
            if (trimmed.StartsWith("WITH", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed.Length == 4 || char.IsWhiteSpace(trimmed[4]);
            }
            return false;
        }
        #endregion

        #region public static string SqlSafe(string value) 检查参数的安全性
        /// <summary>
        /// 检查参数的安全性
        /// </summary>
        /// <param name="value">参数</param>
        /// <returns>安全的参数</returns>
        public static string SqlSafe(string value)
        {
            if (value == null)
            {
                return string.Empty;
            }
            value = value.Replace("'", "''");
            // value = value.Replace("%", "'%");
            return value;
        }
        #endregion

        #region public static string GetSafeSortDirection(string sortDirection) 校验排序方向
        /// <summary>
        /// 仅允许 ASC / DESC，其他值回退为 DESC。
        /// </summary>
        /// <param name="sortDirection">排序方向</param>
        /// <returns>安全的排序方向</returns>
        public static string GetSafeSortDirection(string sortDirection)
        {
            if (sortDirection.IsNullOrEmpty())
            {
                return "DESC";
            }
            var value = sortDirection.Trim();
            if (value.Equals("ASC", StringComparison.OrdinalIgnoreCase))
            {
                return "ASC";
            }
            if (value.Equals("DESC", StringComparison.OrdinalIgnoreCase))
            {
                return "DESC";
            }
            return "DESC";
        }
        #endregion

        #region public static string GetSafeSortExpression(string sortExpression, string defaultExpression = null) 校验排序字段
        /// <summary>
        /// 校验排序字段，阻止将任意 SQL 拼进 ORDER BY。
        /// </summary>
        /// <param name="sortExpression">排序字段</param>
        /// <param name="defaultExpression">非法时的回退字段</param>
        /// <returns>安全的排序字段</returns>
        public static string GetSafeSortExpression(string sortExpression, string defaultExpression = null)
        {
            var fallback = defaultExpression.IsNullOrEmpty() ? BaseUtil.FieldCreateTime : defaultExpression;
            if (sortExpression.IsNullOrEmpty())
            {
                return fallback;
            }
            var value = sortExpression.Trim();
            if (value.IndexOf(';') >= 0
                || value.IndexOf("--", StringComparison.Ordinal) >= 0
                || value.IndexOf("/*", StringComparison.Ordinal) >= 0
                || value.IndexOf("*/", StringComparison.Ordinal) >= 0
                || value.IndexOf('\'') >= 0)
            {
                return fallback;
            }
            for (var i = 0; i < value.Length; i++)
            {
                var ch = value[i];
                if (!(char.IsLetterOrDigit(ch) || ch == '_' || ch == '.' || ch == ',' || ch == ' ' || ch == '[' || ch == ']'))
                {
                    return fallback;
                }
            }
            return value;
        }
        #endregion

        /// <summary>
        /// 用 long 计算分页偏移，拒绝 int 乘法溢出后变成负数。
        /// </summary>
        public static long GetPageOffset(int pageNo, int pageSize)
        {
            if (pageSize < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize));
            }

            long offset;
            try
            {
                offset = checked(((long)pageNo - 1L) * pageSize);
            }
            catch (OverflowException ex)
            {
                throw new ArgumentOutOfRangeException(nameof(pageNo), ex.Message);
            }

            if (offset < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(pageNo), "分页偏移不能为负数。");
            }

            return offset;
        }

        /// <summary>
        /// 分页起止。sqlStart 是偏移，sqlEnd 是偏移加页大小。
        /// </summary>
        public static void GetPageRange(int pageNo, int pageSize, out string sqlStart, out string sqlEnd)
        {
            var offset = GetPageOffset(pageNo, pageSize);
            long end;
            try
            {
                end = checked(offset + pageSize);
            }
            catch (OverflowException ex)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize), ex.Message);
            }

            sqlStart = offset.ToString(CultureInfo.InvariantCulture);
            sqlEnd = end.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 当前页实际要取的行数，供不支持 OFFSET 的 TOP 回退使用。
        /// </summary>
        public static string GetPageRowCount(int recordCount, int pageNo, int pageSize)
        {
            var offset = GetPageOffset(pageNo, pageSize);
            var remaining = (long)recordCount - offset;
            var count = remaining > pageSize ? pageSize : remaining;
            if (count < 0)
            {
                count = 0;
            }

            return count.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 同一连接串只探测一次主版本，避免每次分页都再开一条连接。
        /// </summary>
        private static readonly ConcurrentDictionary<string, int> SqlServerMajorByConnectionString = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>
        /// 生成 SQL Server OFFSET/FETCH 的外层表来源，保证派生表一定带别名 T。
        /// 实测 SQL Server 中 FROM (SELECT ...) 不带别名会报 Incorrect syntax near 'ORDER'，
        /// 而 ((SELECT ...) T) T 双层带别名括号会报 Incorrect syntax near ')'，因此已带括号时只补尾部别名、不再外包括号。
        /// </summary>
        internal static string GetOffsetFetchSource(string sql)
        {
            if (string.IsNullOrWhiteSpace(sql))
            {
                return sql;
            }

            var trimmed = sql.Trim();
            if (trimmed.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                return "(" + trimmed + ") T";
            }

            if (trimmed.StartsWith("(", StringComparison.Ordinal))
            {
                var lastCloseParen = trimmed.LastIndexOf(')');
                // 最后一个右括号后没有内容，说明外层括号后还没写别名
                if (lastCloseParen == trimmed.Length - 1)
                {
                    return trimmed + " T";
                }
            }

            return trimmed;
        }

        /// <summary>
        /// SQL Server 2012（主版本 11）起且 <see cref="BaseSystemInfo.EnableSqlServerOffsetFetch"/> 为 true 时才使用 OFFSET/FETCH。
        /// 默认开关关闭、版本未知、2008/2008 R2 或非 SQL Server 时返回 false，分页继续用 ROW_NUMBER。
        /// 不调用 Open(string)，避免事务中或已有连接被拆掉。
        /// </summary>
        public static bool SupportsSqlServerOffsetFetch(IDbHelper dbHelper)
        {
            if (!BaseSystemInfo.EnableSqlServerOffsetFetch || dbHelper == null || dbHelper.CurrentDbType != CurrentDbType.SqlServer)
            {
                return false;
            }

            return ResolveSqlServerMajorVersion(dbHelper) >= 11;
        }

        /// <summary>
        /// 从 "10.50.1600.1"、"11.0.2100.60" 这类 ServerVersion 取出主版本。无法解析时返回 0。
        /// </summary>
        public static int GetSqlServerMajorVersion(string serverVersion)
        {
            if (string.IsNullOrWhiteSpace(serverVersion))
            {
                return 0;
            }

            var text = serverVersion.Trim();
            var dot = text.IndexOf('.');
            if (dot >= 0)
            {
                text = text.Substring(0, dot);
            }

            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var major) ? major : 0;
        }

        internal static void RememberSqlServerVersion(string connectionString, string serverVersion)
        {
            var major = GetSqlServerMajorVersion(serverVersion);
            if (major > 0 && !string.IsNullOrEmpty(connectionString))
            {
                SqlServerMajorByConnectionString[connectionString] = major;
            }
        }

        private static int ResolveSqlServerMajorVersion(IDbHelper dbHelper)
        {
            var major = GetSqlServerMajorVersion(dbHelper.ServerVersion);
            if (major > 0)
            {
                RememberSqlServerVersion(dbHelper.ConnectionString, dbHelper.ServerVersion);
                return major;
            }

            IDbConnection connection = null;
            try
            {
                connection = dbHelper.GetDbConnection();
            }
            catch (Exception)
            {
                connection = null;
            }

            if (connection is DbConnection openConnection && openConnection.State == ConnectionState.Open)
            {
                try
                {
                    var version = openConnection.ServerVersion;
                    major = GetSqlServerMajorVersion(version);
                    if (major > 0)
                    {
                        dbHelper.ServerVersion = version;
                        RememberSqlServerVersion(dbHelper.ConnectionString, version);
                        return major;
                    }
                }
                catch (Exception)
                {
                    // 已打开的连接读不到版本时，不再另开连接，避免和当前事务抢资源。
                }

                return 0;
            }

            var connectionString = dbHelper.ConnectionString;
            if (!string.IsNullOrEmpty(connectionString)
                && SqlServerMajorByConnectionString.TryGetValue(connectionString, out major)
                && major > 0)
            {
                return major;
            }

            if (string.IsNullOrEmpty(connectionString))
            {
                return 0;
            }

            return ProbeSqlServerMajorVersion(dbHelper, connectionString);
        }

        private static int ProbeSqlServerMajorVersion(IDbHelper dbHelper, string connectionString)
        {
            DbProviderFactory factory;
            try
            {
                factory = dbHelper.GetInstance();
            }
            catch (Exception)
            {
                return 0;
            }

            if (factory == null)
            {
                return 0;
            }

            DbConnection probe = null;
            try
            {
                probe = factory.CreateConnection();
                if (probe == null)
                {
                    return 0;
                }

                probe.ConnectionString = connectionString;
                probe.Open();
                var version = probe.ServerVersion;
                var major = GetSqlServerMajorVersion(version);
                if (major > 0)
                {
                    RememberSqlServerVersion(connectionString, version);
                    if (string.IsNullOrWhiteSpace(dbHelper.ServerVersion))
                    {
                        dbHelper.ServerVersion = version;
                    }
                }

                return major;
            }
            catch (Exception)
            {
                return 0;
            }
            finally
            {
                probe?.Dispose();
            }
        }

        #region public static string GetWhereString(this IDbHelper dbHelper, List<KeyValuePair<string, object>> parameters, string relation) 获得条件语句
        /// <summary>
        /// 获得条件语句
        /// </summary>
        /// <param name="dbHelper"></param>
        /// <param name="parameters">参数</param>
        /// <param name="relation"></param>
        /// <returns></returns>
        public static string GetWhereString(this IDbHelper dbHelper, List<KeyValuePair<string, object>> parameters, string relation)
        {
            if (parameters == null)
            {
                return string.Empty;
            }

            // 修复 P-7：循环内不再逐次 result +=，改为 StringBuilder 一次成型
            var sb = PoolUtil.StringBuilder.Get();

            foreach (var parameter in parameters)
            {
                if (parameter.Key.IsNullOrEmpty())
                {
                    continue;
                }

                if (parameter.Value == null)
                {
                    sb.Append(parameter.Key);
                    sb.Append(" IS NULL");
                    sb.Append(relation);
                    continue;
                }

                if (parameter.Value is IEnumerable enumerable && !(parameter.Value is string))
                {
                    var values = enumerable.Cast<object>().Where(t => t != null).ToList();
                    if (values.Count > 0)
                    {
                        var safeValues = values
                            .Select(t => SqlSafe(Convert.ToString(t)))
                            .Select(t => "'" + t + "'")
                            .ToList();
                        sb.Append(parameter.Key);
                        sb.Append(" IN (");
                        sb.Append(string.Join(",", safeValues));
                        sb.Append(")");
                        sb.Append(relation);
                    }
                    else
                    {
                        sb.Append(parameter.Key);
                        sb.Append(" IS NULL");
                        sb.Append(relation);
                    }
                    continue;
                }

                sb.Append(parameter.Key);
                sb.Append(" = ");
                sb.Append(dbHelper.GetParameter(parameter.Key));
                sb.Append(relation);
            }

            if (sb.Length > 0)
            {
                // 去掉末尾多余的 relation，与原 result.Substring(0, result.Length - relation.Length) 等价
                var text = sb.ToString(0, sb.Length - relation.Length);
                sb.Return(false);
                return text;
            }
            sb.Return(false);
            return string.Empty;
        }
        #endregion

        #region public static string GetWhereString(this IDbHelper dbHelper, string[] names, ref Object[] values, string relation) 获得条件语句
        /// <summary>
        /// 获得条件语句
        /// 20110523 吉日嘎拉，改进空数组
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="names">字段名</param>
        /// <param name="values">字段值</param>
        /// <param name="relation">逻辑关系</param>
        /// <returns>字符串</returns>
        #endregion

        #region public static string GetWhereString(this IDbHelper dbHelper, string[] names, ref Object[] values, string relation) 获得条件语句
        /// <summary>
        /// 获得条件语句
        /// 20110523 吉日嘎拉，改进空数组
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="names">字段名</param>
        /// <param name="values">字段值</param>
        /// <param name="relation">逻辑关系</param>
        /// <returns>字符串</returns>
        public static string GetWhereString(this IDbHelper dbHelper, ref string[] names, Object[] values, string relation)
        {
            // 修复 P-7：循环内不再逐次 result +=，改为 StringBuilder 一次成型
            var sb = PoolUtil.StringBuilder.Get();
            var subSqlQuery = string.Empty;
            for (var i = 0; i < names.Length; i++)
            {
                if ((names[i] != null) && (names[i].Length > 0))
                {
                    //if (values[i] == null || (values[i].ToString()).IsNullOrEmpty())
                    if (values[i] == null)
                    {
                        subSqlQuery = "" + names[i] + " IS NULL";
                        // 这里就不需要参数化了
                        names[i] = null;
                    }
                    else
                    {
                        if (values[i] is Array)
                        {
                            //修复：不再强转 string[]（其他数组类型会抛 InvalidCastException），
                            //并对每个值转义，防止 SQL 注入
                            var arrayValues = ((Array)values[i]).Cast<object>()
                                .Where(t => t != null)
                                .Select(t => "'" + SqlSafe(Convert.ToString(t)) + "'")
                                .ToList();
                            if (arrayValues.Count > 0)
                            {
                                subSqlQuery = "" + names[i] + " IN (" + string.Join(",", arrayValues) + ")";
                            }
                            else
                            {
                                subSqlQuery = "" + names[i] + " IS NULL";
                            }
                            // 这里就不需要参数化了
                            names[i] = null;
                        }
                        else
                        {
                            subSqlQuery = "" + names[i] + " = " + dbHelper.GetParameter(names[i]) + "";
                            //if ((values[i].ToString().IndexOf('[') >= 0) || (values[i].ToString().IndexOf(']') >= 0))
                            //{
                            //    values[i] = values[i].ToString().Replace("[", "/[");
                            //    values[i] = values[i].ToString().Replace("]", "/]");
                            //    values[i] = SqlSafe(values[i].ToString());
                            //    subSqlQuery = " (" + names[i] + " LIKE '" + values[i] + "' ESCAPE '/') ";
                            //    values[i] = null;
                            //    subSqlQuery = " (" + names[i] + " LIKE ? ESCAPE '/') ";
                            //}
                        }
                        // 这里操作，就会有些重复了，不应该进行处理
                        // values[i] = this.SqlSafe(values[i].ToString());
                    }
                    sb.Append(subSqlQuery);
                    sb.Append(relation);
                }
            }
            if (sb.Length > 0)
            {
                // 去掉末尾多余的 relation，与原 result.Substring(0, result.Length - relation.Length) 等价
                var text = sb.ToString(0, sb.Length - relation.Length);
                sb.Return(false);
                return text;
            }
            sb.Return(false);
            return string.Empty;
        }
        #endregion

        #region public static int UpdateRecord(this IDbHelper dbHelper, string tableName, string name, string value, string targetField, object targetValue, int commandTimeout = 30) 更新记录
        /// <summary>
        /// 更新记录
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="tableName">目标表名</param>
        /// <param name="name">主键</param>
        /// <param name="value">主键值</param>
        /// <param name="targetField">更新字段</param>
        /// <param name="targetValue">更新值</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>影响行数</returns>
        public static int UpdateRecord(this IDbHelper dbHelper, string tableName, string name, string value, string targetField, object targetValue, int commandTimeout = 30)
        {
            var result = 0;
            var sqlBuilder = new SqlBuilder(dbHelper);
            sqlBuilder.BeginUpdate(tableName);
            sqlBuilder.SetValue(targetField, targetValue);
            sqlBuilder.SetWhere(name, value);
            result = sqlBuilder.EndUpdate(commandTimeout: commandTimeout);
            return result;
        }
        #endregion

        #region public static int Insert(this IDbHelper dbHelper, string tableName, string[] targetFields, Object[] targetValues, int commandTimeout = 30) 设置属性
        /// <summary>
        /// 设置属性
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="tableName">目标表名</param>
        /// <param name="targetFields">更新字段</param>
        /// <param name="targetValues">更新值</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>影响行数</returns>
        public static int Insert(this IDbHelper dbHelper, string tableName, string[] targetFields, Object[] targetValues, int commandTimeout = 30)
        {
            var sqlBuilder = new SqlBuilder(dbHelper);
            sqlBuilder.BeginInsert(tableName);
            for (var i = 0; i < targetFields.Length; i++)
            {
                sqlBuilder.SetValue(targetFields[i], targetValues[i]);
            }
            return sqlBuilder.EndInsert(commandTimeout: commandTimeout);
        }
        #endregion

        #region public static DataTable GetFromProcedure(this IDbHelper dbHelper, string procedureName, string tableName, int commandTimeout = 30) 通过存储过程获取表数据
        /// <summary>
        /// 通过存储过程获取表数据
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="procedureName">存储过程名</param>
        /// <param name="tableName">填充表</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据权限</returns>
        public static DataTable GetFromProcedure(this IDbHelper dbHelper, string procedureName, string tableName, int commandTimeout = 30)
        {
            var dt = new DataTable(tableName);
            dt = dbHelper.Fill(dt, procedureName, (IDbDataParameter[])null, CommandType.StoredProcedure, commandTimeout: commandTimeout);
            return dt;
        }
        #endregion

        #region public static DataTable GetFromProcedure(this IDbHelper dbHelper, string procedureName, string tableName, string id, int commandTimeout = 30) 通过存储过程获取表数据
        /// <summary>
        /// 通过存储过程获取表数据
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="procedureName">存储过程名</param>
        /// <param name="tableName">填充表</param>
        /// <param name="id">主键值</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据权限</returns>
        public static DataTable GetFromProcedure(this IDbHelper dbHelper, string procedureName, string tableName, string id, int commandTimeout = 30)
        {
            var names = new string[1];
            var values = new Object[1];
            names[0] = BaseUtil.FieldId;
            values[0] = id;
            var dt = new DataTable(tableName);
            dt = dbHelper.Fill(dt, procedureName, dbHelper.MakeParameters(names, values), CommandType.StoredProcedure, commandTimeout: commandTimeout);
            return dt;
        }
        #endregion

        #region public static List<T> GetList<T>(T t) 获取List泛型
        /// <summary>
        /// 获取List泛型
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="t"></param>
        /// <returns></returns>
        public static List<T> GetList<T>(T t)
        {
            var result = new List<T> { t };
            return result;
        }
        #endregion
    }
}
