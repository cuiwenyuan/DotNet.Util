//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace DotNet.Util
{
    /// <summary>
    /// DbHelper
    /// 数据库访问层基础类。
    ///
    /// ⚠️ 线程安全（B-9）：本类的连接、命令、事务、数据适配器都保存在**实例字段**里
    /// （_dbConnection / DbCommand / _dbTransaction / DbDataAdapter），MustCloseConnection 与
    /// InTransaction 也是实例状态，因此**一个 DbHelper 实例不能被多个线程同时使用**。
    /// 每个线程（或每次请求）请通过 DbHelperFactory.Create() 取自己的实例；
    /// 仓内 BaseManager.DbHelper、BasePage.DbHelper 都是按实例惰性创建的，没有静态共享。
    ///
    /// 修改记录
    ///
    ///     2013.02.04 版本：3.3 JiRiGaLa 解决并发问题。
    ///     2011.02.20 版本：3.2 JiRiGaLa 重新排版代码。
    ///     2011.01.29 版本：3.1 JiRiGaLa 实现IDisposable接口。
    ///     2010.06.13 版本：3.0 JiRiGaLa 改进为支持静态方法，不用数据库Open、Close的方式，AutoOpenClose开关。
    ///		2010.03.14 版本：2.0 JiRiGaLa 无法彻底释放、并发时出现异常问题解决。
    ///		2009.11.25 版本：1.0 JiRiGaLa 改进ConnectionString。
    ///
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2011.02.20</date>
    /// </author>
    /// </summary>
    public abstract partial class DbHelper : IDbHelper
    {
        /// <summary>
        /// 数据库连接字符串
        /// </summary>
        public virtual string ConnectionString { get; set; } = string.Empty;

        /// <summary>
        /// 数据库连接名
        /// </summary>
        public virtual string ConnectionName { get; set; } = string.Empty;

        #region public virtual CurrentDbType CurrentDbType 获取当前数据库类型
        /// <summary>
        /// 获取当前数据库类型（基类默认返回 CurrentDbType.SqlServer，即本包 DotNet.Util.Db 默认且唯一内置的数据库类型）
        /// </summary>
        public virtual CurrentDbType CurrentDbType => CurrentDbType.SqlServer;

        #endregion

        #region public virtual DbConnection DbConnection 数据库连接必要条件参数
        /// <summary>
        /// 数据库连接
        /// </summary>
        private DbConnection _dbConnection = null;
        /// <summary>
        /// 数据库连接
        /// </summary>
        public virtual DbConnection DbConnection
        {
            get
            {
                if (_dbConnection != null) return _dbConnection;
                Open();
                return _dbConnection;

            }
            set => _dbConnection = value;
        }

        /// <summary>
        /// 命令
        /// </summary>
        protected DbCommand DbCommand { get; set; } = null;

        // ExecuteReader 返回的包装器仍在持有活命令；在 reader 关闭前，DbHelper.Dispose 不得提前释放它。
        private IDbCommand _readerOwnedCommand = null;

        private void OnReaderCommandReleased(IDbCommand command)
        {
            if (ReferenceEquals(_readerOwnedCommand, command))
            {
                _readerOwnedCommand = null;
            }
            if (ReferenceEquals(DbCommand, command))
            {
                DbCommand = null;
            }
        }

        // 数据库适配器
        /// <summary>
        /// 数据库适配器
        /// </summary>
        protected DbDataAdapter DbDataAdapter { get; set; } = null;

        /// <summary>
        /// 数据库事务
        /// </summary>
        private DbTransaction _dbTransaction = null;

        /// <summary>
        /// 是否已在事务之中
        /// </summary>
        public virtual bool InTransaction { get; set; } = false;

        /// <summary>
        /// 日志文件名
        /// </summary>
        public virtual string FileName { get; set; } = "DbHelper.log";

        /// <summary>
        /// 数据库版本
        /// </summary>
        public virtual string ServerVersion { get; set; } = string.Empty;

        /// <summary>
        /// 默认打开关闭数据库连接选项（默认为否）
        /// </summary>
        public virtual bool MustCloseConnection { get; set; } = false;

        private DbProviderFactory _dbProviderFactory = null;
        /// <summary>
        /// DbProviderFactory实例
        /// </summary>
        public virtual DbProviderFactory GetInstance()
        {
            if (_dbProviderFactory == null)
            {
                _dbProviderFactory = DbHelperFactory.Create(CurrentDbType, ConnectionString).GetInstance();
            }
            //// 懒汉式，双重校验锁，只在第一次创建实例时加锁，提高访问性能 2022-05-10 Troy.Cui
            //if (_dbProviderFactory != null) return _dbProviderFactory;
            //lock (this)
            //{
            //    if (_dbProviderFactory != null) return _dbProviderFactory;
            //    _dbProviderFactory = DbHelperFactory.Create(CurrentDbType, ConnectionString).GetInstance();
            //}

            return _dbProviderFactory;
        }
        #endregion

        #region public virtual string SqlSafe(string value) 检查参数的安全性
        /// <summary>
        /// 检查参数的安全性
        /// </summary>
        /// <param name="value">参数</param>
        /// <returns>安全的参数</returns>
        public virtual string SqlSafe(string value)
        {
            if (!value.IsNullOrEmpty())
            {
                value = value.Replace("'", "''");
            }
            return value;
        }
        #endregion

        #region public virtual string PlusSign() 获得Sql字符串相加符号
        /// <summary>
        ///  获得Sql字符串相加符号
        /// </summary>
        /// <returns>字符加</returns>
        public virtual string PlusSign()
        {
            return " + ";
        }
        #endregion

        #region string virtual PlusSign(params string[] values) 获得Sql字符串相加符号
        /// <summary>
        ///  获得Sql字符串相加符号
        /// </summary>
        /// <param name="values">参数值</param>
        /// <returns>字符加</returns>
        public virtual string PlusSign(params string[] values)
        {
            // 修复 P-7：循环内不再逐次 result +=，改为 StringBuilder 一次成型
            var sb = PoolUtil.StringBuilder.Get();
            foreach (var t in values)
            {
                sb.Append(t);
                sb.Append(PlusSign());
            }
            if (sb.Length > 0)
            {
                // 去掉末尾多余的 PlusSign()（" + " 共 3 个字符），与原 Substring(0, Length - 3) 等价
                var text = sb.ToString(0, sb.Length - 3);
                sb.Return(false);
                return text;
            }
            sb.Return(false);
            return PlusSign();
        }
        #endregion

        #region public virtual IDbConnection Open() 获取数据库连接的方法
        /// <summary>
        /// 这时主要的获取数据库连接的方法
        /// </summary>
        /// <returns>数据库连接</returns>
        public virtual IDbConnection Open()
        {
            if (ConnectionString.IsNullOrEmpty())
            {
                BaseConfiguration.GetSetting();
                // 默认打开业务数据库，而不是用户中心的数据库
                // 读取不到，就用用户中心数据库
                if (BaseSystemInfo.BusinessDbConnection.IsNullOrEmpty())
                {
                    ConnectionString = BaseSystemInfo.UserCenterDbConnection;
                }
                else
                {
                    ConnectionString = BaseSystemInfo.BusinessDbConnection;
                }
            }
            Open(ConnectionString);
            return _dbConnection;
        }
        #endregion

        #region public virtual IDbConnection Open(string connectionString) 获得新的数据库连接
        /// <summary>
        /// 获得新的数据库连接
        /// </summary>
        /// <param name="connectionString">数据库连接字符串</param>
        /// <returns>数据库连接</returns>
        /// <remarks>
        /// 事务期间拒绝重建连接。Dispose 已经跳过事务中的连接，这里保持一致。
        /// 需要换连接串时，先提交或回滚事务。
        /// </remarks>
        public virtual IDbConnection Open(string connectionString)
        {
            if (InTransaction)
            {
                throw new InvalidOperationException("事务尚未结束，不能重建数据库连接。请先提交或回滚。");
            }

            // 若是空的话才打开，不可以，每次应该打开新的数据库连接才对，这样才能保证不是一个数据库连接上执行的
            ConnectionString = connectionString;
            //修复：重复调用 Open 时先释放旧的连接，避免连接泄漏/连接池耗尽
            if (_dbConnection != null)
            {
                try
                {
                    if (_dbConnection.State != ConnectionState.Closed)
                    {
                        _dbConnection.Close();
                    }
                    _dbConnection.Dispose();
                }
                catch (Exception e)
                {
                    LogUtil.WriteException(e, "close old connection error");
                }
                _dbConnection = null;
            }
            _dbConnection = GetInstance().CreateConnection();
            if (_dbConnection != null)
            {
                _dbConnection.ConnectionString = ConnectionString;
                try
                {
                    _dbConnection.Open();
                }
                catch (Exception e)
                {
                    LogUtil.WriteException(e, "open connection error");
                    _dbConnection.Dispose();
                    _dbConnection = null;
                    throw;
                }
                if (_dbConnection.State == ConnectionState.Open)
                {
                    ServerVersion = _dbConnection.ServerVersion;
                    DbUtil.RememberSqlServerVersion(ConnectionString, ServerVersion);
                }
                return _dbConnection;
            }
            return null;
        }
        #endregion

        #region public virtual IDbConnection GetDbConnection() 获取数据库连接
        /// <summary>
        /// 获取数据库连接
        /// </summary>
        /// <returns>数据库连接</returns>
        public virtual IDbConnection GetDbConnection()
        {
            return _dbConnection;
        }
        #endregion

        #region public virtual IDbConnection GetDbConnection(string connectionString) 获取数据库连接
        /// <summary>
        /// 获取数据库连接
        /// </summary>
        /// <param name="connectionString">数据库连接字符串</param>
        /// <returns>数据库连接</returns>
        public virtual IDbConnection GetDbConnection(string connectionString)
        {
            if (!connectionString.IsNullOrEmpty())
            {
                Open(connectionString);
            }
            return _dbConnection;
        }
        #endregion

        #region public virtual IDbTransaction GetDbTransaction() 获取数据源上执行的事务
        /// <summary>
        /// 获取数据源上执行的事务
        /// </summary>
        /// <returns>数据源上执行的事务</returns>
        public virtual IDbTransaction GetDbTransaction()
        {
            return _dbTransaction;
        }
        #endregion

        #region public virtual IDbCommand GetDbCommand() 获取数据源上命令
        /// <summary>
        /// 获取数据源上命令
        /// </summary>
        /// <returns>数据源上命令</returns>
        public virtual IDbCommand GetDbCommand()
        {
            return DbConnection.CreateCommand();
        }
        #endregion

        #region public virtual IDbTransaction BeginTransaction() 事务开始
        /// <summary>
        /// 事务开始
        /// </summary>
        /// <returns>事务</returns>
        public virtual IDbTransaction BeginTransaction()
        {
            // 写入调试信息
            if (!InTransaction)
            {
                if (DbConnection.State == ConnectionState.Closed)
                {
                    DbConnection.Open();
                }
                // 这里是不允许自动关闭了
                _dbTransaction = DbConnection.BeginTransaction();
                MustCloseConnection = false;
                InTransaction = true;
                // dbCommand.Transaction = dbTransaction;
            }
            return _dbTransaction;
        }
        #endregion

        #region public virtual void CommitTransaction() 提交事务
        /// <summary>
        /// 提交事务
        /// </summary>
        public virtual void CommitTransaction()
        {
            if (InTransaction)
            {
                try
                {
                    _dbTransaction.Commit();
                }
                finally
                {
                    InTransaction = false;
                    MustCloseConnection = true;
                    _dbTransaction?.Dispose();
                    _dbTransaction = null;
                }
            }
        }
        #endregion

        #region public virtual void RollbackTransaction() 回滚事务
        /// <summary>
        /// 回滚事务
        /// </summary>
        public virtual void RollbackTransaction()
        {
            if (InTransaction)
            {
                try
                {
                    _dbTransaction.Rollback();
                }
                finally
                {
                    InTransaction = false;
                    MustCloseConnection = true;
                    _dbTransaction?.Dispose();
                    _dbTransaction = null;
                }
            }
        }
        #endregion

        #region public virtual void Close() 关闭数据库连接
        /// <summary>
        /// 关闭数据库连接
        /// </summary>
        public virtual void Close()
        {
#if DEBUG
            if (_dbConnection != null)
            {
                Trace.WriteLine(DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture) + " :DbConnection Close: " + _dbConnection.Database + " ,ThreadId: " + Thread.CurrentThread.ManagedThreadId);
            }
#endif
            //Troy Cui 2018.01.02启用，解决应用程序池的问题
            Dispose();
        }
        #endregion

        #region public virtual void Dispose() 内存回收
        /// <summary>
        /// 内存回收
        /// </summary>
        public virtual void Dispose()
        {
            if (DbCommand != null && !ReferenceEquals(DbCommand, _readerOwnedCommand))
            {
#if DEBUG
                Trace.WriteLine(DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture) + " :DbCommand Dispose: " + DbCommand + " ,ThreadId: " + Thread.CurrentThread.ManagedThreadId);
#endif
                DbCommand.Dispose();
                DbCommand = null;
            }
            if (DbDataAdapter != null)
            {
#if DEBUG
                Trace.WriteLine(DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture) + " :DbDataAdapter Dispose: " + DbDataAdapter + " ,ThreadId: " + Thread.CurrentThread.ManagedThreadId);
#endif
                DbDataAdapter.Dispose();
                DbDataAdapter = null;
            }
            if (_dbTransaction != null && !InTransaction)
            {
#if DEBUG
                Trace.WriteLine(DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture) + " :_dbTransaction Dispose: " + _dbTransaction + " ,ThreadId: " + Thread.CurrentThread.ManagedThreadId);
