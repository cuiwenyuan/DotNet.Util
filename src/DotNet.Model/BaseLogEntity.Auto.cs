//-----------------------------------------------------------------------
// <copyright file="BaseLogEntity.Auto.cs" company="DotNet">
//     Copyright (c) 2026, All rights reserved.
// </copyright>
//-----------------------------------------------------------------------

using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;

namespace DotNet.Model
{
    using Util;

    /// <summary>
    /// BaseLogEntity
    /// 系统日志
    /// 
    /// 修改记录
    /// 
    /// 2022-10-23 版本：1.0 Troy.Cui 创建文件。
    /// 
    /// <author>
    ///     <name>Troy.Cui</name>
    ///     <date>2022-10-23</date>
    /// </author>
    /// </summary>
    [Table(CurrentTableName)]
    public partial class BaseLogEntity : BaseEntity
    {
        /// <summary>
        /// 公司主键
        /// </summary>
        [FieldDescription("公司主键")]
        [Description("公司主键")]
        [Column(FieldCompanyId)]
        public int CompanyId { get; set; } = 0;

        /// <summary>
        /// 用户主键
        /// </summary>
        [FieldDescription("用户主键")]
        [Description("用户主键")]
        [Column(FieldUserId)]
        public int UserId { get; set; } = 0;

        /// <summary>
        /// 用户名
        /// </summary>
        [FieldDescription("用户名")]
        [Description("用户名")]
        [Column(FieldUserName)]
        public string UserName { get; set; } = string.Empty;

        /// <summary>
        /// 用户姓名
        /// </summary>
        [FieldDescription("用户姓名")]
        [Description("用户姓名")]
        [Column(FieldRealName)]
        public string RealName { get; set; } = string.Empty;

        /// <summary>
        /// 服务
        /// </summary>
        [FieldDescription("服务")]
        [Description("服务")]
        [Column(FieldService)]
        public string Service { get; set; } = string.Empty;

        /// <summary>
        /// 任务
        /// </summary>
        [FieldDescription("任务")]
        [Description("任务")]
        [Column(FieldTaskId)]
        public string TaskId { get; set; } = string.Empty;

        /// <summary>
        /// 操作记录,添加,编辑,删除参数
        /// </summary>
        [FieldDescription("操作记录,添加,编辑,删除参数")]
        [Description("操作记录,添加,编辑,删除参数")]
        [Column(FieldParameters)]
        public string Parameters { get; set; } = string.Empty;

        /// <summary>
        /// IP地址
        /// </summary>
        [FieldDescription("IP地址")]
        [Description("IP地址")]
        [Column(FieldClientIp)]
        public string ClientIp { get; set; } = string.Empty;

        /// <summary>
        /// IP地址
        /// </summary>
        [FieldDescription("IP地址")]
        [Description("IP地址")]
        [Column(FieldServerIp)]
        public string ServerIp { get; set; } = string.Empty;

        /// <summary>
        /// 上一网络地址
        /// </summary>
        [FieldDescription("上一网络地址")]
        [Description("上一网络地址")]
        [Column(FieldUrlReferrer)]
        public string UrlReferrer { get; set; } = string.Empty;

        /// <summary>
        /// 网络地址
        /// </summary>
        [FieldDescription("网络地址")]
        [Description("网络地址")]
        [Column(FieldWebUrl)]
        public string WebUrl { get; set; } = string.Empty;

        /// <summary>
        /// 耗时
        /// </summary>
        [FieldDescription("耗时")]
        [Description("耗时")]
        [Column(FieldElapsedTicks)]
        public decimal? ElapsedTicks { get; set; } = 0;

