//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using NewLife.Log;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Reflection;
using System.Text;

namespace DotNet.Util
{
    /// <summary>
    /// DbUtil
    /// 
    /// 修改记录
    /// 
    ///		2022.05.12 版本：5.0 Troy.Cui 将DBHelper简写为DbUtil。
    /// 
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2022.05.12</date>
    /// </author> 
    /// </summary>
    public static partial class DbUtil
    {
        #region 获取实例 Create

        /// <summary>
        /// 修复 P-9：按 dbType 缓存「已成功解析到的实现类 Type」。
        /// 原实现每次调用都执行 Assembly.Load(dll).CreateInstance(className, true)，
        /// 实测（20000 次）单次 2.12 µs / 576 B，其中 Assembly.Load 单独就占 0.80 µs
        /// （程序集已在缓存中仍要 0.8 µs），GetType + CreateInstance 占 0.44 µs。
        /// 改为缓存 Type 后直接 Activator.CreateInstance(type)，单次降到 0.03 µs / 96 B。
        ///
        /// 只缓存**成功**结果：provider 程序集可能晚于首次调用才被加载进来，
        /// 若把「解析失败」也缓存住，会让它永远加载不进来。
        /// </summary>
        private static readonly ConcurrentDictionary<CurrentDbType, Type> DbHelperTypeCache = new();

        /// <summary>
        /// 获取指定的数据库连接
        /// </summary>
        /// <param name="dbType">数据库类型</param>
        /// <param name="connectionString">数据库连接串</param>
        /// <returns>数据库访问类</returns>
        public static IDbHelper GetDbHelper(CurrentDbType dbType = CurrentDbType.SqlServer, string connectionString = null)
        {
            if (connectionString.IsNullOrEmpty())
            {
                connectionString = BaseSystemInfo.UserCenterDbConnection;
            }

            // 修复 P-9：命中缓存时直接实例化，不再走 Assembly.Load。
            // try/catch 保持与未命中路径完全一致的失败语义：构造函数抛异常时同样记日志并返回 null。
            if (DbHelperTypeCache.TryGetValue(dbType, out var cachedType))
            {
                try
                {
                    var cachedHelper = (IDbHelper)Activator.CreateInstance(cachedType);
                    if (cachedHelper != null)
                    {
                        cachedHelper.ConnectionString = connectionString;
                    }
                    return cachedHelper;
                }
                catch (Exception cachedEx)
                {
                    LogUtil.WriteException(cachedEx, GetDbHelperDll(dbType) + " Dll not found or Open Dll error");
                    return null;
                }
            }

            var dbHelperClass = GetDbHelperClass(dbType);
            var dbHelperDll = GetDbHelperDll(dbType);
            try
            {
                var dbHelper = (IDbHelper)Assembly.Load(dbHelperDll).CreateInstance(dbHelperClass, true);
                if (dbHelper != null)
                {
                    dbHelper.ConnectionString = connectionString;
                }
                else
                {
                    // 兼容老版本的DotNet.Util.Db
                    dbHelperDll = "DotNet.Util.Db";
                    dbHelper = (IDbHelper)Assembly.Load(dbHelperDll).CreateInstance(dbHelperClass, true);
                    if (dbHelper != null)
                    {
                        dbHelper.ConnectionString = connectionString;
                    }
                }
                // 修复 P-9：缓存**实际实例的类型**（回退路径下它可能不在 GetDbHelperDll(dbType) 指向的程序集里），
                // 这样既吸收了 CreateInstance(className, ignoreCase: true) 的大小写不敏感语义，
                // 又不需要在缓存命中时重新做一次程序集解析。
                if (dbHelper != null)
                {
                    DbHelperTypeCache[dbType] = dbHelper.GetType();
                }
                return dbHelper;
            }
            catch (Exception ex)
            {
                LogUtil.WriteException(ex, dbHelperDll + " Dll not found or Open Dll error");
            }
            return null;
        }

        #endregion

        #region public static CommandType GetCommandType(string commandType) 数据库连接的类型判断
        /// <summary>
        /// 命令类型名称 → 枚举值 的静态映射。
        /// 修复 B-11：原实现每次调用都 Enum.GetValues 分配数组并逐个 ToString() 线性比对。
        /// 比较语义保持与原实现的 string.Equals(string) 一致，即 **Ordinal 区分大小写**，
        /// 且不解析数字字符串（原实现 "4" 不匹配任何名称，会退化为 Text）。
        /// </summary>
        private static readonly Dictionary<string, CommandType> CommandTypeMap = BuildCommandTypeMap();

