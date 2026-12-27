//-----------------------------------------------------------------
// All Rights Reserved , Copyright (c) 2026 , DotNet.
//-----------------------------------------------------------------

using System;
using System.Data;
using System.Data.Common;
using System.Collections.Generic;

namespace DotNet.Util
{
    using Npgsql;

	/// <summary>
    /// PostgreSqlHelper
	/// 有关数据库连接的方法。
	///
	/// 修改纪录
	///
    ///		2013.01.15 版本：1.0 kings 创建。
	///
	/// 版本：1.0
	///
	/// <author>
    ///		<name>kings</name>
    ///		<date>2013.01.15</date>
	/// </author>
	/// </summary>
	public class PostgreSqlHelper : DbHelper, IDbHelper
	{
        /// <summary>
        /// connection
        /// </summary>
        public NpgsqlConnection  connection   = new NpgsqlConnection();
        /// <summary>
        /// command
        /// </summary>
        public NpgsqlCommand     command      = new NpgsqlCommand();
        /// <summary>
        /// dataAdapter
        /// </summary>
        public NpgsqlDataAdapter dataAdapter  = new NpgsqlDataAdapter();
        /// <summary>
        /// transaction
        /// </summary>
        public NpgsqlTransaction transaction;

        /// <summary>
        /// GetInstance
        /// </summary>
        /// <returns></returns>
        public override DbProviderFactory GetInstance()
		{
            // 修复 R15-1：NET Core/5+ 下 Npgsql 不再自动注册 DbProviderFactories，
            // DbProviderFactories.GetFactory("Npgsql") 会抛 ArgumentException("The specified invariant name 'Npgsql' wasn't found")，
            // 导致 Open()/OpenAsync()/DataAdapter 全部失败；直接返回 NpgsqlFactory.Instance 兼容所有 TFM。
            return NpgsqlFactory.Instance;
		}

		/// <summary>
		/// 当前数据库类型
		/// </summary>
		public override CurrentDbType CurrentDbType
		{
			get
			{
				return CurrentDbType.PostgreSql;
			}
		}

        #region public PostgreSqlHelper() 构造方法
        /// <summary>
		/// 构造方法
		/// </summary>
		public PostgreSqlHelper()
		{
            FileName = "PostgreSqlHelper.txt";   // sql查询句日志
		}
		#endregion

        #region public PostgreSqlHelper(string connectionString) 构造方法
        /// <summary>
		/// 构造方法
		/// </summary>
		/// <param name="connectionString">数据连接</param>
        public PostgreSqlHelper(string connectionString)
            : this()
		{
			this.ConnectionString = connectionString;
		}
		#endregion

		#region public string GetDbNow() 获得数据库日期时间
		/// <summary>
		/// 获得数据库日期时间
		/// </summary>
		/// <returns>日期时间</returns>
		public override string GetDbNow()
		{
            return " now() ";
		}
		#endregion

        #region public string GetDbDateTime() 获得数据库日期时间
        /// <summary>
		/// 获得数据库日期时间
		/// </summary>
		/// <returns>日期时间</returns>
        public override string GetDbDateTime()
		{
			string commandText = " SELECT " + this.GetDbNow();
			this.Open();
			try
			{
				return this.ExecuteScalar(commandText, null, CommandType.Text)?.ToString() ?? string.Empty;
			}
			finally
			{
				this.Close();
			}
		}
		#endregion

		#region public IDbDataParameter MakeInParam(string targetFiled, object targetValue) 获取参数
		/// <summary>
		/// 获取参数
		/// </summary>
		/// <param name="targetFiled">目标字段</param>
		/// <param name="targetValue">值</param>
		/// <returns>参数</returns>
		public IDbDataParameter MakeInParam(string targetFiled, object targetValue)
		{
			//统一使用 @ 前缀，与 GetParameter 及静态 DbUtil.GetParameter(PostgreSql) 保持一致
			return (IDbDataParameter)new NpgsqlParameter("@" + targetFiled, targetValue ?? DBNull.Value);
		}
		#endregion

		#region public IDbDataParameter MakeParameter(string targetFiled, object targetValue) 获取参数
		/// <summary>
		/// 获取参数
		/// </summary>
		/// <param name="targetFiled">目标字段</param>
		/// <param name="targetValue">值</param>
		/// <returns>参数集</returns>
		public override IDbDataParameter MakeParameter(string targetFiled, object targetValue)
		{
			IDbDataParameter dbParameter = null;
			if (targetFiled != null)
			{
				dbParameter = this.MakeInParam(targetFiled, targetValue);
			}
			return dbParameter;
		}
		#endregion

		#region public IDbDataParameter[] MakeParameters(string[] targetFileds, Object[] targetValues) 获取参数
		/// <summary>
		/// 获取参数
		/// </summary>
		/// <param name="targetFileds">目标字段</param>
		/// <param name="targetValues">值</param>
		/// <returns>参数集</returns>
		public override IDbDataParameter[] MakeParameters(string[] targetFileds, Object[] targetValues)
		{
			List<IDbDataParameter> dbParameters = new List<IDbDataParameter>();
			if (targetFileds != null && targetValues != null)
			{
				if (targetFileds.Length != targetValues.Length)
				{
					throw new ArgumentException("Parameter names and values must have the same length.");
				}
				for (int i = 0; i < targetFileds.Length; i++)
				{
					if (targetFileds[i] != null && !(targetValues[i] is Array))
					{
						dbParameters.Add(this.MakeInParam(targetFileds[i], targetValues[i]));
					}
				}
			}
			return dbParameters.ToArray();
		}
        #endregion

