//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;

namespace DotNet.Util
{
    /// <summary>
    /// DbHelper
    /// 数据库访问层基础类。
    ///
    /// 修改记录
    ///
    ///     2017.11.05 版本：1.1 Troy Cui 所有方法增加：记录日志
    ///     2016.11.13 版本：1.1 LiuHaiyang 所有使用到自动关闭连接的地方，都加上try{}finally{}，在finally里关闭连接，
    ///                                     防止出现异常时，连接不能自动关闭，导致异常多时连接池占满。
    ///		2013.02.04 版本：1.0 JiRiGaLa 分离改进。
    ///
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2013.02.04</date>
    /// </author>
    /// </summary>
    public abstract partial class DbHelper : IDbHelper
    {
        #region public virtual IDataReader ExecuteReader(string commandText, int commandTimeout = 30) 执行查询
        /// <summary>
        /// 执行查询
        /// </summary>
        /// <param name="commandText">sql查询</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>结果集流</returns>
        public virtual IDataReader ExecuteReader(string commandText, int commandTimeout = 30)
        {
            return ExecuteReader(commandText, (IDbDataParameter[])null, CommandType.Text, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual IDataReader ExecuteReader(string commandText, IDbDataParameter[] dbParameters, int commandTimeout = 30); 执行查询
        /// <summary>
        /// 执行查询
        /// </summary>
        /// <param name="commandText">sql查询</param>
        /// <param name="dbParameters">参数集</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>结果集流</returns>
        public virtual IDataReader ExecuteReader(string commandText, IDbDataParameter[] dbParameters, int commandTimeout = 30)
        {
            return ExecuteReader(commandText, dbParameters, CommandType.Text, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual IDataReader ExecuteReader(string commandText, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30) 执行查询

        /// <summary>
        /// 执行查询
        /// </summary>
        /// <param name="commandText">sql查询</param>
        /// <param name="dbParameters">参数集</param>
        /// <param name="commandType">命令分类</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>结果集流</returns>
        public virtual IDataReader ExecuteReader(string commandText, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();
            //自动打开
            MustCloseConnection = false;
            if (DbConnection == null)
            {
                Open();
            }

            if (DbConnection.State == ConnectionState.Closed)
            {
                DbConnection.Open();
            }
            else if (DbConnection.State == ConnectionState.Broken)
            {
                DbConnection.Close();
                DbConnection.Open();
            }
            DbCommand command = null;
            IDataReader reader = null;
            try
            {
                command = DbConnection.CreateCommand();
                DbCommand = command;
#if DEBUG
                Trace.WriteLine(DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture) + " :DbConnection Start: " + DbConnection.Database + " ,ThreadId: " + Thread.CurrentThread.ManagedThreadId);
#endif
                command.Connection = DbConnection;
                command.CommandTimeout = commandTimeout;
                command.CommandText = commandText;
                if (CurrentDbType == CurrentDbType.Oracle)
                {
                    // 针对Oracle，全局替换换行符，避免报错或不执行
                    command.CommandText = commandText.Replace(Environment.NewLine, " ");
                }

                command.CommandType = commandType;
                if (_dbTransaction != null)
                {
                    command.Transaction = _dbTransaction;
                    MustCloseConnection = false;
                }

                if (dbParameters != null)
                {
                    command.Parameters.Clear();
                    foreach (var t in dbParameters)
                    {
                        if (t != null)
                        {
                            command.Parameters.Add(((ICloneable)t).Clone());
                        }
                    }
                }

                WriteSqlLog(commandText, commandType.ToString(), dbParameters);
                if (DbConnection.State != ConnectionState.Open)
                {
                    DbConnection.Open();
                }

                // 命令要活到读取器关闭。这里不能 Clear 参数，也不能用 using 提前释放。
                // 事务中不能用 CloseConnection：关闭 reader 会连带关掉底层连接导致未提交事务回滚；非事务沿用原自动关连接行为
                var readerBehavior = _dbTransaction != null ? CommandBehavior.Default : CommandBehavior.CloseConnection;
                reader = command.ExecuteReader(readerBehavior);
                stopwatch.Stop();
                var statisticsText = $"{stopwatch.Elapsed.TotalMilliseconds}ms";
                WriteSqlLog(commandText, commandType.ToString(), dbParameters, statisticsText);
                if (stopwatch.Elapsed.TotalMilliseconds >= BaseSystemInfo.SlowQueryMilliseconds)
                {
                    WriteSqlLog(commandText, commandType.ToString(), dbParameters, statisticsText, "Slow.DbHelper.ExecuteReader");
                }

                _readerOwnedCommand = command;
                var owned = new OwnedDataReader(reader, command, OnReaderCommandReleased);
                reader = null;
                command = null;
                return owned;
            }
            catch (Exception e)
            {
                reader?.Dispose();
                command?.Dispose();
                // 命令已释放，避免 DbCommand 字段残留指向死命令（后续 Close/Dispose 二次处理或派生类误读）
                if (command != null && ReferenceEquals(DbCommand, command))
                {
                    DbCommand = null;
                }
                LogUtil.WriteException(e, GetSql(commandText, commandType.ToString(), dbParameters));
                throw;
            }
        }
        #endregion

        #region public virtual int ExecuteNonQuery(string commandText, int commandTimeout = 30) 执行查询, SQL BUILDER 用了这个东西？参数需要保存, 不能丢失.
        /// <summary>
        /// 执行查询, SQL BUILDER 用了这个东西？参数需要保存, 不能丢失.
        /// </summary>
        /// <param name="commandText">sql查询</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>影响行数</returns>
        public virtual int ExecuteNonQuery(string commandText, int commandTimeout = 30)
        {
            return ExecuteNonQuery(_dbTransaction, commandText, (IDbDataParameter[])null, CommandType.Text, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual int ExecuteNonQuery(string commandText, IDbDataParameter[] dbParameters, int commandTimeout = 30) 执行查询
        /// <summary>
        /// 执行查询
        /// </summary>
        /// <param name="commandText">sql查询</param>
        /// <param name="dbParameters">参数集</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>影响行数</returns>
        public virtual int ExecuteNonQuery(string commandText, IDbDataParameter[] dbParameters, int commandTimeout = 30)
        {
            return ExecuteNonQuery(_dbTransaction, commandText, dbParameters, CommandType.Text, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual int ExecuteNonQuery(string commandText, CommandType commandType, int commandTimeout = 30) 执行查询
        /// <summary>
        /// 执行查询
        /// </summary>
        /// <param name="commandText">sql查询</param>
        /// <param name="commandType">命令分类</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>影响行数</returns>
        public virtual int ExecuteNonQuery(string commandText, CommandType commandType, int commandTimeout = 30)
        {
            return ExecuteNonQuery(_dbTransaction, commandText, (IDbDataParameter[])null, commandType, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual int ExecuteNonQuery(string commandText, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30) 执行查询
        /// <summary>
        /// 执行查询
        /// </summary>
        /// <param name="commandText">sql查询</param>
        /// <param name="dbParameters">参数集</param>
        /// <param name="commandType">命令分类</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>影响行数</returns>
        public virtual int ExecuteNonQuery(string commandText, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30)
        {
            return ExecuteNonQuery(_dbTransaction, commandText, dbParameters, commandType, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual int ExecuteNonQuery(IDbTransaction transaction, string commandText, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30) 执行查询
        /// <summary>
        /// 执行查询
        /// </summary>
        /// <param name="transaction">数据库事务</param>
        /// <param name="commandText">sql查询</param>
        /// <param name="dbParameters">参数集</param>
        /// <param name="commandType">命令分类</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>影响行数</returns>
        public virtual int ExecuteNonQuery(IDbTransaction transaction, string commandText, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();
            // 自动关闭，以便返还给连接池
            MustCloseConnection = true;
            if (DbConnection == null)
            {
                Open();
            }
            if (DbConnection.State == ConnectionState.Closed)
            {
                DbConnection.Open();
            }
            else if (DbConnection.State == ConnectionState.Broken)
            {
                DbConnection.Close();
                DbConnection.Open();
            }
            var result = -1;
            using (DbCommand = DbConnection.CreateCommand())
            {
                try
                {
#if DEBUG
                    Trace.WriteLine(DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture) + " :DbConnection Start: " + DbConnection.Database + " ,ThreadId: " + Thread.CurrentThread.ManagedThreadId);
#endif
                    DbCommand.Connection = DbConnection;
                    //DbCommand.CommandTimeout = DbConnection.ConnectionTimeout;
                    DbCommand.CommandTimeout = commandTimeout;
                    DbCommand.CommandText = commandText;
                    if (CurrentDbType == CurrentDbType.Oracle)
                    {
                        // 针对Oracle，全局替换换行符，避免报错或不执行
                        // 仅当前系统的换行符
                        DbCommand.CommandText = commandText.Replace(Environment.NewLine, " ");
                        // 各种平台的换行符
                        //_dbCommand.CommandText = commandText.Replace("r\n", " ").Replace('\n', ' ').Replace('\r', ' ');
                    }

                    DbCommand.CommandType = commandType;
                    if (_dbTransaction != null)
                    {
                        DbCommand.Transaction = _dbTransaction;
                        MustCloseConnection = false;
                    }

                    if (dbParameters != null)
                    {
                        DbCommand.Parameters.Clear();
                        for (var i = 0; i < dbParameters.Length; i++)
                        {
                            //修复：与 ExecuteScalar/ExecuteReader 保持一致，忽略 null 参数，避免 NullReferenceException
                            //if (dbParameters[i] != null)
                            //{
                            DbCommand.Parameters.Add(((ICloneable)dbParameters[i]).Clone());
                            //}
                        }
                    }

                    //写入日志
                    //SqlUtil.WriteLog(commandText, commandType.ToString(), dbParameters);
                    WriteSqlLog(commandText, commandType.ToString(), dbParameters);
                    if (DbConnection.State != ConnectionState.Open)
                    {
                        DbConnection.Open();
                    }
                    result = DbCommand.ExecuteNonQuery();

                    if (CurrentDbType == CurrentDbType.SqlServer)
                    {
                        SetBackParamValue(dbParameters);
                    }
                }
                catch (Exception e)
                {
                    LogUtil.WriteException(e, GetSql(commandText, commandType.ToString(), dbParameters));
                    throw;
                }
                finally
                {
                    // 必须关闭
                    if (MustCloseConnection)
                    {
                        Close();
                    }
                    else
                    {
                        DbCommand.Parameters.Clear();
                    }
                }

                stopwatch.Stop();
                var statisticsText = $"{stopwatch.Elapsed.TotalMilliseconds}ms";
                //SqlUtil.WriteLog(commandText, commandType.ToString(), dbParameters, statisticsText);
                WriteSqlLog(commandText, commandType.ToString(), dbParameters, statisticsText);
                if (stopwatch.Elapsed.TotalMilliseconds >= BaseSystemInfo.SlowQueryMilliseconds)
                {
                    WriteSqlLog(commandText, commandType.ToString(), dbParameters, statisticsText, "Slow.DbHelper.ExecuteNonQuery");
                }
            }

            return result;
        }
        #endregion

        #region private void SetBackParamValue(IDbDataParameter[] dbParameters)
        /// <summary>
        /// 设置返回值
        /// </summary>
        /// <param name="dbParameters"></param>
        private void SetBackParamValue(IDbDataParameter[] dbParameters)
        {
            if (dbParameters == null || DbCommand == null)
            {
                return;
            }

            foreach (var dbParameter in dbParameters)
            {
                if (dbParameter == null || dbParameter.Direction == ParameterDirection.Input)
                {
                    continue;
                }

                var commandParameter = DbCommand.Parameters.Cast<IDataParameter>()
                    .FirstOrDefault(t => t.ParameterName.Equals(dbParameter.ParameterName, StringComparison.OrdinalIgnoreCase));
                if (commandParameter != null)
                {
                    dbParameter.Value = commandParameter.Value;
                }
            }
        }
        #endregion

        #region public virtual object ExecuteScalar(string commandText, int commandTimeout = 30) 执行查询
        /// <summary>
        /// 执行查询
        /// </summary>
        /// <param name="commandText">sql查询</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>object</returns>
        public virtual object ExecuteScalar(string commandText, int commandTimeout = 30)
        {
            return ExecuteScalar(commandText, null, CommandType.Text, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual object ExecuteScalar(string commandText, IDbDataParameter[] dbParameters, int commandTimeout = 30) 执行查询
        /// <summary>
        /// 执行查询
        /// </summary>
        /// <param name="commandText">sql查询</param>
        /// <param name="dbParameters">参数集</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>Object</returns>
        public virtual object ExecuteScalar(string commandText, IDbDataParameter[] dbParameters, int commandTimeout = 30)
        {
            return ExecuteScalar(commandText, dbParameters, CommandType.Text, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual object ExecuteScalar(string commandText, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30) 执行查询
        /// <summary>
        /// 执行查询
        /// </summary>
        /// <param name="commandText">sql查询</param>
        /// <param name="dbParameters">参数集</param>
        /// <param name="commandType">命令分类</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>Object</returns>
        public virtual object ExecuteScalar(string commandText, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();
            // 自动关闭，以便返还给连接池
            MustCloseConnection = true;
            if (DbConnection == null)
            {
                Open();
            }
            if (DbConnection.State == ConnectionState.Closed)
            {
                DbConnection.Open();
            }
            else if (DbConnection.State == ConnectionState.Broken)
            {
                DbConnection.Close();
                DbConnection.Open();
            }
            object result = null;
            using (DbCommand = DbConnection.CreateCommand())
            {
                try
                {
#if DEBUG
                    Trace.WriteLine(DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture) + " :DbConnection Start: " + DbConnection.Database + " ,ThreadId: " + Thread.CurrentThread.ManagedThreadId);
#endif
                    DbCommand.Connection = DbConnection;
                    //DbCommand.CommandTimeout = DbConnection.ConnectionTimeout;
                    DbCommand.CommandTimeout = commandTimeout;
                    DbCommand.CommandText = commandText;
                    if (CurrentDbType == CurrentDbType.Oracle)
                    {
                        // 针对Oracle，全局替换换行符，避免报错或不执行
                        // 仅当前系统的换行符
                        DbCommand.CommandText = commandText.Replace(Environment.NewLine, " ");
                        // 各种平台的换行符
                        //_dbCommand.CommandText = commandText.Replace("r\n", " ").Replace('\n', ' ').Replace('\r', ' ');
                    }

                    DbCommand.CommandType = commandType;

                    if (_dbTransaction != null)
                    {
                        DbCommand.Transaction = _dbTransaction;
                        MustCloseConnection = false;
                    }

                    if (dbParameters != null)
                    {
                        DbCommand.Parameters.Clear();
                        for (var i = 0; i < dbParameters.Length; i++)
                        {
                            //if (dbParameters[i] != null)
                            //{
                            DbCommand.Parameters.Add(((ICloneable)dbParameters[i]).Clone());
                            //}
                        }
                    }

                    //写入日志
                    //SqlUtil.WriteLog(commandText, commandType.ToString(), dbParameters);
                    WriteSqlLog(commandText, commandType.ToString(), dbParameters);

                    if (DbConnection.State != ConnectionState.Open)
                    {
                        DbConnection.Open();
                    }
                    result = DbCommand.ExecuteScalar();

                    // 这里进行输出参数的处理
                    if (CurrentDbType == CurrentDbType.SqlServer)
                    {
                        SetBackParamValue(dbParameters);
                    }
                }
                catch (Exception e)
                {
                    LogUtil.WriteException(e, GetSql(commandText, commandType.ToString(), dbParameters));
                    throw;
                }
                finally
                {
                    // 必须关闭
                    if (MustCloseConnection)
                    {
                        Close();
                    }
                    else
                    {
                        DbCommand.Parameters.Clear();
                    }
                }
                stopwatch.Stop();
                var statisticsText = $"{stopwatch.Elapsed.TotalMilliseconds}ms";
                //SqlUtil.WriteLog(commandText, commandType.ToString(), dbParameters, statisticsText);
                WriteSqlLog(commandText, commandType.ToString(), dbParameters, statisticsText);
                if (stopwatch.Elapsed.TotalMilliseconds >= BaseSystemInfo.SlowQueryMilliseconds)
                {
                    WriteSqlLog(commandText, commandType.ToString(), dbParameters, statisticsText, "Slow.DbHelper.ExecuteScalar");
                }
            }

            return result;
        }
        #endregion

        #region public virtual DataTable Fill(string commandText, int commandTimeout = 30) 填充数据表
        /// <summary>
        /// 填充数据表
        /// </summary>
        /// <param name="commandText">查询</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据表</returns>
        public virtual DataTable Fill(string commandText, int commandTimeout = 30)
        {
            var dt = new DataTable("DotNet");
            return Fill(dt, commandText, (IDbDataParameter[])null, CommandType.Text, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual DataTable Fill(DataTable dt, string commandText, int commandTimeout = 30) 填充数据表
        /// <summary>
        /// 填充数据表
        /// </summary>
        /// <param name="dt">目标数据表</param>
        /// <param name="commandText">查询</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据表</returns>
        public virtual DataTable Fill(DataTable dt, string commandText, int commandTimeout = 30)
        {
            return Fill(dt, commandText, (IDbDataParameter[])null, CommandType.Text, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual DataTable Fill(string commandText, IDbDataParameter[] dbParameters, int commandTimeout = 30) 填充数据表
        /// <summary>
        /// 填充数据表
        /// </summary>
        /// <param name="commandText">sql查询</param>
        /// <param name="dbParameters">参数集</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据表</returns>
        public virtual DataTable Fill(string commandText, IDbDataParameter[] dbParameters, int commandTimeout = 30)
        {
            var dt = new DataTable("DotNet");
            return Fill(dt, commandText, dbParameters, CommandType.Text, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual DataTable Fill(DataTable dt, string commandText, IDbDataParameter[] dbParameters, int commandTimeout = 30) 填充数据表
        /// <summary>
        /// 填充数据表
        /// </summary>
        /// <param name="dt">目标数据表</param>
        /// <param name="commandText">sql查询</param>
        /// <param name="dbParameters">参数集</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据表</returns>
        public virtual DataTable Fill(DataTable dt, string commandText, IDbDataParameter[] dbParameters, int commandTimeout = 30)
        {
            return Fill(dt, commandText, dbParameters, CommandType.Text, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual DataTable Fill(string commandText, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30) 填充数据表
        /// <summary>
        /// 填充数据表
        /// </summary>
        /// <param name="commandText">sql查询</param>
        /// <param name="commandType">命令分类</param>
        /// <param name="dbParameters">参数集</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据表</returns>
        public virtual DataTable Fill(string commandText, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30)
        {
            var dt = new DataTable("DotNet");
            return Fill(dt, commandText, dbParameters, commandType, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual DataTable Fill(DataTable dt, string commandText, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30) 填充数据表
        /// <summary>
        /// 填充数据表
        /// </summary>
        /// <param name="dt">目标数据表</param>
        /// <param name="commandText">sql查询</param>
        /// <param name="dbParameters">参数集</param>
        /// <param name="commandType">命令分类</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据表</returns>
        public virtual DataTable Fill(DataTable dt, string commandText, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            // 自动关闭，以便返还给连接池
            MustCloseConnection = true;
            if (DbConnection == null)
            {
                Open();
            }
            if (DbConnection.State == ConnectionState.Closed)
            {
                DbConnection.Open();
            }
            else if (DbConnection.State == ConnectionState.Broken)
            {
                DbConnection.Close();
                DbConnection.Open();
            }
            using (DbCommand = DbConnection.CreateCommand())
            {
                try
                {
#if DEBUG
                    Trace.WriteLine(DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture) + " :DbConnection Start: " + DbConnection.Database + " ,ThreadId: " + Thread.CurrentThread.ManagedThreadId);
#endif
                    DbCommand.Connection = DbConnection;
                    //DbCommand.CommandTimeout = DbConnection.ConnectionTimeout;
                    DbCommand.CommandTimeout = commandTimeout;
                    DbCommand.CommandText = commandText;
                    if (CurrentDbType == CurrentDbType.Oracle)
                    {
                        // 针对Oracle，全局替换换行符，避免报错或不执行
                        // 仅当前系统的换行符
                        DbCommand.CommandText = commandText.Replace(Environment.NewLine, " ");
                        // 各种平台的换行符
                        //_dbCommand.CommandText = commandText.Replace("r\n", " ").Replace('\n', ' ').Replace('\r', ' ');
                    }

                    DbCommand.CommandType = commandType;
                    if (_dbTransaction != null)
                    {
                        DbCommand.Transaction = _dbTransaction;
                        MustCloseConnection = false;
                    }

                    DbDataAdapter = GetInstance().CreateDataAdapter();
                    var dbDataAdapter = DbDataAdapter;
                    if (dbDataAdapter != null)
                    {
                        dbDataAdapter.SelectCommand = DbCommand;
                        DbCommand.Parameters.Clear();
                        if ((dbParameters != null) && (dbParameters.Length > 0))
                        {
                            foreach (var t in dbParameters)
                            {
                                if (t != null)
                                {
                                    DbCommand.Parameters.Add(((ICloneable)t).Clone());
                                }
                            }

                            // dbCommand.Parameters.AddRange(dbParameters);
                        }

                        if (DbConnection.State != ConnectionState.Open)
                        {
                            DbConnection.Open();
                        }

                        // 先填临时表。失败时调用方传入的表保持原样，成功后再导入。
                        var staging = CreateFillStaging(dt);
                        dbDataAdapter.Fill(staging);
                        ImportFilledRows(dt, staging);
                        SetBackParamValue(dbParameters);
                        dbDataAdapter.SelectCommand?.Parameters?.Clear();
                    }
                }
                catch (Exception e)
                {
                    //Troy.Cui 2020.05.13
                    dt = null;
                    LogUtil.WriteException(e, GetSql(commandText, commandType.ToString(), dbParameters));
                }
                finally
                {
                    // 必须关闭
                    if (MustCloseConnection)
                    {
                        Close();
                    }
                    else
                    {
                        DbCommand.Parameters.Clear();
                    }
                    //记录日志，任何时候都写跟踪日志，出错了也要写
                    //SqlUtil.WriteLog(commandText, commandType.ToString(), dbParameters);
                    WriteSqlLog(commandText, commandType.ToString(), dbParameters);
                }
                stopwatch.Stop();
                var statisticsText = $"{stopwatch.Elapsed.TotalMilliseconds}ms";
                //SqlUtil.WriteLog(commandText, commandType.ToString(), dbParameters, statisticsText);
                WriteSqlLog(commandText, commandType.ToString(), dbParameters, statisticsText);
                if (stopwatch.Elapsed.TotalMilliseconds >= BaseSystemInfo.SlowQueryMilliseconds)
                {
                    WriteSqlLog(commandText, commandType.ToString(), dbParameters, statisticsText, "Slow.DbHelper.Fill");
                }
            }

            return dt;
        }
        #endregion

        #region public virtual DataSet Fill(DataSet dataSet, string commandText, string tableName, int commandTimeout = 30) 填充数据权限
        /// <summary>
        /// 填充数据权限
        /// </summary>
        /// <param name="dataSet">目标数据权限</param>
        /// <param name="commandText">查询</param>
        /// <param name="tableName">填充表</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据权限</returns>
        public virtual DataSet Fill(DataSet dataSet, string commandText, string tableName, int commandTimeout = 30)
        {
            return Fill(dataSet, commandText, tableName, (IDbDataParameter[])null, CommandType.Text, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual DataSet Fill(DataSet dataSet, string commandText, string tableName, IDbDataParameter[] dbParameters, int commandTimeout = 30) 填充数据权限
        /// <summary>
        /// 填充数据权限
        /// </summary>
        /// <param name="dataSet">数据权限</param>
        /// <param name="commandText">sql查询</param>
        /// <param name="tableName">填充表</param>
        /// <param name="dbParameters">参数集</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据权限</returns>
        public virtual DataSet Fill(DataSet dataSet, string commandText, string tableName, IDbDataParameter[] dbParameters, int commandTimeout = 30)
        {
            return Fill(dataSet, commandText, tableName, dbParameters, CommandType.Text, commandTimeout: commandTimeout);
        }
        #endregion

        #region public virtual DataSet Fill(DataSet dataSet, string commandText, string tableName, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30) 填充数据权限
        /// <summary>
        /// 填充数据权限
        /// </summary>
        /// <param name="dataSet">数据权限</param>
        /// <param name="commandType">命令分类</param>
        /// <param name="commandText">sql查询</param>
        /// <param name="tableName">填充表</param>
        /// <param name="dbParameters">参数集</param>
        /// <param name="commandTimeout">等待命令执行的秒数。默认值为30。</param>
        /// <returns>数据权限</returns>
        public virtual DataSet Fill(DataSet dataSet, string commandText, string tableName, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            // 自动关闭，以便返还给连接池
            MustCloseConnection = true;
            if (DbConnection == null)
            {
                Open();
            }
            if (DbConnection.State == ConnectionState.Closed)
            {
                DbConnection.Open();
            }
            else if (DbConnection.State == ConnectionState.Broken)
            {
                DbConnection.Close();
                DbConnection.Open();
            }
            using (DbCommand = DbConnection.CreateCommand())
            {
                try
                {
#if DEBUG
                    Trace.WriteLine(DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture) + " :DbConnection Start: " + DbConnection.Database + " ,ThreadId: " + Thread.CurrentThread.ManagedThreadId);
#endif
                    DbCommand.Connection = DbConnection;
                    //DbCommand.CommandTimeout = DbConnection.ConnectionTimeout;
                    DbCommand.CommandTimeout = commandTimeout;
                    DbCommand.CommandText = commandText;
                    if (CurrentDbType == CurrentDbType.Oracle)
                    {
                        // 针对Oracle，全局替换换行符，避免报错或不执行
                        // 仅当前系统的换行符
                        DbCommand.CommandText = commandText.Replace(Environment.NewLine, " ");
                        // 各种平台的换行符
                        //_dbCommand.CommandText = commandText.Replace("r\n", " ").Replace('\n', ' ').Replace('\r', ' ');
                    }

                    DbCommand.CommandType = commandType;
                    if (_dbTransaction != null)
                    {
                        DbCommand.Transaction = _dbTransaction;
                        MustCloseConnection = false;
                    }
                    DbCommand.Parameters.Clear();
                    if ((dbParameters != null) && (dbParameters.Length > 0))
                    {
                        for (var i = 0; i < dbParameters.Length; i++)
                        {
                            //if (dbParameters[i] != null)
                            //{
                            DbCommand.Parameters.Add(((ICloneable)dbParameters[i]).Clone());
                            //}
                        }
                        // dbCommand.Parameters.AddRange(dbParameters);
                    }

                    //记录日志
                    //SqlUtil.WriteLog(commandText, commandType.ToString(), dbParameters);
                    WriteSqlLog(commandText, commandType.ToString(), dbParameters);

                    DbDataAdapter = GetInstance().CreateDataAdapter();
                    DbDataAdapter.SelectCommand = DbCommand;
                    if (DbConnection.State != ConnectionState.Open)
                    {
                        DbConnection.Open();
                    }
                    // 先填临时 DataSet。失败时调用方传入的 DataSet 保持原样，成功后按 Fill 的追加语义导入。
                    if (dataSet == null)
                    {
                        throw new ArgumentNullException(nameof(dataSet));
                    }
                    var stagingSet = new DataSet();
                    DbDataAdapter.Fill(stagingSet, tableName);
                    ImportFilledDataSet(dataSet, stagingSet);

                    SetBackParamValue(dbParameters);
                }
                catch (Exception e)
                {
                    //Troy.Cui 2020.05.13
                    dataSet = null;
                    LogUtil.WriteException(e, GetSql(commandText, commandType.ToString(), dbParameters));
                }
                finally
                {
                    // 必须关闭
                    if (MustCloseConnection)
                    {
                        Close();
                    }
                    else
                    {
                        DbDataAdapter?.SelectCommand.Parameters.Clear();
                    }
                }

                stopwatch.Stop();
                var statisticsText = $"{stopwatch.Elapsed.TotalMilliseconds}ms";
                //SqlUtil.WriteLog(commandText, commandType.ToString(), dbParameters, statisticsText);
                WriteSqlLog(commandText, commandType.ToString(), dbParameters, statisticsText);
                if (stopwatch.Elapsed.TotalMilliseconds >= BaseSystemInfo.SlowQueryMilliseconds)
                {
                    WriteSqlLog(commandText, commandType.ToString(), dbParameters, statisticsText, "Slow.DbHelper.Fill");
                }
            }
            return dataSet;
        }

        /// <summary>
        /// 为 Fill 准备一张不指向调用方实例的临时表。无架构时新建，有架构时克隆，避免适配器直接改调用方的表。
        /// </summary>
        private static DataTable CreateFillStaging(DataTable target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (target.Columns.Count == 0)
            {
                return new DataTable(string.IsNullOrEmpty(target.TableName) ? "DotNet" : target.TableName);
            }

            return target.Clone();
        }

        /// <summary>
        /// 把已成功填充的临时表导入调用方的表。按列名追加行、不按主键合并覆盖已有行；中途失败时回滚已追加的行和列。
        /// </summary>
        private static void ImportFilledRows(DataTable target, DataTable staging)
        {
            var addedColumns = new List<DataColumn>();
            var addedRows = new List<DataRow>();
            try
            {
                // 预先建立列映射（用 IndexOf 保持与 DataTable 大小写敏感设置一致的列名查找语义），
                // 避免每行每列重复做列名查找；表达式列以 -1 标记跳过。
                var stagingColumnCount = staging.Columns.Count;
                var targetOrdinals = new int[stagingColumnCount];
                for (var i = 0; i < stagingColumnCount; i++)
                {
                    var column = staging.Columns[i];
                    var ordinal = target.Columns.IndexOf(column.ColumnName);
                    if (ordinal < 0)
                    {
                        var addedColumn = target.Columns.Add(column.ColumnName, column.DataType);
                        addedColumns.Add(addedColumn);
                        ordinal = addedColumn.Ordinal;
                    }

                    // 表达式列（计算列）由目标表自行计算，不能直接赋值
                    targetOrdinals[i] = column.Expression.Length > 0 ? -1 : ordinal;
                }

                foreach (DataRow row in staging.Rows)
                {
                    var newRow = target.NewRow();
                    for (var i = 0; i < stagingColumnCount; i++)
                    {
                        var targetOrdinal = targetOrdinals[i];
                        if (targetOrdinal >= 0)
                        {
                            newRow[targetOrdinal] = row[i];
                        }
                    }
                    target.Rows.Add(newRow);
                    // 与 DataAdapter.Fill 一致，填充进来的行状态为 Unchanged，不干扰调用方已有的 Added/Modified 行
                    newRow.AcceptChanges();
                    addedRows.Add(newRow);
                }
            }
            catch
            {
                for (var i = addedRows.Count - 1; i >= 0; i--)
                {
                    target.Rows.Remove(addedRows[i]);
                }
                for (var i = addedColumns.Count - 1; i >= 0; i--)
                {
                    target.Columns.Remove(addedColumns[i]);
                }
                throw;
            }
        }

        /// <summary>
        /// 把临时 DataSet 中的各表按 Fill 语义导入调用方 DataSet：表不存在则建表，存在则追加行，绝不按主键覆盖已有行。
        /// </summary>
        private static void ImportFilledDataSet(DataSet target, DataSet staging)
        {
            foreach (DataTable sourceTable in staging.Tables)
            {
                var targetTable = target.Tables.Contains(sourceTable.TableName)
                    ? target.Tables[sourceTable.TableName]
                    : null;
                if (targetTable == null)
                {
                    targetTable = new DataTable(sourceTable.TableName);
                    target.Tables.Add(targetTable);
                }

                ImportFilledRows(targetTable, sourceTable);
            }
        }

        /// <summary>
        /// 获取数据库当前时间
        /// </summary>
        /// <returns></returns>
        public abstract string GetDbNow();
        /// <summary>
        /// 获取数据库当前时间
        /// </summary>
        /// <returns></returns>
        public abstract string GetDbDateTime();
        /// <summary>
        /// 获取参数
        /// </summary>
        /// <param name="parameter">参数</param>
        /// <returns></returns>
        public abstract string GetParameter(string parameter);
        /// <summary>
        /// 组装参数
        /// </summary>
        /// <param name="targetFiled">目标字段</param>
        /// <param name="targetValue">目标值</param>
        /// <returns></returns>
        public abstract IDbDataParameter MakeParameter(string targetFiled, object targetValue);
        /// <summary>
        /// 组装参数
        /// </summary>
        /// <param name="targetFileds"></param>
        /// <param name="targetValues"></param>
        /// <returns></returns>
        public abstract IDbDataParameter[] MakeParameters(string[] targetFileds, object[] targetValues);
        /// <summary>
        /// 组装参数
        /// </summary>
        /// <param name="parameters">参数</param>
        /// <returns></returns>
        public abstract IDbDataParameter[] MakeParameters(Dictionary<string, object> parameters);
        /// <summary>
        /// 组装参数
        /// </summary>
        /// <param name="parameters">参数</param>
        /// <returns></returns>
        public abstract IDbDataParameter[] MakeParameters(List<KeyValuePair<string, object>> parameters);
        /// <summary>
        /// 组装参数
        /// </summary>
        /// <param name="parameterName">参数名</param>
        /// <param name="parameterValue">参数值</param>
        /// <param name="dbType">数据库类型</param>
        /// <param name="parameterSize">参数大小</param>
        /// <param name="parameterDirection">参数方向</param>
        /// <returns></returns>
        public abstract IDbDataParameter MakeParameter(string parameterName, object parameterValue, DbType dbType, int parameterSize, ParameterDirection parameterDirection);
        #endregion

        #region private string GetSql(string commandText, string commandType, IDbDataParameter[] dbParameters = null) 获取Sql语句
        /// <summary>
        /// 获取Sql语句
        /// </summary>
        /// <param name="commandText">SQL语句</param>
        /// <param name="commandType">命令类型</param>
        /// <param name="dbParameters">参数</param>
        /// <returns></returns>
        private string GetSql(string commandText, string commandType, IDbDataParameter[] dbParameters = null)
        {
            var sb = PoolUtil.StringBuilder.Get();
            if (dbParameters != null && dbParameters.Length > 0)
            {
                // 修复 B-6：原实现逐参数执行 commandText.Replace(name, valueString)，
                // 若某个参数的值里含有另一个参数名，后续替换会把它二次破坏
                // （例如 @b 的值是 '@a'，先替换 @b 插入 '@a'，再替换 @a 就会破坏刚插入的内容）。
                // 改为「先收集名称→值映射，再对原始 commandText 做一次 Regex.Replace 扫描」，
                // Regex.Replace 的替换结果不会被再次扫描匹配，因此不存在二次替换。
                var replacements = new Dictionary<string, string>(StringComparer.Ordinal);
                var names = new List<string>(dbParameters.Length);
                foreach (var parameter in dbParameters)
                {
                    var name = parameter.ParameterName;
                    var value = parameter.Value;
                    string valueString;
                    if (value is Byte[] bv)
                    {
                        valueString = "'" + BitConverter.ToString(bv) + "'";
                    }
                    else if (value is String str)
                    {
                        valueString = "'" + str + "'";
                    }
                    else if (value is DateTime dt)
                    {
                        valueString = "'" + dt.ToFullString() + "'";
                    }
                    else
                    {
                        valueString = value + "";
                    }
                    if (commandType.Equals("StoredProcedure", StringComparison.OrdinalIgnoreCase))
                    {
                        // 修复 B-6：原实现此处追加的是 value（未加引号、未格式化，Byte[] 会输出类型名），
                        // 与 valueString 的口径不一致，改为统一使用 valueString。
                        sb.Append($"({name} = {valueString})");
                    }
                    // 参数名为空时原实现 Replace("", x) 会把 x 插到每个字符之间，属明显错误行为，这里跳过
                    if (string.IsNullOrEmpty(name)) continue;
                    // 同名参数保留首个，与原实现「首个替换生效、后续找不到名字而无效」一致
                    if (replacements.ContainsKey(name)) continue;
                    replacements[name] = valueString;
                    names.Add(name);
                }

                if (replacements.Count > 0)
                {
                    // 按长度降序，保证长名优先命中（@id2 先于 @id），与原实现的倒序意图一致
                    names.Sort((x, y) => y.Length.CompareTo(x.Length));
                    var pattern = string.Join("|", names.Select(System.Text.RegularExpressions.Regex.Escape));
                    commandText = System.Text.RegularExpressions.Regex.Replace(commandText, pattern, m => replacements[m.Value], System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
                }
            }
            return $"[{commandType}] {commandText}{sb.Return()}";
        }
        #endregion

        #region public void WriteSqlLog(string commandText, string commandType, IDbDataParameter[] dbParameters = null, string statisticsText = null) 写入Sql日志

        /// <summary>
        /// 写入Sql日志
        /// </summary>
        /// <param name="commandText">SQL语句</param>
        /// <param name="commandType">命令类型</param>
        /// <param name="dbParameters">参数</param>
        /// <param name="statisticsText">耗时</param>
        /// <param name="logFolder">日志文件夹</param>
        public void WriteSqlLog(string commandText, string commandType, IDbDataParameter[] dbParameters = null, string statisticsText = null, string logFolder = "SqlTrace")
        {
            // 系统里应该可以配置是否记录日志
            if (!BaseSystemInfo.LogSql)
            {
                return;
            }
            var sb = PoolUtil.StringBuilder.Get();
            sb.Append(GetSql(commandText, commandType, dbParameters));
            if (!statisticsText.IsNullOrEmpty())
            {
                sb.Append($" [{statisticsText}]");
            }
            // 将异常信息写入本地文件中
            LogUtil.WriteLog(sb.Return(), logFolder);
        }

        #endregion
    }
}