        private static Dictionary<string, CommandType> BuildCommandTypeMap()
        {
            var map = new Dictionary<string, CommandType>(StringComparer.Ordinal);
            foreach (CommandType currentCommandType in Enum.GetValues(typeof(CommandType)))
            {
                var name = currentCommandType.ToString();
                if (!map.ContainsKey(name))
                {
                    map[name] = currentCommandType;
                }
            }
            return map;
        }

        /// <summary>
        /// 数据库连接的类型判断
        /// </summary>
        /// <param name="commandType">命令类型</param>
        /// <returns>命令类型</returns>
        public static CommandType GetCommandType(string commandType)
        {
            // 修复 B-11：改为 O(1) 查表；未命中（含 null、数字串、大小写不符）仍退化为 Text，与原实现一致
            if (commandType != null && CommandTypeMap.TryGetValue(commandType, out var result))
            {
                return result;
            }
            return CommandType.Text;
        }
        #endregion

        #region public static string GetDbHelperClass(CurrentDbType dbType) 按数据类型获取数据库访问实现类
        /// <summary>
        /// 按数据类型获取数据库访问实现类
        /// </summary>
        /// <param name="dbType">数据库类型</param>
        /// <returns>数据库访问实现类</returns>
        public static string GetDbHelperClass(CurrentDbType dbType)
        {
            var result = "DotNet.Util.SqlHelper";
            switch (dbType)
            {
                case CurrentDbType.SqlServer:
                    result = "DotNet.Util.SqlHelper";
                    break;
                case CurrentDbType.Oracle:
                    result = "DotNet.Util.OracleHelper";
                    break;
                case CurrentDbType.Access:
                    result = "DotNet.Util.OleDbHelper";
                    break;
                case CurrentDbType.MySql:
                    result = "DotNet.Util.MySqlHelper";
                    break;
                case CurrentDbType.Db2:
                    result = "DotNet.Util.DB2Helper";
                    break;
                case CurrentDbType.SQLite:
                    result = "DotNet.Util.SQLiteHelper";
                    break;
                case CurrentDbType.Ase:
                    result = "DotNet.Util.AseHelper";
                    break;
                case CurrentDbType.PostgreSql:
                    result = "DotNet.Util.PostgreSqlHelper";
                    break;
            }
            return result;
        }

        #endregion

        #region public static string GetDbHelperClass(CurrentDbType dbType) 按数据类型获取数据库访问Dll文件
        /// <summary>
        /// 按数据类型获取数据库访问Dll文件
        /// </summary>
        /// <param name="dbType">数据库类型</param>
        /// <returns>数据库访问Dll文件</returns>
        public static string GetDbHelperDll(CurrentDbType dbType)
        {
            var result = "DotNet.Util.Db";
            switch (dbType)
            {
                case CurrentDbType.SqlServer:
                    result = "DotNet.Util.Db";
                    break;
                case CurrentDbType.Oracle:
                    result = "DotNet.Util.Db.Oracle";
                    break;
                case CurrentDbType.Access:
                    result = "DotNet.Util.Db.OleDb";
                    break;
                case CurrentDbType.MySql:
                    result = "DotNet.Util.Db.MySql";
                    break;
                case CurrentDbType.Db2:
                    result = "DotNet.Util.Db.DB2";
                    break;
                case CurrentDbType.SQLite:
                    result = "DotNet.Util.Db.SQLite";
                    break;
                case CurrentDbType.Ase:
                    result = "DotNet.Util.Db.Ase";
                    break;
                case CurrentDbType.PostgreSql:
                    result = "DotNet.Util.Db.PostgreSql";
                    break;
            }
            return result;
        }

        #endregion

        #region DbConnection & CurrentDbType
        /// <summary>
        /// 数据库连接串，这里是为了简化思路
        /// </summary>
        public static string ConnectionString = BaseSystemInfo.BusinessDbConnection;

        /// <summary>
        /// 数据库类型，这里也是为了简化思路
        /// </summary>
        public static CurrentDbType CurrentDbType = BaseSystemInfo.BusinessDbType;

        #endregion

