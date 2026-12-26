//-----------------------------------------------------------------------
// <copyright file="BaseMessageQueueManager.cs" company="DotNet">
//     Copyright (c) 2026, All rights reserved.
// </copyright>
//-----------------------------------------------------------------------

using System;
using System.Data;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace DotNet.Business
{
    using Model;
    using Util;

    /// <summary>
    /// BaseMessageQueueManager
    /// 消息队列管理层
    /// 
    /// 修改记录
    /// 
    ///	2022-12-16 版本：1.0 Troy.Cui 创建文件。
    ///		
    /// <author>
    ///	<name>Troy.Cui</name>
    ///	<date>2022-12-16</date>
    /// </author> 
    /// </summary>
    public partial class BaseMessageQueueManager : BaseManager
    {
        #region 删除缓存

        /// <summary>
        /// 删除缓存
        /// </summary>
        /// <returns></returns>
        public override bool RemoveCache()
        {
            var result = false;

            var cacheKey = "Dt." + BaseSystemInfo.ApplicationId + "." + CurrentTableName;
            var cacheKeyList = "List." + BaseSystemInfo.ApplicationId + "." + CurrentTableName;
            var cacheKeyListEmail = "List." + BaseSystemInfo.ApplicationId + "." + CurrentTableName + ".Email";
            var cacheKeyListSms = "List." + BaseSystemInfo.ApplicationId + "." + CurrentTableName + ".Sms";
            var cacheKeyPrefix = "List." + BaseSystemInfo.ApplicationId + "." + CurrentTableName;

            CacheUtil.Remove(cacheKeyList);
            CacheUtil.Remove(cacheKeyListEmail);
            CacheUtil.Remove(cacheKeyListSms);
            // 修复 R13-2：转义前缀并改用正确的后缀通配，原 "+(\*)?" 只匹配末字符重复，实际未覆盖前缀子键
            CacheUtil.RemoveByRegex("^" + Regex.Escape(cacheKeyPrefix) + "(?:\\..*)?$");
            result = CacheUtil.Remove(cacheKey);
            return result;
        }
        #endregion

        #region 高级查询

        /// <summary>
        /// 按条件分页查询(带记录状态Enabled和删除状态Deleted)
        /// </summary>
        /// <param name="companyId">查看公司主键</param>
        /// <param name="departmentId">查看部门主键</param>
        /// <param name="userId">查看用户主键</param>
        /// <param name="startTime">创建开始时间</param>
        /// <param name="endTime">创建结束时间</param>
        /// <param name="messageType">消息类型</param>
        /// <param name="recipient">收件人</param>
        /// <param name="searchKey">查询关键字</param>
        /// <param name="recordCount">记录数</param>
        /// <param name="pageNo">当前页</param>
        /// <param name="pageSize">每页显示</param>
        /// <param name="sortExpression">排序字段</param>
        /// <param name="sortDirection">排序方向</param>
        /// <param name="showDisabled">是否显示无效记录</param>
        /// <param name="showDeleted">是否显示已删除记录</param>
        /// <param name="source">来源</param>
        /// <returns>数据表</returns>
        public DataTable GetDataTableByPage(string companyId, string departmentId, string userId, string startTime, string endTime, string searchKey, out int recordCount, int pageNo = 1, int pageSize = 20, string sortExpression = BaseUtil.FieldCreateTime, string sortDirection = "DESC", bool showDisabled = true, bool showDeleted = true, string source = null, string messageType = null, string recipient = null)
        {
            var sb = PoolUtil.StringBuilder.Get().Append(" 1 = 1");
            //是否显示无效记录
            if (!showDisabled)
            {
                sb.Append(" AND " + BaseUtil.FieldEnabled + " = 1");
            }
            //是否显示已删除记录
            if (!showDeleted)
            {
                sb.Append(" AND " + BaseUtil.FieldDeleted + " = 0");
            }

            if (ValidateUtil.IsInt(companyId))
            {
                //sb.Append(" AND " + BaseUtil.FieldCompanyId + " = " + companyId);
            }

            if (UserInfo != null && !UserInfo.IsAdministrator)
            {
                sb.Append(" AND (" + BaseUtil.FieldUserCompanyId + " = 0 OR " + BaseUtil.FieldUserCompanyId + " = " + UserInfo.CompanyId + ")");
            }

            if (ValidateUtil.IsInt(departmentId))
            {
                //sb.Append(" AND " + BaseUtil.FieldDepartmentId + " = " + departmentId);
            }
            if (ValidateUtil.IsInt(userId))
            {
                //sb.Append(" AND " + BaseUtil.FieldUserId + " = " + userId);
            }
            //创建日期
            if (ValidateUtil.IsDateTime(startTime))
            {
                sb.Append(" AND " + BaseUtil.FieldCreateTime + " >= '" + startTime + "'");
            }
            if (ValidateUtil.IsDateTime(endTime))
            {
                sb.Append(" AND " + BaseUtil.FieldCreateTime + " <= DATEADD(s,-1,DATEADD(d,1,'" + endTime + "'))");
            }
            if (!source.IsNullOrEmpty())
            {
                source = dbHelper.SqlSafe(source);
                sb.Append(" AND " + BaseMessageSucceedEntity.FieldSource + " = N'" + source + "'");
            }
            if (!messageType.IsNullOrEmpty())
            {
                messageType = dbHelper.SqlSafe(messageType);
                sb.Append(" AND " + BaseMessageSucceedEntity.FieldMessageType + " = N'" + messageType + "'");
            }
            if (!recipient.IsNullOrEmpty())
            {
                recipient = dbHelper.SqlSafe(recipient);
                sb.Append(" AND " + BaseMessageSucceedEntity.FieldRecipient + " = N'" + recipient + "'");
            }
            if (!searchKey.IsNullOrEmpty())
            {
                searchKey = StringUtil.GetLikeSearchKey(dbHelper.SqlSafe(searchKey));
                sb.Append(" AND (" + BaseMessageSucceedEntity.FieldSubject + " LIKE N'%" + searchKey + "%' OR " + BaseMessageSucceedEntity.FieldBody + " LIKE N'%" + searchKey + "%')");
            }
            sb.Replace(" 1 = 1 AND ", " ");
            return GetDataTableByPage(out recordCount, pageNo, pageSize, sortExpression, sortDirection, CurrentTableName, sb.Return());
        }
        #endregion

        #region 获取总记录数
        /// <summary>
        /// 获取总记录数
        /// </summary>
        /// <param name="days">天数</param>
        /// <returns></returns>
        public string GetTotalCount(int days)
        {
            var sb = PoolUtil.StringBuilder.Get();
            sb.Append("SELECT COUNT(*) AS TotalCount FROM " + CurrentTableName + " WHERE (DATEADD(d, " + days + ", " + BaseMessageQueueEntity.FieldCreateTime + ") >= " + DbHelper.GetDbNow() + ")");
            return ExecuteScalar(sb.Return())?.ToString();
        }
        #endregion
    }
}
