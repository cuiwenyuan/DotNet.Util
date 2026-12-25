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
    ///     2022-10-12 版本：5.0    Troy.Cui 优化
    ///     2015-11-13 宋彪    增加输出最大数量，增加是否输出分页数的方法
    ///     2015.01.31 版本：2.2    潘齐民   修改分页方法，SqlServer库查询条件从Between strat And end 改成小于等于end 大于start
    ///     2014.08.08 版本：2.1    SongBiao 修改分页方法 多表联合显示查询字段的位置
    ///     2014.01.23 版本：2.o    JiRiGaLa 整理 Oracle 分页功能
    ///     2013.11.03 版本：1.1    HongMing 获取分页数据 增加MySQL
    ///		2012.02.05 版本：1.0	JiRiGaLa 分离程序。
    ///
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2012.02.05</date>
    /// </author>
    /// </summary>
    public partial class DbUtil
    {
        #region public static DataTable GetDataTableByPage(this IDbHelper dbHelper, int recordCount, int pageNo, int pageSize, string sql, string condition, IDbDataParameter[] dbParameters, string sortExpression = null, string sortDirection = null, int commandTimeout = 30)

        /// <summary>
        /// 分页获取指定数量的数据
        /// </summary>
        /// <param name="dbHelper">数据源</param>
        /// <param name="recordCount">获取多少条</param>
        /// <param name="pageNo">当前页</param>
        /// <param name="pageSize">每页记录数</param>
        /// <param name="sql"></param>
        /// <param name="condition">条件</param>
        /// <param name="dbParameters"></param>
        /// <param name="sortExpression">排序字段</param>
        /// <param name="sortDirection">排序</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns></returns>
        public static DataTable GetDataTableByPage(this IDbHelper dbHelper, int recordCount, int pageNo, int pageSize, string sql, string condition, IDbDataParameter[] dbParameters, string sortExpression = null, string sortDirection = null, int commandTimeout = 30)
        {
            sortExpression = GetSafeSortExpression(sortExpression);
            sortDirection = GetSafeSortDirection(sortDirection);
            var sqlCount = GetPageRowCount(recordCount, pageNo, pageSize);
            GetPageRange(pageNo, pageSize, out var sqlStart, out var sqlEnd);

            var commandText = string.Empty;

            switch (dbHelper.CurrentDbType)
            {
                case CurrentDbType.SqlServer:
                    //Troy Cui 20160521 针对MSSQL自动构造T别名表，如果手动构造过T，就不用了。
                    if (sql.ToUpper().Trim().StartsWith("SELECT") && !sql.ToUpper().Trim().EndsWith(")T"))
                    {
                        sql = "(" + sql + ") T ";
                    }
                    //Troy 20160605 将条件放在内部，解决筛选不到的bug。
                    if (!condition.IsNullOrEmpty())
                    {
                        sql = "(SELECT * FROM " + sql + " WHERE " + condition + ") T";
                    }
                    // 2008/2008 R2 以及版本未知时用 ROW_NUMBER。2012（主版本 11）起才用 OFFSET/FETCH。
                    if (SupportsSqlServerOffsetFetch(dbHelper))
                    {
                        commandText = "SELECT * FROM " + GetOffsetFetchSource(sql)
                                      + " ORDER BY " + sortExpression + " " + sortDirection
                                      + " OFFSET " + sqlStart + " ROWS FETCH NEXT " + pageSize + " ROWS ONLY";
                    }
                    else
                    {
                        commandText = "SELECT * FROM ( "
                                      + "SELECT ROW_NUMBER() OVER(ORDER BY " + sortExpression + " " + sortDirection + ") AS ROWNUM, "
                                      + "* FROM " + sql + " ) A "
                                      + " WHERE ROWNUM > " + sqlStart + " AND ROWNUM <= " + sqlEnd;
                    }
                    break;
                case CurrentDbType.Db2:
                    commandText = "SELECT * FROM ( "
                               + "SELECT ROW_NUMBER() OVER(ORDER BY " + sortExpression + " " + sortDirection + ") AS ROWNUM, "
                               + "* FROM " + sql + " ) A "
                               + " WHERE ROWNUM > " + sqlStart + " AND ROWNUM <= " + sqlEnd;

                    break;
                case CurrentDbType.Access:
                    if (sql.IndexOf("SELECT", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        sql = " (" + sql + ") ";
                    }
                    //修复：内层 TOP 应取到当前页末尾（sqlEnd），否则会返回上一页的数据
                    commandText = string.Format("SELECT * FROM (SELECT TOP {0} * FROM (SELECT TOP {1} * FROM {2} T ORDER BY {3} " + sortDirection + ") T1 ORDER BY {4} DESC ) T2 ORDER BY {5} " + sortDirection
                                    , sqlCount, sqlEnd, sql, sortExpression, sortExpression, sortExpression);
                    break;
                case CurrentDbType.Oracle:
                    //commandText = string.Format(@"SELECT T.*, ROWNUM RN FROM ({0} AND ROWNUM <= {1} ORDER BY {2}) T WHERE ROWNUM > {3}", sql, sqlEnd, sortExpression, sqlStart);
                    //Troy Cui 2017.12.14 Oracle分页
                    if (sql.ToUpper().Trim().StartsWith("SELECT") && !sql.ToUpper().Trim().EndsWith(")T"))
                    {
                        //将条件放在内部，解决筛选不到的bug
                        if (!condition.IsNullOrEmpty())
                        {
                            sql += " AND " + condition + "";
                        }
                        if (!sortExpression.IsNullOrEmpty() && !sortDirection.IsNullOrEmpty())
                        {
                            sql += " ORDER BY " + sortExpression + " " + sortDirection + "";
                        }
                        sql = "(" + sql + ") T ";
                    }
                    else
                    {
                        //将条件放在内部，解决筛选不到的bug
                        if (!condition.IsNullOrEmpty())
                        {
                            sql += " WHERE " + condition + "";
                        }
                        if (!sortExpression.IsNullOrEmpty() && !sortDirection.IsNullOrEmpty())
                        {
                            sql += " ORDER BY " + sortExpression + " " + sortDirection + "";
                        }
                        //Troy Cui 2018.03.14 bug修复
                        sql = "(SELECT * FROM " + sql + ") T ";
                    }
                    commandText = string.Format(@"SELECT * FROM (SELECT T.*, ROWNUM RN FROM {0} WHERE ROWNUM <= {2}) T WHERE RN > {1}", sql, sqlStart, sqlEnd);
                    break;
                case CurrentDbType.MySql:
                case CurrentDbType.SQLite:
                    if (sql.IndexOf("SELECT", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        sql = " (" + sql + ") ";
                    }
                    commandText = string.Format("SELECT * FROM {0} ORDER BY {1} {2} LIMIT {3},{4}", sql, sortExpression, sortDirection, sqlStart, pageSize);
                    break;
                case CurrentDbType.PostgreSql:
                    if (sql.IndexOf("SELECT", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        sql = " (" + sql + ") ";
                    }
                    commandText = string.Format("SELECT * FROM {0} ORDER BY {1} {2} LIMIT {3} OFFSET {4}", sql, sortExpression, sortDirection, pageSize, sqlStart);
                    break;
            }
            return dbHelper.Fill(commandText, dbParameters: dbParameters, commandTimeout: commandTimeout);
        }
        #endregion

        #region public static DataTable GetDataTableByPage(this IDbHelper dbHelper, out int recordCount, int pageNo = 1, int pageSize = 20, string sortExpression = null, string sortDirection = null, string tableName = null, string condition = null, string selectField = " * ", int commandTimeout = 30)
        /// <summary>
        /// 使用存储过程获取分页数据
        /// </summary>
        /// <param name="dbHelper">数据源</param>
        /// <param name="recordCount">返回的记录数</param>
        /// <param name="pageNo">当前页</param>
        /// <param name="pageSize">每页记录数</param>
        /// <param name="sortExpression">排序字段</param>
        /// <param name="sortDirection">排序</param>
        /// <param name="tableName">表名</param>
        /// <param name="condition">查询条件</param>
        /// <param name="selectField">查询字段</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns></returns>
        public static DataTable GetDataTableByPage(this IDbHelper dbHelper, out int recordCount, int pageNo = 1, int pageSize = 20, string sortExpression = null, string sortDirection = null, string tableName = null, string condition = null, string selectField = " * ", int commandTimeout = 30)
        {
            tableName = tableName.ToTableName();
            DataTable dt = null;
            recordCount = 0;
            if (selectField.IsNullOrEmpty())
            {
                selectField = "*";
            }
            if (condition.IsNullOrEmpty())
            {
                condition = string.Empty;
            }
            var dbParameters = new List<IDbDataParameter>();
            var dbDataParameter = dbHelper.MakeParameter("RecordCount", recordCount, DbType.Int64, 0, ParameterDirection.Output);
            dbParameters.Add(dbDataParameter);
            dbParameters.Add(dbHelper.MakeParameter("PageNo", pageNo));
            dbParameters.Add(dbHelper.MakeParameter("PageSize", pageSize));
            dbParameters.Add(dbHelper.MakeParameter("SortExpression", sortExpression));
            dbParameters.Add(dbHelper.MakeParameter("SortDirection", sortDirection));
            dbParameters.Add(dbHelper.MakeParameter("TableName", tableName));
            dbParameters.Add(dbHelper.MakeParameter("SelectField", selectField));
            dbParameters.Add(dbHelper.MakeParameter("WhereConditional", condition));
            dt = dbHelper.Fill("GetRecordByPage", dbParameters.ToArray(), CommandType.StoredProcedure, commandTimeout: commandTimeout);
            //修复：输出参数可能为 null/空，避免 int.Parse 抛 FormatException/NullReferenceException
            recordCount = dbDataParameter.Value.ToInt();
            return dt;
        }
        #endregion

        #region public static DataTable GetDataTableByPage(this IDbHelper dbHelper, int recordCount, int pageNo, int pageSize, string sql, IDbDataParameter[] dbParameters, string sortExpression = null, string sortDirection = null, int commandTimeout = 30)

        /// <summary>
        /// 分页获取指定数量的数据
        /// </summary>
        /// <param name="dbHelper">数据源</param>
        /// <param name="recordCount">获取多少条</param>
        /// <param name="pageNo">当前页</param>
        /// <param name="pageSize">每页记录数</param>
        /// <param name="sql">自定义的查询语句</param>
        /// <param name="dbParameters"></param>
        /// <param name="sortExpression">排序字段</param>
        /// <param name="sortDirection">排序</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns></returns>
        public static DataTable GetDataTableByPage(this IDbHelper dbHelper, int recordCount, int pageNo, int pageSize, string sql, IDbDataParameter[] dbParameters, string sortExpression = null, string sortDirection = null, int commandTimeout = 30)
        {
            sql = sql.ToTableName();
            sortExpression = GetSafeSortExpression(sortExpression);
            sortDirection = GetSafeSortDirection(sortDirection);
            var sqlCount = GetPageRowCount(recordCount, pageNo, pageSize);
            GetPageRange(pageNo, pageSize, out var sqlStart, out var sqlEnd);

            var commandText = string.Empty;

            switch (dbHelper.CurrentDbType)
            {
                case CurrentDbType.SqlServer:
                    if (SupportsSqlServerOffsetFetch(dbHelper))
                    {
                        commandText = "SELECT * FROM " + GetOffsetFetchSource(sql)
                                      + " ORDER BY " + sortExpression + " " + sortDirection
                                      + " OFFSET " + sqlStart + " ROWS FETCH NEXT " + pageSize + " ROWS ONLY";
                        break;
                    }
                    goto case CurrentDbType.Db2;
                case CurrentDbType.Db2:
                    //修复：sql 可能已被 ToTableName() 包裹为 "(SELECT ...)"，需先还原再去掉 SELECT 前缀
                    var rowNumberSql = sql;
                    if (rowNumberSql.StartsWith("(", StringComparison.Ordinal) && rowNumberSql.EndsWith(")", StringComparison.Ordinal))
                    {
                        rowNumberSql = rowNumberSql.Substring(1, rowNumberSql.Length - 2);
                    }
                    rowNumberSql = rowNumberSql.TrimStart();
                    if (rowNumberSql.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
                    {
                        rowNumberSql = rowNumberSql.Substring(6);
                    }
                    commandText = "SELECT * FROM ( " + "SELECT ROW_NUMBER() OVER (ORDER BY " + sortExpression + " " + sortDirection + ") AS ROWNUM, " + rowNumberSql + " ) A " + " WHERE ROWNUM > " + sqlStart + " AND ROWNUM <= " + sqlEnd;
                    break;
                case CurrentDbType.Access:
                    //修复：内层 TOP 应取到当前页末尾（sqlEnd），否则会返回上一页的数据
                    commandText = string.Format("SELECT * FROM (SELECT TOP {0} * FROM (SELECT TOP {1} * FROM {2} T ORDER BY {3} " + sortDirection + ") T1 ORDER BY {4} DESC) T2 ORDER BY {5} " + sortDirection
                                    , sqlCount, sqlEnd, sql, sortExpression, sortExpression, sortExpression);
                    break;
                case CurrentDbType.Oracle:
                    commandText = string.Format(@"SELECT T.*, ROWNUM RN FROM ({0} AND ROWNUM <= {1} ORDER BY {2}) T WHERE ROWNUM > {3}", sql, sqlEnd, sortExpression, sqlStart);
                    break;
                case CurrentDbType.MySql:
                case CurrentDbType.SQLite:
                    commandText = string.Format("SELECT * FROM {0} ORDER BY {1} {2} LIMIT {3},{4}", sql, sortExpression, sortDirection, sqlStart, pageSize);
                    break;
                case CurrentDbType.PostgreSql:
                    commandText = string.Format("SELECT * FROM {0} ORDER BY {1} {2} LIMIT {3} OFFSET {4}", sql, sortExpression, sortDirection, pageSize, sqlStart);
                    break;
            }
            return dbHelper.Fill(commandText, dbParameters: dbParameters, commandTimeout: commandTimeout);
        }
        #endregion

        #region public static DataTable GetDataTableByPage(this IDbHelper dbHelper, string tableName, string selectField, int pageNo, int pageSize, string conditions, string orderBy, int commandTimeout = 30)
        /// <summary>
        /// 获取分页数据
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="tableName">表名</param>
        /// <param name="selectField">选择字段</param>
        /// <param name="pageNo">当前页</param>
        /// <param name="pageSize">每页显示多少条</param>
        /// <param name="conditions">查询条件</param>
        /// <param name="orderBy">排序字段</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据表</returns>
        public static DataTable GetDataTableByPage(this IDbHelper dbHelper, string tableName, string selectField, int pageNo, int pageSize, string conditions, string orderBy, int commandTimeout = 30)
        {
            return GetDataTableByPage(dbHelper, tableName, selectField, pageNo, pageSize, conditions, null, orderBy, commandTimeout: commandTimeout);
        }
        #endregion

        #region public static DataTable GetDataTableByPage(this IDbHelper dbHelper, string tableName, string selectField, int pageNo, int pageSize, string conditions, IDbDataParameter[] dbParameters, string orderBy, string currentIndex = null, int commandTimeout = 30)
        /// <summary>
        /// 获取分页数据（防注入功能的）
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="tableName">表名</param>
        /// <param name="selectField">选择字段</param>
        /// <param name="pageNo">当前页</param>
        /// <param name="pageSize">每页显示多少条</param>
        /// <param name="conditions">查询条件</param>
        /// <param name="dbParameters">查询参数</param>
        /// <param name="orderBy">排序字段</param>
        /// <param name="currentIndex">当前的索引</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据表</returns>
        public static DataTable GetDataTableByPage(this IDbHelper dbHelper, string tableName, string selectField, int pageNo, int pageSize, string conditions, IDbDataParameter[] dbParameters, string orderBy, string currentIndex = null, int commandTimeout = 30)
        {
            tableName = tableName.ToTableName();
            orderBy = GetSafeSortExpression(orderBy);
            GetPageRange(pageNo, pageSize, out var sqlStart, out var sqlEnd);
            if (currentIndex == null)
            {
                currentIndex = string.Empty;
            }
            if (!conditions.IsNullOrEmpty())
            {
                conditions = "WHERE " + conditions;
            }
            var sb = PoolUtil.StringBuilder.Get();

            if (dbHelper.CurrentDbType == CurrentDbType.Oracle)
            {
                if (!string.IsNullOrWhiteSpace(orderBy))
                {
                    orderBy = " ORDER BY " + orderBy;
                }
                // 2014.08.08 宋彪修改
                sb.Append(string.Format("SELECT * FROM (SELECT ROWNUM RN, TT.* FROM ((SELECT " + currentIndex + " " + selectField + " FROM {0} {1} {2} )TT)) ZZ WHERE ZZ.RN <={3} AND ZZ.RN >{4} ", tableName, conditions, orderBy, sqlEnd, sqlStart));
            }
            else if (dbHelper.CurrentDbType == CurrentDbType.SqlServer)
            {
                if (SupportsSqlServerOffsetFetch(dbHelper))
                {
                    sb.Append(string.Format("SELECT {0} FROM {1} {2} ORDER BY {3} OFFSET {4} ROWS FETCH NEXT {5} ROWS ONLY", selectField, GetOffsetFetchSource(tableName), conditions, orderBy, sqlStart, pageSize));
                }
                else
                {
                    sb.Append(string.Format("SELECT * FROM (SELECT ROW_NUMBER() OVER(ORDER BY {0}) AS RowIndex, " + selectField + " FROM {1} {2}) AS PageTable WHERE RowIndex <={3} AND RowIndex >{4} ", orderBy, GetOffsetFetchSource(tableName), conditions, sqlEnd, sqlStart));
                }
            }
            else if (dbHelper.CurrentDbType == CurrentDbType.MySql
                || dbHelper.CurrentDbType == CurrentDbType.SQLite)
            {
                sb.Append(string.Format("SELECT {0} FROM {1} {2} ORDER BY {3} LIMIT {4}, {5}", selectField, tableName, conditions, orderBy, sqlStart, pageSize));
            }
            else if (dbHelper.CurrentDbType == CurrentDbType.PostgreSql)
            {
                sb.Append(string.Format("SELECT {0} FROM {1} {2} ORDER BY {3} LIMIT {4} OFFSET {5}", selectField, tableName, conditions, orderBy, pageSize, sqlStart));
            }

            var dt = new DataTable(tableName);
            if (dbParameters != null && dbParameters.Length > 0)
            {
                dt = dbHelper.Fill(sb.Return(), dbParameters: dbParameters, commandTimeout: commandTimeout);
            }
            else
            {
                dt = dbHelper.Fill(sb.Return(), commandTimeout: commandTimeout);
            }

            return dt;
        }
        #endregion

        #region public static DataTable GetDataTableByPage(this IDbHelper dbHelper, out int recordCount, string tableName, string selectField, int pageNo, int pageSize, string conditions, IDbDataParameter[] dbParameters, string orderBy, int? maxOutPut = null, bool showRecordCount = true, int commandTimeout = 30)
        /// <summary>
        /// 获取分页数据（防注入功能的）
        /// </summary>
        /// <param name="recordCount">记录条数</param>
        /// <param name="dbHelper">dbHelper</param>
        /// <param name="tableName">表名</param>
        /// <param name="selectField">选择字段</param>
        /// <param name="pageNo">当前页</param>
        /// <param name="pageSize">每页显示多少条</param>
        /// <param name="conditions">查询条件</param>
        /// <param name="dbParameters">查询参数</param>
        /// <param name="orderBy">排序字段</param>
        /// <param name="maxOutPut">最大输出数量</param>
        /// <param name="showRecordCount">是否显示分页数量</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据表</returns>
        public static DataTable GetDataTableByPage(this IDbHelper dbHelper, out int recordCount, string tableName, string selectField, int pageNo, int pageSize, string conditions, IDbDataParameter[] dbParameters, string orderBy, int? maxOutPut = null, bool showRecordCount = true, int commandTimeout = 30)
        {
            DataTable result = null;
            recordCount = 0;
            if (dbHelper != null)
            {
                if (showRecordCount)
                {
                    recordCount = GetCount(dbHelper, tableName, conditions, dbParameters: dbParameters, commandTimeout: commandTimeout);
                    recordCount = recordCount > maxOutPut ? (int)maxOutPut : recordCount;
                }
                result = GetDataTableByPage(dbHelper, tableName, selectField, pageNo, pageSize, conditions, dbParameters, orderBy, commandTimeout: commandTimeout);
            }
            return result;
        }
        #endregion
    }
}
