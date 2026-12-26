//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Data;

namespace DotNet.Util
{
    /// <summary>
    /// DbHelper
    /// 数据库访问层基础类。
    /// 
    /// 修改记录
    ///     
    ///     2023.04.12 版本：3.3 Troy.Cui 创建。
    /// 
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2023.04.12</date>
    /// </author>
    /// </summary>
    public abstract partial class DbHelper : IDbHelper
    {
        #region public virtual IDbConnection OpenAsync() 获取数据库连接的方法
        /// <summary>
        /// 这时主要的获取数据库连接的方法
        /// </summary>
        /// <returns>数据库连接</returns>
        public virtual IDbConnection OpenAsync()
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
            OpenAsync(ConnectionString);
            return _dbConnection;
        }
        #endregion

        #region public virtual IDbConnection OpenAsync(string connectionString) 获得新的数据库连接
        /// <summary>
        /// 获得新的数据库连接
        /// </summary>
        /// <param name="connectionString">数据库连接字符串</param>
        /// <returns>数据库连接</returns>
        /// <remarks>
        /// 修复 R14-2：与同步的 Open(string) 一样，事务期间调用抛 InvalidOperationException，
        /// 不再静默销毁事务所属连接。
        ///
        /// ⚠️ B-8：方法名带 Async，但内部是 OpenAsync().GetAwaiter().GetResult() 同步阻塞，
        /// 调用方拿不到真正的异步收益，且在同步上下文（如 ASP.NET Classic）下有死锁风险。
        /// 本仓内没有任何调用点，仅作为公开 API 保留。
        /// </remarks>
        public virtual IDbConnection OpenAsync(string connectionString)
        {
            // 修复 R14-2：与同步 Open(string) 保持一致，事务期间拒绝重建连接
            if (InTransaction)
            {
                throw new InvalidOperationException("事务尚未结束，不能重建数据库连接。请先提交或回滚。");
            }

            //若是空的话才打开，不可以，每次应该打开新的数据库连接才对，这样才能保证不是一个数据库连接上执行的
            ConnectionString = connectionString;
            //修复：重复调用 OpenAsync 时先释放旧连接，避免连接泄漏/连接池耗尽（与同步 Open 保持一致）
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
            //var dbConnection = _dbConnection;
            if (_dbConnection != null)
            {
                _dbConnection.ConnectionString = ConnectionString;
                try
                {
                    _dbConnection.OpenAsync().GetAwaiter().GetResult();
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

        #region public virtual IDbConnection GetDbConnectionAsync() 获取数据库连接
        /// <summary>
        /// 获取数据库连接
        /// </summary>
        /// <returns>数据库连接</returns>
        public virtual IDbConnection GetDbConnectionAsync()
        {
            return _dbConnection;
        }
        #endregion

        #region public virtual IDbConnection GetDbConnectionAsync(string connectionString) 获取数据库连接
        /// <summary>
        /// 获取数据库连接
        /// </summary>
        /// <param name="connectionString">数据库连接字符串</param>
        /// <returns>数据库连接</returns>
        public virtual IDbConnection GetDbConnectionAsync(string connectionString)
        {
            if (!connectionString.IsNullOrEmpty())
            {
                OpenAsync(connectionString);
            }
            return _dbConnection;
        }
        #endregion
    }
}