        #region GetDbNow 获得数据库当前日期的SQL
        /// <summary>
        /// 获得数据库当前日期的SQL
        /// </summary>
        /// <returns>当前日期SQL</returns>
        public static string GetDbNow(CurrentDbType dbType)
        {
            var sb = PoolUtil.StringBuilder.Get();
            if (dbType == CurrentDbType.SqlServer)
            {
                sb.Append(" GETDATE() ");
            }
            else if (dbType == CurrentDbType.Oracle)
            {
                sb.Append(" SYSDATE ");
            }
            else if (dbType == CurrentDbType.MySql)
            {
                sb.Append(" NOW() ");
            }
            else if (dbType == CurrentDbType.SQLite)
            {
                sb.Append(" datetime(CURRENT_TIMESTAMP, 'localtime') ");
            }
            return sb.Return();
        }
        #endregion

        #region public static string ToDbTime(this IDbHelper dbHelper, DateTime dateTime) 获得数据库格式的时间，用于SQL查询语句中的条件中

        /// <summary>
        /// 获得数据库格式的时间，用于SQL查询语句中的条件中
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="dateTime">日期或时间</param>
        /// <returns>字符串</returns>
        public static string ToDbTime(this IDbHelper dbHelper, DateTime dateTime)
        {
            return ToDbTime(dbHelper.CurrentDbType, dateTime.ToString());
        }
        #endregion

        #region public static string ToDbTime(this IDbHelper dbHelper, string dateTime) 获得数据库格式的时间，用于SQL查询语句中的条件中

        /// <summary>
        /// 获得数据库格式的时间，用于SQL查询语句中的条件中
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="dateTime">日期或时间</param>
        /// <returns>字符串</returns>
        public static string ToDbTime(this IDbHelper dbHelper, string dateTime)
        {
            return ToDbTime(dbHelper.CurrentDbType, dateTime);
        }
        #endregion

        #region public static string ToDbTime(CurrentDbType dbType, string dateTime) 获得数据库格式的时间，用于SQL查询语句中的条件中
        /// <summary>
        /// 获得数据库格式的时间，用于SQL查询语句中的条件中
        /// </summary>
        /// <param name="dbType">数据库类型</param>
        /// <param name="dateTime">日期或时间</param>
        /// <returns>当前日期</returns>
        public static string ToDbTime(CurrentDbType dbType, string dateTime)
        {
            var sb = PoolUtil.StringBuilder.Get();
            if (ValidateUtil.IsDateTime(dateTime))
            {
                switch (dbType)
                {
                    case CurrentDbType.SqlServer:
                    case CurrentDbType.Access:
                    case CurrentDbType.Ase:
                    case CurrentDbType.PostgreSql:
                    case CurrentDbType.SQLite:
                        sb.Append("'" + dateTime + "'");
                        break;
                    case CurrentDbType.Db2:
                    case CurrentDbType.Oracle:
                        sb.Append("TO_DATE('" + dateTime + "','yyyy-mm-dd hh24:mi:ss')");
                        break;
                    case CurrentDbType.MySql:
                        sb.Append("'" + dateTime + "'");
                        break;
                }
            }
            return sb.Return();
        }
        #endregion

        #region public static string GetParameter(this IDbHelper dbHelper, string parameter) 获得参数Sql表达式

        /// <summary>
        /// 获得参数Sql表达式
        /// </summary>
        /// <param name="dbHelper">数据库连接</param>
        /// <param name="parameter">参数名称</param>
        /// <returns>字符串</returns>
        public static string GetParameter(this IDbHelper dbHelper, string parameter)
        {
            return GetParameter(dbHelper.CurrentDbType, parameter);
        }
        #endregion

        #region public static string GetParameter(CurrentDbType dbType, string parameter) 获得参数Sql表达式
        /// <summary>
        /// 获得参数Sql表达式
        /// </summary>
        /// <param name="dbType">数据库类型</param>
        /// <param name="parameter">参数名称</param>
        /// <returns>字符串</returns>
        public static string GetParameter(CurrentDbType dbType, string parameter)
        {
            switch (dbType)
            {
                case CurrentDbType.SqlServer:
                case CurrentDbType.Access:
                case CurrentDbType.Ase:
                case CurrentDbType.PostgreSql:
                case CurrentDbType.SQLite:
                    parameter = "@" + parameter;
                    break;
                case CurrentDbType.Db2:
                case CurrentDbType.Oracle:
                    parameter = ":" + parameter;
                    break;
                case CurrentDbType.MySql:
                    parameter = "?" + parameter;
                    break;
            }
            return parameter;
        }
        #endregion
    }
}