        #region public IDbDataParameter[] MakeParameters(Dictionary<string, object> parameters) 获取参数
        /// <summary>
        /// 获取参数
        /// </summary>
        /// <param name="parameters">参数</param>
        /// <returns>参数集</returns>
        public override IDbDataParameter[] MakeParameters(Dictionary<string, object> parameters)
        {
            // 这里需要用泛型列表，因为有不合法的数组的时候
            var dbParameters = new List<IDbDataParameter>();
            if (parameters != null && parameters.Count > 0)
            {
                foreach (var parameter in parameters)
                {
                    if (parameter.Key != null && parameter.Value != null && (!(parameter.Value is Array)))
                    {
                        dbParameters.Add(this.MakeParameter(parameter.Key, parameter.Value));
                    }
                }
            }
            return dbParameters.ToArray();
        }
        #endregion

        #region public IDbDataParameter[] MakeParameters(List<KeyValuePair<string, object>> parameters) 获取参数
        /// <summary>
        /// 获取参数
        /// </summary>
        /// <param name="parameters">参数</param>
        /// <returns>参数集</returns>
        public override IDbDataParameter[] MakeParameters(List<KeyValuePair<string, object>> parameters)
		{
			// 这里需要用泛型列表，因为有不合法的数组的时候
			List<IDbDataParameter> dbParameters = new List<IDbDataParameter>();
			if (parameters != null && parameters.Count > 0)
			{
				foreach (var parameter in parameters)
				{
					if (parameter.Key != null && parameter.Value != null && (!(parameter.Value is Array)))
					{
						dbParameters.Add(MakeParameter(parameter.Key, parameter.Value));
					}
				}
			}
			return dbParameters.ToArray();
		}
		#endregion

		#region public IDbDataParameter MakeOutParam(string paramName, DbType DbType, int Size) 获取输出参数
		/// <summary>
		/// 获取输出参数
		/// </summary>
		/// <param name="paramName">目标字段</param>
		/// <param name="DbType">数据类型</param>
		/// <param name="Size">长度</param>
		/// <returns>参数</returns>
		public IDbDataParameter MakeOutParam(string paramName, DbType DbType, int Size)
		{
			return MakeParameter(paramName, null, DbType, Size, ParameterDirection.Output);
		}
		#endregion

		#region public IDbDataParameter MakeInParam(string paramName, DbType dbType, int size, object value) 获取输入参数
		/// <summary>
		/// 获取输入参数
		/// </summary>
		/// <param name="paramName">目标字段</param>
		/// <param name="dbType">数据类型</param>
		/// <param name="size">长度</param>
		/// <param name="value">值</param>
		/// <returns>参数</returns>
		public IDbDataParameter MakeInParam(string paramName, DbType dbType, int size, object value)
		{
			return MakeParameter(paramName, value, dbType, size, ParameterDirection.Input);
		}
		#endregion

		#region public IDbDataParameter MakeParameter(string parameterName, object parameterValue, DbType dbType, Int32 parameterSize, ParameterDirection parameterDirection) 获取参数
		/// <summary>
		/// 获取参数
		/// </summary>
		/// <param name="parameterName">参数名称</param>
		/// <param name="parameterValue">值</param>
		/// <param name="dbType">数据类型</param>
		/// <param name="parameterSize">大小</param>
		/// <param name="parameterDirection">输出方向</param>
		/// <returns>参数集</returns>
		public override IDbDataParameter MakeParameter(string parameterName, object parameterValue, DbType dbType, Int32 parameterSize, ParameterDirection parameterDirection)
		{
			//修复：不能将 System.Data.DbType 数值直接强转为 NpgsqlDbType（两者枚举值完全不对应），
			//应通过 NpgsqlParameter.DbType 属性由提供程序正确映射类型
			var parameter = new NpgsqlParameter
			{
				ParameterName = parameterName,
				DbType = dbType,
				Direction = parameterDirection
			};
			if (parameterSize > 0)
			{
				parameter.Size = parameterSize;
			}

			if (!(parameterDirection == ParameterDirection.Output && parameterValue == null))
			{
				parameter.Value = parameterValue;
			}

			return (IDbDataParameter)parameter;
		}
		#endregion

		#region public string GetParameter(string parameter) 获得参数Sql表达式
		/// <summary>
		/// 获得参数Sql表达式
		/// </summary>
		/// <param name="parameter">参数名称</param>
		/// <returns>字符串</returns>
		public override string GetParameter(string parameter)
		{
            //统一使用 @ 前缀，与静态 DbUtil.GetParameter(CurrentDbType.PostgreSql) 保持一致
            return "@" + parameter;
		}
        #endregion

        #region public override string PlusSign() 获得Sql字符串相加符号
        /// <summary>
        ///  获得Sql字符串相加符号（PostgreSQL 字符串拼接用 ||）
        /// </summary>
        /// <returns>字符加</returns>
        public override string PlusSign()
        {
            return " || ";
        }
        #endregion

        #region string PlusSign(params string[] values) 获得Sql字符串相加符号
        /// <summary>
        ///  获得Sql字符串相加符号
        /// </summary>
        /// <param name="values">参数值</param>
        /// <returns>字符加</returns>
        public override string PlusSign(params string[] values)
        {
            // 修复 R18：values 为空时会算出 " CONCAT)" 非法 SQL、values 为 null 时抛 NRE
            if (values == null || values.Length == 0)
            {
                return PlusSign();
            }
            return " CONCAT(" + string.Join(" ,", values) + ")";
        }
        #endregion
    }
}