        /// <summary>
        /// 开始时间
        /// </summary>
        [FieldDescription("开始时间")]
        [Description("开始时间")]
        [Column(FieldStartTime)]
        public DateTime? StartTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 描述
        /// </summary>
        [FieldDescription("描述")]
        [Description("描述")]
        [Column(FieldDescription)]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// 从数据行读取
        /// </summary>
        /// <param name="dr">数据行</param>
        protected override BaseEntity GetFrom(IDataRow dr)
        {
            GetFromExtend(dr);
            GetBase(dr);
            if (dr.TryGetInt32(FieldCompanyId, out var mappedFieldCompanyId))
            {
                CompanyId = mappedFieldCompanyId;
            }
            if (dr.TryGetInt32(FieldUserId, out var mappedFieldUserId))
            {
                UserId = mappedFieldUserId;
            }
            if (dr.TryGetString(FieldUserName, out var mappedFieldUserName))
            {
                UserName = mappedFieldUserName;
            }
            if (dr.TryGetString(FieldRealName, out var mappedFieldRealName))
            {
                RealName = mappedFieldRealName;
            }
            if (dr.TryGetString(FieldService, out var mappedFieldService))
            {
                Service = mappedFieldService;
            }
            if (dr.TryGetString(FieldTaskId, out var mappedFieldTaskId))
            {
                TaskId = mappedFieldTaskId;
            }
            if (dr.TryGetString(FieldParameters, out var mappedFieldParameters))
            {
                Parameters = mappedFieldParameters;
            }
            if (dr.TryGetString(FieldClientIp, out var mappedFieldClientIp))
            {
                ClientIp = mappedFieldClientIp;
            }
            if (dr.TryGetString(FieldServerIp, out var mappedFieldServerIp))
            {
                ServerIp = mappedFieldServerIp;
            }
            if (dr.TryGetString(FieldUrlReferrer, out var mappedFieldUrlReferrer))
            {
                UrlReferrer = mappedFieldUrlReferrer;
            }
            if (dr.TryGetString(FieldWebUrl, out var mappedFieldWebUrl))
            {
                WebUrl = mappedFieldWebUrl;
            }
            if (dr.TryGetNullableDecimal(FieldElapsedTicks, out var mappedFieldElapsedTicks))
            {
                ElapsedTicks = mappedFieldElapsedTicks;
            }
            if (dr.TryGetNullableDateTime(FieldStartTime, out var mappedFieldStartTime))
            {
                StartTime = mappedFieldStartTime;
            }
            if (dr.TryGetString(FieldDescription, out var mappedFieldDescription))
            {
                Description = mappedFieldDescription;
            }
            return this;
        }

        ///<summary>
        /// 系统日志
        ///</summary>
        [FieldDescription("系统日志")]
        public const string CurrentTableName = "BaseLog";

        ///<summary>
        /// 表名
        ///</summary>
        public const string CurrentTableDescription = "系统日志";

        ///<summary>
        /// 公司主键
        ///</summary>
        public const string FieldCompanyId = "CompanyId";

        ///<summary>
        /// 用户主键
        ///</summary>
        public const string FieldUserId = "UserId";

        ///<summary>
        /// 用户名
        ///</summary>
        public const string FieldUserName = "UserName";

        ///<summary>
        /// 用户姓名
        ///</summary>
        public const string FieldRealName = "RealName";

        ///<summary>
        /// 服务
        ///</summary>
        public const string FieldService = "Service";

        ///<summary>
        /// 任务
        ///</summary>
        public const string FieldTaskId = "TaskId";

        ///<summary>
        /// 操作记录,添加,编辑,删除参数
        ///</summary>
        public const string FieldParameters = "Parameters";

        ///<summary>
        /// IP地址
        ///</summary>
        public const string FieldClientIp = "ClientIp";

        ///<summary>
        /// IP地址
        ///</summary>
        public const string FieldServerIp = "ServerIp";

        ///<summary>
        /// 上一网络地址
        ///</summary>
        public const string FieldUrlReferrer = "UrlReferrer";

        ///<summary>
        /// 网络地址
        ///</summary>
        public const string FieldWebUrl = "WebUrl";

        ///<summary>
        /// 耗时
        ///</summary>
        public const string FieldElapsedTicks = "ElapsedTicks";

        ///<summary>
        /// 开始时间
        ///</summary>
        public const string FieldStartTime = "StartTime";

        ///<summary>
        /// 描述
        ///</summary>
        public const string FieldDescription = "Description";
    }
}