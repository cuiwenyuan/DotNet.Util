//-----------------------------------------------------------------------
// <copyright file="BaseMessageFailedEntity.Auto.cs" company="DotNet">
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
    /// BaseMessageFailedEntity
    /// 失败消息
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
    public partial class BaseMessageFailedEntity : BaseEntity
    {
        /// <summary>
        /// 公司编号
        /// </summary>
        [FieldDescription("公司编号")]
        [Description("公司编号")]
        [Column(FieldUserCompanyId)]
        public int UserCompanyId { get; set; } = 0;

        /// <summary>
        /// 子公司编号
        /// </summary>
        [FieldDescription("子公司编号")]
        [Description("子公司编号")]
        [Column(FieldUserSubCompanyId)]
        public int UserSubCompanyId { get; set; } = 0;

        /// <summary>
        /// 来源
        /// </summary>
        [FieldDescription("来源")]
        [Description("来源")]
        [Column(FieldSource)]
        public string Source { get; set; } = string.Empty;

        /// <summary>
        /// 消息类型
        /// </summary>
        [FieldDescription("消息类型")]
        [Description("消息类型")]
        [Column(FieldMessageType)]
        public string MessageType { get; set; } = "Email";

        /// <summary>
        /// 接收人
        /// </summary>
        [FieldDescription("接收人")]
        [Description("接收人")]
        [Column(FieldRecipient)]
        public string Recipient { get; set; } = string.Empty;

        /// <summary>
        /// 主题
        /// </summary>
        [FieldDescription("主题")]
        [Description("主题")]
        [Column(FieldSubject)]
        public string Subject { get; set; } = string.Empty;

        /// <summary>
        /// 正文内容
        /// </summary>
        [FieldDescription("正文内容")]
        [Description("正文内容")]
        [Column(FieldBody)]
        public string Body { get; set; } = string.Empty;

        /// <summary>
        /// 失败次数
        /// </summary>
        [FieldDescription("失败次数")]
        [Description("失败次数")]
        [Column(FieldFailCount)]
        public int? FailCount { get; set; } = 0;

        /// <summary>
        /// 错误信息
        /// </summary>
        [FieldDescription("错误信息")]
        [Description("错误信息")]
        [Column(FieldError)]
        public string Error { get; set; } = string.Empty;

        /// <summary>
        /// 从数据行读取
        /// </summary>
        /// <param name="dr">数据行</param>
        protected override BaseEntity GetFrom(IDataRow dr)
        {
            GetFromExtend(dr);
            GetBase(dr);
            if (dr.TryGetInt32(FieldUserCompanyId, out var mappedFieldUserCompanyId))
            {
                UserCompanyId = mappedFieldUserCompanyId;
            }
            if (dr.TryGetInt32(FieldUserSubCompanyId, out var mappedFieldUserSubCompanyId))
            {
                UserSubCompanyId = mappedFieldUserSubCompanyId;
            }
            if (dr.TryGetString(FieldSource, out var mappedFieldSource))
            {
                Source = mappedFieldSource;
            }
            if (dr.TryGetString(FieldMessageType, out var mappedFieldMessageType))
            {
                MessageType = mappedFieldMessageType;
            }
            if (dr.TryGetString(FieldRecipient, out var mappedFieldRecipient))
            {
                Recipient = mappedFieldRecipient;
            }
            if (dr.TryGetString(FieldSubject, out var mappedFieldSubject))
            {
                Subject = mappedFieldSubject;
            }
            if (dr.TryGetString(FieldBody, out var mappedFieldBody))
            {
                Body = mappedFieldBody;
            }
            if (dr.TryGetNullableInt32(FieldFailCount, out var mappedFieldFailCount))
            {
                FailCount = mappedFieldFailCount;
            }
            if (dr.TryGetString(FieldError, out var mappedFieldError))
            {
                Error = mappedFieldError;
            }
            return this;
        }

        ///<summary>
        /// 失败消息
        ///</summary>
        [FieldDescription("失败消息")]
        public const string CurrentTableName = "BaseMessageFailed";

        ///<summary>
        /// 表名
        ///</summary>
        public const string CurrentTableDescription = "失败消息";

        ///<summary>
        /// 公司编号
        ///</summary>
        public const string FieldUserCompanyId = "UserCompanyId";

        ///<summary>
        /// 子公司编号
        ///</summary>
        public const string FieldUserSubCompanyId = "UserSubCompanyId";

        ///<summary>
        /// 来源
        ///</summary>
        public const string FieldSource = "Source";

        ///<summary>
        /// 消息类型
        ///</summary>
        public const string FieldMessageType = "MessageType";

        ///<summary>
        /// 接收人
        ///</summary>
        public const string FieldRecipient = "Recipient";

        ///<summary>
        /// 主题
        ///</summary>
        public const string FieldSubject = "Subject";

        ///<summary>
        /// 正文内容
        ///</summary>
        public const string FieldBody = "Body";

        ///<summary>
        /// 失败次数
        ///</summary>
        public const string FieldFailCount = "FailCount";

        ///<summary>
        /// 错误信息
        ///</summary>
        public const string FieldError = "Error";
    }
}
