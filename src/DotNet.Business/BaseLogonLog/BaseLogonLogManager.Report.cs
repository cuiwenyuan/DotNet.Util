//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Data;

namespace DotNet.Business
{
    using Model;
    using Util;

    /// <summary>
    /// BaseLogonLogManager
    /// 登录管理
    /// 
    /// 修改记录
    /// 
    ///		2020.10.04 版本：1.0 Troy.Cui	新增用户登录的报表统计。
    ///     
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2020.10.04</date>
    /// </author> 
    /// </summary>
    public partial class BaseLogonLogManager
    {
        #region 每日登录统计
        /// <summary>
        /// 每日登录统计GetDailyRegister
        /// </summary>
        /// <param name="days">最近多少天</param>
        /// <param name="startDate">开始日期</param>
        /// <param name="endDate">结束日期</param>
        /// <returns></returns>
        public DataTable GetDailyLogin(int days, string startDate, string endDate)
        {
            var datetime = DateTime.Today.AddDays(-days);
            var sb = PoolUtil.StringBuilder.Get();
            sb.Append("SELECT CONVERT(NVARCHAR(4),B." + BaseCalendarEntity.FieldFiscalYear + ") + '-' + CONVERT(NVARCHAR(2),B." + BaseCalendarEntity.FieldFiscalMonth + ") + '-' + CONVERT(NVARCHAR(2),B." + BaseCalendarEntity.FieldFiscalDay + ") AS TransactionDate");
            sb.Append(" ,(SELECT COUNT(*) FROM " + CurrentTableName + " A WHERE A." + BaseLogonLogEntity.FieldCreateTime + " = B." + BaseCalendarEntity.FieldTransactionDate + " AND A." + BaseLogonLogEntity.FieldEnabled + " = 1 AND A." + BaseLogonLogEntity.FieldDeleted + " = 0) AS TotalCount");
            sb.Append(" ,(SELECT COUNT(*) FROM " + CurrentTableName + " A WHERE A." + BaseLogonLogEntity.FieldCreateTime + " = B." + BaseCalendarEntity.FieldTransactionDate + " AND A." + BaseLogonLogEntity.FieldEnabled + " = 1 AND A." + BaseLogonLogEntity.FieldDeleted + " = 0 AND A." + BaseLogonLogEntity.FieldResult + " = 1) AS SuccessCount");
            sb.Append(" ,(SELECT COUNT(*) FROM " + CurrentTableName + " A WHERE A." + BaseLogonLogEntity.FieldCreateTime + " = B." + BaseCalendarEntity.FieldTransactionDate + " AND A." + BaseLogonLogEntity.FieldEnabled + " = 1 AND A." + BaseLogonLogEntity.FieldDeleted + " = 0 AND A." + BaseLogonLogEntity.FieldResult + " = 0) AS FailCount");
            sb.Append(" FROM " + BaseCalendarEntity.CurrentTableName + " B ");
            // 修复 R16：日期拼接 SQL 必须固定 InvariantCulture，th-TH 下否则输出佛历年份
            sb.Append(" WHERE B." + BaseCalendarEntity.FieldTransactionDate + " <= '" + DateTime.Now.ToString(BaseSystemInfo.DateFormat, System.Globalization.CultureInfo.InvariantCulture) + "' AND B." + BaseCalendarEntity.FieldTransactionDate + " >= '" + datetime.ToString(BaseSystemInfo.DateFormat, System.Globalization.CultureInfo.InvariantCulture) + "'");
            if (ValidateUtil.IsDateTime(startDate))
            {
                // 修复：将校验通过的日期重新解析为规范格式，杜绝注入（仅保留安全日期字面量）
                var safeStart = startDate.ToDateTime().ToString(BaseSystemInfo.DateFormat, System.Globalization.CultureInfo.InvariantCulture);
                sb.Append(" AND B." + BaseCalendarEntity.FieldTransactionDate + " >= '" + safeStart + "'");
            }
            if (ValidateUtil.IsDateTime(endDate))
            {
                var safeEnd = endDate.ToDateTime().ToString(BaseSystemInfo.DateFormat, System.Globalization.CultureInfo.InvariantCulture);
                sb.Append(" AND B." + BaseCalendarEntity.FieldTransactionDate + " <= '" + safeEnd + "'");
            }
            sb.Append(" ORDER BY B." + BaseCalendarEntity.FieldTransactionDate + " ASC");

            return Fill(sb.Return());
        }
        #endregion
    }
}