#endif
                _dbTransaction.Dispose();
                _dbTransaction = null;
            }
            // 关闭数据库连接（事务进行中不关闭，交由事务提交/回滚处理，避免事务状态不一致）
            if (_dbConnection != null && !InTransaction)
            {
#if DEBUG
                Trace.WriteLine(DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture) + " :_dbConnection Dispose: " + _dbConnection.Database + " State " + _dbConnection.State + " ,ThreadId: " + Thread.CurrentThread.ManagedThreadId);
#endif
                if (_dbConnection.State != ConnectionState.Closed)
                {
                    _dbConnection.Close();
                }
                _dbConnection.Dispose();
                _dbConnection = null;
            }
        }
        #endregion

        #region public virtual void SqlBulkCopyData(DataTable dt) 利用Net SqlBulkCopy 批量导入数据库,速度超快

        /// <summary>
        /// 利用Net SqlBulkCopy 批量导入数据库,速度超快
        /// </summary>
        /// <param name="dt">源内存数据表（先通过SELECT TOP 0获取空白DataTable）</param>
        /// <param name="destinationTableName">目标表名</param>
        /// <param name="bulkCopyTimeout">超时限制（毫秒）</param>
        /// <param name="batchSize">批大小（默认0，即一次性导入）</param>
        public virtual bool SqlBulkCopyData(DataTable dt, string destinationTableName, int bulkCopyTimeout = 1000, int batchSize = 0)
        {
            var result = false;
            // 各自数据集需要自行覆盖实现此处逻辑
            return result;
        }
        #endregion
    }
}
