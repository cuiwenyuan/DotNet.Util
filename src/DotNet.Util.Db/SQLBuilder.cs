//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace DotNet.Util
{
    /// <summary>
    /// SQLBuilder
    /// SQL语句生成器（适合简单的添加、删除、更新等语句，可以写出编译时强类型检查的效果）
    ///
    /// 修改记录
    ///
    ///     2022.05.12 版本：5.0 Troy.Cui    完善描述和Region。
    ///     2021.11.01 版本：5.0 Troy.Cui    改进性能，采用StringBuilderPool。
    ///     2013.04.01 版本：4.0 JiRiGaLa    改进性能，采用StringBuilder。
    ///     2012.03.17 版本：3.7 zhangyi     修改注释
    ///     2010.06.20 版本：3.1 JiRiGaLa	支持Oracle序列功能改进。
    ///     2010.06.13 版本：3.0 JiRiGaLa	改进为支持静态方法，不用数据库Open、Close的方式，AutoOpenClose开关。
    ///     2008.08.30 版本：2.3 JiRiGaLa	确认 BeginSelect 方法的正确性。
    ///     2008.08.29 版本：2.2 JiRiGaLa	改进 public string SetWhere(string targetFiled, Object[] targetValue) 方法。
    ///     2008.08.29 版本：2.1 JiRiGaLa	修正 BeginSelect、BeginInsert、BeginUpdate、BeginDelete。
    ///     2008.05.07 版本：2.0 JiRiGaLa	改进为多种数据库的支持类型。
    ///     2007.05.20 版本：1.8 JiRiGaLa	改进了OleDbCommand使其可以在多个事件穿插使用。
    ///     2006.02.22 版本：1.7 JiRiGaLa	改进了OleDbCommand使其可以在多个事件穿插使用。
    ///		2006.02.05 版本：1.6 JiRiGaLa	重新调整主键的规范化。
    ///		2006.01.20 版本：1.5 JiRiGaLa   修改主键,货币型的插入。
    ///		2005.12.29 版本：1.4 JiRiGaLa   修改主键,将公式的功能完善,提高效率。
    ///		2005.12.29 版本：1.3 JiRiGaLa   修改主键,将公式的功能完善,提高效率。
    ///		2005.08.08 版本：1.2 JiRiGaLa   修改主键，修改格式。
    ///		2005.12.30 版本：1.1 JiRiGaLa   数据库连接进行优化。
    ///		2005.12.29 版本：1.0 JiRiGaLa   主键创建。
    ///
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2022.05.12</date>
    /// </author>
    /// </summary>
    public partial class SqlBuilder
    {
        /// <summary>
        /// 是否预先获取Sequence分配自增量，用于Oracle和DB2
        /// </summary>
        public bool PreIdentity = true;

        /// <summary>
        /// 是否采用自增量的方式
        /// </summary>
        public bool Identity = false;

        /// <summary>
        ///  是否需要返回主键
        /// </summary>
        public bool ReturnId = true;

        /// <summary>
        /// 主键
        /// </summary>
        public string PrimaryKey = "Id";

        private DbOperation _sqlOperation = DbOperation.Update;
        /// <summary>
        /// 语句
        /// </summary>
        public string CommandText = string.Empty;

        //private StringBuilder _selectSql = null;

        private string _tableName = string.Empty;

        private StringBuilder _insertValue = null;

        private StringBuilder _insertField = null;

        private StringBuilder _updateSql = null;

        private StringBuilder _whereSql = null;

        private CurrentDbType _dbType = CurrentDbType.SqlServer;

        /// <summary>
        /// 获取前几条数据
        /// </summary>
        private int? _topN = null;

        /// <summary>
        /// 排序字段
        /// </summary>
        private string _orderBy = string.Empty;

        private IDbHelper _dbHelper = null;

        /// <summary>
        /// DbParameters
        /// </summary>
        public List<KeyValuePair<string, object>> DbParameters = new List<KeyValuePair<string, object>>();

        /// <summary>
        /// SqlBuilder
        /// </summary>
        /// <param name="currentDbType"></param>
        public SqlBuilder(CurrentDbType currentDbType)
        {
            _dbType = currentDbType;
            DbParameters = new List<KeyValuePair<string, object>>();
        }

        /// <summary>
        /// SqlBuilder
        /// </summary>
        /// <param name="dbHelper"></param>
        public SqlBuilder(IDbHelper dbHelper) : this(dbHelper.CurrentDbType)
        {
            _dbHelper = dbHelper;
        }

        /// <summary>
        /// SqlBuilder
        /// </summary>
        /// <param name="dbHelper"></param>
        /// <param name="identity"></param>
        public SqlBuilder(IDbHelper dbHelper, bool identity) : this(dbHelper)
        {
            Identity = identity;
        }

        /// <summary>
        /// SqlBuilder
        /// </summary>
        /// <param name="dbHelper"></param>
        /// <param name="identity"></param>
        /// <param name="returnId"></param>
        public SqlBuilder(IDbHelper dbHelper, bool identity, bool returnId) : this(dbHelper)
        {
            Identity = identity;
            ReturnId = returnId;
        }

        #region private static string TakeAndReturn(ref StringBuilder sb) 取出内容并归还对象池
        /// <summary>
        /// 取出字段内容并把 StringBuilder 归还对象池，同时把字段置 null。
        /// 修复 B-5：原实现直接对字段调用 Return()，归还后字段仍指向池内实例，
        /// 后续 SetWhere 等方法会读写已被他人取走的实例（use-after-return / 重复归还）。
        /// </summary>
        /// <param name="sb">池化 StringBuilder 字段</param>
        /// <returns>构建器内容；字段为 null 时返回空串</returns>
        private static string TakeAndReturn(ref StringBuilder sb)
        {
            if (sb == null)
            {
                return string.Empty;
            }

            var text = sb.Return();
            sb = null;
            return text;
        }
        #endregion

        #region private static void ReturnUnused(ref StringBuilder sb) 归还本路径未使用的构建器
        /// <summary>
        /// 归还本条 SQL 路径没有用到的池化 StringBuilder，避免每次构建泄漏实例。
        /// </summary>
        /// <param name="sb">池化 StringBuilder 字段</param>
        private static void ReturnUnused(ref StringBuilder sb)
        {
            if (sb == null)
            {
                return;
            }

            sb.Return(false);
            sb = null;
        }
        #endregion

        #region private void Prepare() 获得数据库连接相关
        /// <summary>
        /// 获得数据库连接
        /// </summary>
        private void Prepare()
        {
            // 修复 B-5：若上一次构建没有走到 End*（异常/中途放弃），
            // 残留的池化 StringBuilder 会直接泄漏；这里先统一归还。
            ReturnUnused(ref _insertValue);
            ReturnUnused(ref _insertField);
            ReturnUnused(ref _updateSql);
            ReturnUnused(ref _whereSql);

            _sqlOperation = DbOperation.Update;
            CommandText = string.Empty;
            _tableName = string.Empty;
            _insertValue = PoolUtil.StringBuilder.Get();
            _insertField = PoolUtil.StringBuilder.Get();
            _updateSql = PoolUtil.StringBuilder.Get();
            _whereSql = PoolUtil.StringBuilder.Get();

            // 2016-02-23 吉日嘎拉，提高性能，释放数据库连接，需要时再打开数据库连接，判断是否为空，要区别静态方法与动态调用方法
            /*
            if (DbHelper != null && !DbHelper.MustCloseConnection)
            {
                DbHelper.GetDbCommand().Parameters.Clear();
            }
            */
        }
        #endregion

        #region public void BeginSelect(string tableName) 开始查询
        /// <summary>
        /// 开始查询
        /// </summary>
        /// <param name="tableName">目标表</param>
        public void BeginSelect(string tableName)
        {
            Begin(tableName, DbOperation.Select);
        }
        #endregion

        #region public void SelectTop(int? topN) 获取前几条数据

        /// <summary>
        /// 获取前几条数据
        /// </summary>
        /// <param name="topN">几条</param>
        public void SelectTop(int? topN)
        {
            _topN = topN;
        }

        #endregion

        #region public void BeginInsert(string tableName) 开始插入
        /// <summary>
        /// 开始插入
        /// </summary>
        /// <param name="tableName">目标表</param>
        public void BeginInsert(string tableName)
        {
            Begin(tableName, DbOperation.Insert);
        }
        #endregion

        #region public void BeginReplace(string tableName) 开始插入
        /// <summary>
        /// 更新替换
        /// </summary>
        /// <param name="tableName">目标表</param>
        public void BeginReplace(string tableName)
        {
            Begin(tableName, DbOperation.ReplaceInto);
        }
        #endregion

        #region public void BeginInsert(string tableName, bool identity) 开始插入 传入是否自增
        /// <summary>
        /// 开始插入  传入是否自增
        /// </summary>
        /// <param name="tableName">目标表</param>
        /// <param name="identity">自增量方式</param>
        public void BeginInsert(string tableName, bool identity)
        {
            Identity = identity;
            Begin(tableName, DbOperation.Insert);
        }
        #endregion

        #region public void BeginInsert(string tableName, string primaryKey) 开始插入 传入主键
        /// <summary>
        /// 开始插入 传入主键
        /// </summary>
        /// <param name="tableName">目标表</param>
        /// <param name="primaryKey">主键</param>
        public void BeginInsert(string tableName, string primaryKey)
        {
            PrimaryKey = primaryKey;
            Begin(tableName, DbOperation.Insert);
        }
        #endregion

        #region public BeginUpdate(string tableName) 开始更新
        /// <summary>
        /// 开始更新
        /// </summary>
        /// <param name="tableName">目标表</param>
        public void BeginUpdate(string tableName)
        {
            Begin(tableName, DbOperation.Update);
        }
        #endregion

        #region public void BeginDelete(string tableName) 开始删除
        /// <summary>
        /// 开始删除
        /// </summary>
        /// <param name="tableName">目标表</param>
        public void BeginDelete(string tableName)
        {
            Begin(tableName, DbOperation.Delete);
        }
        #endregion

        #region public void BeginInsert(string tableName,string primaryKey, bool identity) 开始插入 传入是否自增
        /// <summary>
        /// 开始插入  传入是否自增
        /// </summary>
        /// <param name="tableName">目标表</param>
        /// <param name="primaryKey">主键</param>
        /// <param name="identity">自增量方式</param>
        public void BeginInsert(string tableName, string primaryKey, bool identity)
        {
            Identity = identity;
            PrimaryKey = primaryKey;
            Begin(tableName, DbOperation.Insert);
        }
        #endregion

        #region private void Begin(string tableName, DbOperation dbOperation) 开始增删改查
        /// <summary>
        /// 开始查询语句
        /// </summary>
        /// <param name="tableName">目标表</param>
        /// <param name="dbOperation">语句操作类别</param>
        private void Begin(string tableName, DbOperation dbOperation)
        {
            // 写入调试信息
#if DEBUG
            var milliStart = Environment.TickCount;
            Trace.WriteLine(DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture) + " :Begin: " + MethodBase.GetCurrentMethod()?.ReflectedType?.Name + "." + MethodBase.GetCurrentMethod()?.Name);
#endif

            Prepare();
            _tableName = tableName;
            _sqlOperation = dbOperation;

            // 写入调试信息
#if DEBUG
            var milliEnd = Environment.TickCount;
            Trace.WriteLine(DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture) + " Ticks: " + TimeSpan.FromMilliseconds(milliEnd - milliStart).ToString() + " :End: " + MethodBase.GetCurrentMethod()?.ReflectedType?.Name + "." + MethodBase.GetCurrentMethod()?.Name);
#endif
        }
        #endregion

        #region public void SetFormula(string targetFiled, string formula, string relation) 设置公式
        /// <summary>
        /// 设置公式
        /// </summary>
        /// <param name="targetFiled">目标字段</param>
        /// <param name="formula">公式</param>
        public void SetFormula(string targetFiled, string formula)
        {
            SetFormula(targetFiled, formula, " = ");
        }
        /// <summary>
        /// 设置公式
        /// </summary>
        /// <param name="targetFiled">目标字段</param>
        /// <param name="formula">公式</param>
        /// <param name="relation">关系</param>
        public void SetFormula(string targetFiled, string formula, string relation)
        {
            if (_sqlOperation == DbOperation.Insert)
            {
                _insertField.Append(targetFiled + ", ");
                _insertValue.Append(formula + ", ");
            }
            if (_sqlOperation == DbOperation.Update)
            {
                _updateSql.Append(targetFiled + relation + formula + ", ");
            }
        }
        #endregion

        #region private string GetDbNow()

        private string GetDbNow()
        {
            var sb = PoolUtil.StringBuilder.Get();
            if (_dbHelper != null)
            {
                sb.Append(_dbHelper.GetDbNow());
            }
            else
            {
                sb.Append(DbUtil.GetDbNow(_dbType));
            }
            return sb.Return();
        }

        #endregion

        #region public void SetDBNow(string targetFiled) 设置为当前时间
        /// <summary>
        /// 设置为当前时间
        /// </summary>
        /// <param name="targetFiled">目标字段</param>
        public void SetDbNow(string targetFiled)
        {
            if (_sqlOperation == DbOperation.Insert)
            {
                _insertField.Append(targetFiled + ", ");
                _insertValue.Append(GetDbNow() + ", ");
            }
            if (_sqlOperation == DbOperation.Update)
            {
                _updateSql.Append(targetFiled + " = " + GetDbNow() + ", ");
            }
        }
        #endregion

        #region public void SetNull(string targetFiled) 设置为Null值
        /// <summary>
        /// 设置为Null值
        /// </summary>
        /// <param name="targetFiled">目标字段</param>
        public void SetNull(string targetFiled)
        {
            SetValue(targetFiled, null);
        }
        #endregion

        #region public void SetValue(string targetFiled, object targetValue, string targetFiledName = null) 设置值
        /// <summary>
        /// 设置值
        /// </summary>
        /// <param name="targetFiled">目标字段</param>
        /// <param name="targetValue">值</param>
        /// <param name="targetFiledName">字段名</param>
        public void SetValue(string targetFiled, object targetValue, string targetFiledName = null)
        {
            if (targetFiledName == null)
            {
                targetFiledName = targetFiled;
            }
            switch (_sqlOperation)
            {
                case DbOperation.Update:
                    if (targetValue == null)
                    {
                        _updateSql.Append(targetFiled + " = NULL, ");
                    }
                    else
                    {
                        // 判断数据库连接类型
                        _updateSql.Append(targetFiled + " = " + DbUtil.GetParameter(_dbType, targetFiledName) + ", ");
                        AddParameter(targetFiledName, targetValue);
                        //else
                        //{
                        //    this.UpdateSql.Append(targetFiled + " = '', ");
                        //}
                    }
                    break;
                case DbOperation.Insert:
                    // if (DbHelper.CurrentDbType == CurrentDbType.SqlServer)
                    // else if (DbHelper.CurrentDbType == CurrentDbType.Access)
                    // 自增量，不需要赋值
                    // if (this.Identity && targetFiled == this.PrimaryKey)
                    _insertField.Append(targetFiled + ", ");

                    if (targetValue == null)
                    {
                        _insertValue.Append(" NULL, ");
                    }
                    else
                    {
                        _insertValue.Append(DbUtil.GetParameter(_dbType, targetFiledName) + ", ");
                        AddParameter(targetFiledName, targetValue);
                    }
                    break;
            }
        }
        #endregion

        #region private void AddParameter(string targetFiled, object targetValue) 添加参数
        /// <summary>
        /// 添加参数
        /// </summary>
        /// <param name="targetFiled">目标字段</param>
        /// <param name="targetValue">值</param>
        private void AddParameter(string targetFiled, object targetValue)
        {
            DbParameters.Add(new KeyValuePair<string, object>(targetFiled, targetValue));
        }
        #endregion

        #region public string SetWhere(string whereSql) 设置条件
        /// <summary>
        /// 设置条件
        /// </summary>
        /// <param name="whereSql">目标字段</param>
        /// <returns>条件语句</returns>
        public void SetWhere(string whereSql)
        {
            // 修复 B-5：原实现在 _whereSql 为 null 时先调用 Return() 再重新 Get()，
            // 属于无谓的归还/取用；且 Length==0 时归还后立刻重新取用同一个池内实例，
            // 字段与池会同时持有它。改为：null 才新建，否则原地复用。
            if (_whereSql == null)
            {
                _whereSql = PoolUtil.StringBuilder.Get();
                _whereSql.Append(" WHERE ");
            }
            else if (_whereSql.Length == 0)
            {
                _whereSql.Append(" WHERE ");
            }
            else
            {
                //修复：多次 SetWhere 时用 AND 连接，避免生成无分隔符的无效SQL
                _whereSql.Append(" AND ");
            }

            // 修复 R14-1：仅在 "AND" 后跟空白或 '(' 时视为多余连接词并剥离；
            // 原 StartsWith("AND") 会把 "ANDROID = 1" 截成 "ROID = 1"，静默生成错误 SQL
            var trimmedWhere = whereSql.TrimStart();
            if (trimmedWhere.Length > 3
                && trimmedWhere.StartsWith("AND", StringComparison.OrdinalIgnoreCase)
                && (char.IsWhiteSpace(trimmedWhere[3]) || trimmedWhere[3] == '('))
            {
                _whereSql.Append(trimmedWhere.Substring(3).TrimStart());
            }
            else
            {
                _whereSql.Append(whereSql);
            }
        }
        #endregion

        #region public string SetWhere(string targetFiled, object targetValue, string targetFiledName = null, string relation = " AND ") 设置条件

        /// <summary>
        /// 设置条件
        /// </summary>
        /// <param name="targetFiled">目标字段</param>
        /// <param name="targetValue">值</param>
        /// <param name="targetFiledName"></param>
        /// <param name="relation">条件 AND OR</param>
        /// <returns>条件语句</returns>
        public void SetWhere(string targetFiled, object targetValue, string targetFiledName = null, string relation = " AND ")
        {
            if (targetFiledName.IsNullOrEmpty())
            {
                targetFiledName = targetFiled;
            }
            //whereParameters Troy Cui 12.06.2017
            //fix the issue - The variable name '%.*ls' has already been declared. Variable names must be unique within a query batch or stored procedure. 
            //IdWhere就是Id这个字段的WHERE语句中的参数名
            //NameWhere就是Name这个字段的WHERE语句中的参数名，Troy Cui 2019.07.02补充说明
            var parameterName = targetFiledName + "Where";
            if (DbParameters.Any(t => t.Key.Equals(parameterName, StringComparison.OrdinalIgnoreCase)))
            {
                var index = 1;
                while (DbParameters.Any(t => t.Key.Equals(parameterName + index, StringComparison.OrdinalIgnoreCase)))
                {
                    index++;
                }
                parameterName += index;
            }

            // 修复 B-5：原实现直接访问 _whereSql.Length（未调用 Begin* 时为 null → NullReferenceException），
            // 且 Length==0 时重新 Get() 会把旧实例直接丢弃（泄漏）。
            if (_whereSql == null)
            {
                _whereSql = PoolUtil.StringBuilder.Get();
                _whereSql.Append(" WHERE ");
            }
            else if (_whereSql.Length == 0)
            {
                _whereSql.Append(" WHERE ");
            }
            else
            {
                _whereSql.Append(relation);
            }
            if (targetValue is Array)
            {
                var values = ((Array)targetValue).Cast<object>().Where(t => t != null).Select(t => t.ToString()).ToList();
                if (values.Count > 0)
                {
                    var parameterNames = new List<string>();
                    for (var i = 0; i < values.Count; i++)
                    {
                        var itemParameterName = parameterName + "_" + i;
                        while (DbParameters.Any(t => t.Key.Equals(itemParameterName, StringComparison.OrdinalIgnoreCase)))
                        {
                            itemParameterName = parameterName + "_" + i + "_" + Guid.NewGuid().ToString("N").Substring(0, 4);
                        }
                        parameterNames.Add(DbUtil.GetParameter(_dbType, itemParameterName));
                        AddParameter(itemParameterName, values[i]);
                    }
                    _whereSql.Append(targetFiled + " IN (" + string.Join(",", parameterNames) + ")");
                }
                else
                {
                    _whereSql.Append(targetFiled + " IS NULL ");
                }
                return;
            }
            // NULL值
            if (targetValue == null)
            {
                _whereSql.Append(targetFiled + " IS NULL ");
            }
            // 空值
            else if (targetValue != null && (targetValue is string) && ((string)targetValue).IsNullOrEmpty())
            {
                _whereSql.Append(targetFiled + " = '' ");
            }
            else
            {
                _whereSql.Append(targetFiled + " = " + DbUtil.GetParameter(_dbType, parameterName));
                AddParameter(parameterName, targetValue);
            }
            // return this.WhereSql;
        }
        #endregion

        #region public string SetOrderBy(string orderBy) 设置排序顺序
        /// <summary>
        /// 设置排序顺序
        /// </summary>
        /// <param name="orderBy">排序顺序</param>
        /// <returns>排序</returns>
        public string SetOrderBy(string orderBy)
        {
            if (_orderBy.IsNullOrEmpty())
            {
                _orderBy = " ORDER BY ";
            }
            _orderBy += orderBy;
            return _orderBy;
        }
        #endregion

        #region public string SetOrderByRandom() 随机排序函数

        /// <summary>
        /// 数据库中的随机排序功能实现
        /// </summary>
        /// <returns>随机排序函数</returns>
        public string SetOrderByRandom()
        {
            if (_orderBy.IsNullOrEmpty())
            {
                _orderBy = " ORDER BY ";
            }
            else if (!_orderBy.TrimEnd().EndsWith(",", StringComparison.Ordinal))
            {
                _orderBy += ", ";
            }
            switch (_dbType)
            {
                case CurrentDbType.Oracle:
                    _orderBy += "DBMS_RANDOM.VALUE()";
                    break;
                case CurrentDbType.SqlServer:
                case CurrentDbType.Access:
                    _orderBy += "NEWID()";
                    break;
                case CurrentDbType.MySql:
                    _orderBy += "Rand()";
                    break;
                case CurrentDbType.SQLite:
                case CurrentDbType.PostgreSql:
                    _orderBy += "RANDOM()";
                    break;
            }
            return _orderBy;
        }

        #endregion

        #region public DataTable EndSelect(int commandTimeout = 30) 结束查询
        /// <summary>
        /// 结束查询
        /// </summary>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>影响行数</returns>
        public DataTable EndSelect(int commandTimeout = 30)
        {
            var dt = new DataTable(_tableName);

            // 修复 B-5：只取一次并置空字段，避免归还后字段仍指向池内实例。
            var whereSql = TakeAndReturn(ref _whereSql);

            if (_topN != null)
            {
                switch (_dbType)
                {
                    case CurrentDbType.Oracle:
                        CommandText = "SELECT * FROM (SELECT * FROM " + _tableName + whereSql + _orderBy + ") WHERE ROWNUM <= " + _topN;
                        break;
                    case CurrentDbType.SqlServer:
                    case CurrentDbType.Access:
                    // 修复 B-13：Sybase ASE 走 T-SQL 语法，与 SqlServer 一致
                    case CurrentDbType.Ase:
                        CommandText = "SELECT TOP " + _topN + " * FROM " + _tableName + whereSql + _orderBy;
                        break;
                    case CurrentDbType.MySql:
                    case CurrentDbType.SQLite:
                        CommandText = "SELECT * FROM " + _tableName + whereSql + _orderBy + " LIMIT 0 , " + _topN;
                        break;
                    case CurrentDbType.PostgreSql:
                        CommandText = "SELECT * FROM " + _tableName + whereSql + _orderBy + " LIMIT " + _topN;
                        break;
                    // 修复 B-13：DB2 用标准 FETCH FIRST，且必须放在 ORDER BY 之后
                    case CurrentDbType.Db2:
                        CommandText = "SELECT * FROM " + _tableName + whereSql + _orderBy + " FETCH FIRST " + _topN + " ROWS ONLY";
                        break;
                    // 修复 B-13：兜底分支。原实现缺 Db2/Ase 时 CommandText 保持 Prepare 留下的空串，
                    // 会把空 SQL 丢给数据库执行；这里退化为「不加行数限制」，与 DbUtil.GetDataTable 的既有行为一致。
                    default:
                        CommandText = "SELECT * FROM " + _tableName + whereSql + _orderBy;
                        break;
                }
            }
            else
            {
                CommandText = "SELECT * FROM " + _tableName + whereSql + _orderBy;
            }

            // 修复 B-5：本路径用不到的池化 StringBuilder 也要归还，否则每次查询泄漏 3 个。
            ReturnUnused(ref _insertValue);
            ReturnUnused(ref _insertField);
            ReturnUnused(ref _updateSql);

            // 参数进行规范化
            var dbParameters = new List<IDbDataParameter>();
            foreach (var parameter in DbParameters)
            {
                dbParameters.Add(_dbHelper.MakeParameter(parameter.Key, parameter.Value));
            }
            // 接收返回值：Fill 失败返回 null 时透传 null，不再返回空表掩盖异常
            dt = _dbHelper.Fill(dt, CommandText, dbParameters.ToArray(), commandTimeout: commandTimeout);
            // 清除查询参数
            DbParameters.Clear();
            return dt;
        }
        #endregion

        #region public int EndInsert(int commandTimeout = 30) 结束插入
        /// <summary>
        /// 结束插入
        /// </summary>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>影响行数</returns>
        public int EndInsert(int commandTimeout = 30)
        {
            return Execute(commandTimeout: commandTimeout);
        }
        #endregion

        #region public int EndReplace(int commandTimeout = 30) 结束插入
        /// <summary>
        /// 结束插入
        /// </summary>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>影响行数</returns>
        public int EndReplace(int commandTimeout = 30)
        {
            return Execute(commandTimeout: commandTimeout);
        }
        #endregion

        #region public int EndUpdate(int commandTimeout = 30) 结束更新
        /// <summary>
        /// 结束更新
        /// </summary>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>影响行数</returns>
        public int EndUpdate(int commandTimeout = 30)
        {
            return Execute(commandTimeout: commandTimeout);
        }
        #endregion

        #region public int EndDelete(int commandTimeout = 30) 结束删除
        /// <summary>
        /// 结束删除
        /// </summary>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>影响行数</returns>
        public int EndDelete(int commandTimeout = 30)
        {
            return Execute(commandTimeout: commandTimeout);
        }
        #endregion

        static readonly Regex RegSeq = new(@"\b(\w+)\.NEXTVAL\b", RegexOptions.IgnoreCase | RegexOptions.Compiled, TimeSpan.FromSeconds(1));

        #region public string PrepareCommand() 准备生成sql语句

        /// <summary>
        /// 准备生成sql语句
        /// </summary>
        public string PrepareCommand(out string identitySql)
        {
            identitySql = string.Empty;
            if (_sqlOperation == DbOperation.Insert || _sqlOperation == DbOperation.ReplaceInto)
            {
                var sbField = PoolUtil.StringBuilder.Get();
                //修复：未调用 SetValue 时避免 Substring(0, -2) 越界
                //字段可能已为 null（同一 builder 重复调用 End*），按空处理，保持原有宽容行为
                if (_insertField != null && _insertField.Length >= 2)
                {
                    sbField.Append(_insertField.ToString().Substring(0, _insertField.Length - 2));
                }
                //归还（置空字段，避免归还后仍被引用）
                ReturnUnused(ref _insertField);
                var sbValue = PoolUtil.StringBuilder.Get();
                if (_insertValue != null && _insertValue.Length >= 2)
                {
                    sbValue.Append(_insertValue.ToString().Substring(0, _insertValue.Length - 2));
                }
                //归还（置空字段，避免归还后仍被引用）
                ReturnUnused(ref _insertValue);
                if (_sqlOperation == DbOperation.ReplaceInto)
                {
                    CommandText = "REPLACE INTO " + _tableName + " (" + sbField.Return() + ") VALUES (" + sbValue.Return() + ") ";
                }
                else
                {
                    CommandText = "INSERT INTO " + _tableName + " (" + sbField.Return() + ") VALUES (" + sbValue.Return() + ") ";
                }
                // 采用了自增量的方式
                if (Identity)
                {
                    switch (_dbType)
                    {
                        case CurrentDbType.SqlServer:
                            // 需要返回主键
                            if (ReturnId)
                            {
                                CommandText += "; SELECT SCOPE_IDENTITY();";
                            }
                            break;
                        case CurrentDbType.Access:
                            // 需要返回主键
                            if (ReturnId)
                            {
                                CommandText += "; SELECT @@identity AS ID FROM " + _tableName + ";";
                            }
                            break;
                        // Mysql 返回自增主键 胡流东
                        case CurrentDbType.MySql:
                            if (ReturnId)
                            {
                                CommandText += "; SELECT LAST_INSERT_ID();";
                            }
                            break;
                        // SQLite 返回自增主键 Troy.Cui 崔文远 2022-06-06
                        case CurrentDbType.SQLite:
                            if (ReturnId)
                            {
                                CommandText += "; SELECT last_insert_rowid() newid;";
                            }
                            break;
                        // Oracle 返回自增主键 Troy.Cui 崔文远 2022-06-06
                        case CurrentDbType.Oracle:
                            // 有两种方式
                            // 1、在写入新数据前，先用NEXTVAL获取序列，赋值给主键ID，就是PreIdentity为True
                            // 2、在INSERT语句中给ID赋值NEXTVAL序列，利用此处的动态处理获取CURRVAL
                            if (ReturnId && !PreIdentity)
                            {
                                var m = RegSeq.Match(CommandText);
                                if (m != null && m.Success && m.Groups != null && m.Groups.Count > 0)
                                {
                                    // Oracle的最大Sequence长度为30位
                                    //var sequenceName = (_tableName.ToUpper() + "_SEQ").Cut(30);
                                    var sequenceName = m.Groups[1].Value.Cut(30);
                                    // 以BEGIN开始，以END;结尾(END后的分号不能省!)，中间的每个sql语句需要以分号;结尾
                                    //以下代码不好用！！！
                                    //var sb = PoolUtil.StringBuilder.Get();
                                    //sb.AppendLine("BEGIN");
                                    //if (!CommandText.IsNullOrEmpty())
                                    //{
                                    //    sb.AppendLine(CommandText.TrimEnd(";") + ";");
                                    //    sb.AppendLine($"SELECT {sequenceName}.CURRVAL FROM DUAL;");
                                    //    sb.AppendLine("END;");
                                    //}
                                    //CommandText = sb.Return();
                                    // 用这种方式会存在并发获取到的序号不准确的问题
                                    identitySql = $"SELECT {sequenceName}.CURRVAL FROM DUAL";
                                }
                            }
                            break;
                    }
                }
            }
            else if (_sqlOperation == DbOperation.Update)
            {
                var sbUpdate = PoolUtil.StringBuilder.Get();
                //修复：未调用 SetValue 时避免 Substring(0, -2) 越界
                //字段可能已为 null（同一 builder 重复调用 End*），按空处理，保持原有宽容行为
                if (_updateSql != null && _updateSql.Length >= 2)
                {
                    sbUpdate.Append(_updateSql.ToString().Substring(0, _updateSql.Length - 2));
                }
                ReturnUnused(ref _updateSql);
                var updateSql = sbUpdate.Return();
                CommandText = "UPDATE " + _tableName + " SET " + updateSql + TakeAndReturn(ref _whereSql);
            }
            else if (_sqlOperation == DbOperation.Delete)
            {
                CommandText = "DELETE FROM " + _tableName + TakeAndReturn(ref _whereSql);
            }
            else if (_sqlOperation == DbOperation.Select)
            {
                CommandText = "SELECT * FROM " + _tableName + TakeAndReturn(ref _whereSql);
            }

            // 修复 B-5：统一归还本条路径没有用到的池化 StringBuilder，避免每次构建 SQL 泄漏 2~3 个实例。
            // 已经通过 TakeAndReturn / ReturnUnused 置空的字段这里是 no-op，不会重复归还。
            ReturnUnused(ref _insertValue);
            ReturnUnused(ref _insertField);
            ReturnUnused(ref _updateSql);
            ReturnUnused(ref _whereSql);

            return CommandText;
        }

        #endregion

        #region private int Execute(int commandTimeout) 执行语句
        /// <summary>
        /// 执行语句
        /// </summary>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>影响行数</returns>
        private int Execute(int commandTimeout)
        {
            // 处理返回值
            var result = 0;

            // 准备生成sql语句
            PrepareCommand(out var identitySql);

            // 参数进行规范化
            var dbParameters = new List<IDbDataParameter>();
            foreach (var parameter in DbParameters)
            {
                dbParameters.Add(_dbHelper.MakeParameter(parameter.Key, parameter.Value));
            }

            if (Identity && _sqlOperation == DbOperation.Insert && (_dbHelper.CurrentDbType == CurrentDbType.SqlServer || _dbHelper.CurrentDbType == CurrentDbType.Access || _dbHelper.CurrentDbType == CurrentDbType.MySql || _dbHelper.CurrentDbType == CurrentDbType.SQLite || _dbHelper.CurrentDbType == CurrentDbType.Oracle))
            {
                // 读取返回值
                if (ReturnId)
                {
                    if (_dbHelper.CurrentDbType == CurrentDbType.Oracle)
                    {
                        //修复：在同一会话中执行 INSERT 与 CURRVAL，
                        //避免 ExecuteNonQuery 关闭连接后重新打开新会话导致 ORA-08002: CURRVAL is not yet defined
                        var originalMustCloseConnection = _dbHelper.MustCloseConnection;
                        try
                        {
                            _dbHelper.MustCloseConnection = false;
                            // 执行语句
                            result = _dbHelper.ExecuteNonQuery(CommandText, dbParameters.ToArray(), commandTimeout: commandTimeout);
                            if (result > 0 && !identitySql.IsNullOrEmpty() && !PreIdentity && ReturnId)
                            {
                                // 获取当前序列主键
                                var obj = _dbHelper.ExecuteScalar(identitySql, commandTimeout: commandTimeout);
                                result = obj.ToInt();
                            }
                        }
                        finally
                        {
                            _dbHelper.MustCloseConnection = originalMustCloseConnection;
                            if (originalMustCloseConnection)
                            {
                                _dbHelper.Close();
                            }
                        }
                    }
                    else
                    {
                        var obj = _dbHelper.ExecuteScalar(CommandText, dbParameters.ToArray(), commandTimeout: commandTimeout);
                        result = obj.ToInt();
                    }
                }
                else
                {
                    // 执行语句
                    result = _dbHelper.ExecuteNonQuery(CommandText, dbParameters.ToArray(), commandTimeout: commandTimeout);
                }
            }
            else
            {
                // 执行语句
                result = _dbHelper.ExecuteNonQuery(CommandText, dbParameters.ToArray(), commandTimeout: commandTimeout);
            }

            if (!_dbHelper.MustCloseConnection)
            {

            }
            // 清除查询参数
            DbParameters.Clear();
            return result;
        }
        #endregion
    }
}
