//-----------------------------------------------------------------------
// <copyright file="BaseOperationLogEntity.Auto.cs" company="DotNet">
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
    /// BaseOperationLogEntity
    /// 操作日志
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
    public partial class BaseOperationLogEntity : BaseEntity
    {
        /// <summary>
        /// 子系统编码
        /// </summary>
        [FieldDescription("子系统编码")]
        [Description("子系统编码")]
        [Column(FieldSystemCode)]
        public string SystemCode { get; set; } = "Base";

        /// <summary>
        /// 表名
        /// </summary>
        [FieldDescription("表名")]
        [Description("表名")]
        [Column(FieldTableName)]
        public string TableName { get; set; } = string.Empty;

        /// <summary>
        /// 表备注
        /// </summary>
        [FieldDescription("表备注")]
        [Description("表备注")]
        [Column(FieldTableDescription)]
        public string TableDescription { get; set; } = string.Empty;

        /// <summary>
        /// 操作类型
        /// </summary>
        [FieldDescription("操作类型")]
        [Description("操作类型")]
        [Column(FieldOperation)]
        public string Operation { get; set; } = string.Empty;

        /// <summary>
        /// 记录主键
        /// </summary>
        [FieldDescription("记录主键")]
        [Description("记录主键")]
        [Column(FieldRecordKey)]
        public string RecordKey { get; set; } = string.Empty;

        /// <summary>
        /// 从数据行读取
        /// </summary>
        /// <param name="dr">数据行</param>
        protected override BaseEntity GetFrom(IDataRow dr)
        {
            GetFromExtend(dr);
            GetBase(dr);
            if (dr.TryGetString(FieldSystemCode, out var mappedFieldSystemCode))
            {
                SystemCode = mappedFieldSystemCode;
            }
            if (dr.TryGetString(FieldTableName, out var mappedFieldTableName))
            {
                TableName = mappedFieldTableName;
            }
            if (dr.TryGetString(FieldTableDescription, out var mappedFieldTableDescription))
            {
                TableDescription = mappedFieldTableDescription;
            }
            if (dr.TryGetString(FieldOperation, out var mappedFieldOperation))
            {
                Operation = mappedFieldOperation;
            }
            if (dr.TryGetString(FieldRecordKey, out var mappedFieldRecordKey))
            {
                RecordKey = mappedFieldRecordKey;
            }
            return this;
        }

        ///<summary>
        /// 操作日志
        ///</summary>
        [FieldDescription("操作日志")]
        public const string CurrentTableName = "BaseOperationLog";

        ///<summary>
        /// 表名
        ///</summary>
        public const string CurrentTableDescription = "操作日志";

        ///<summary>
        /// 子系统编码
        ///</summary>
        public const string FieldSystemCode = "SystemCode";

        ///<summary>
        /// 表名
        ///</summary>
        public const string FieldTableName = "TableName";

        ///<summary>
        /// 表备注
        ///</summary>
        public const string FieldTableDescription = "TableDescription";

        ///<summary>
        /// 操作类型
        ///</summary>
        public const string FieldOperation = "Operation";

        ///<summary>
        /// 记录主键
        ///</summary>
        public const string FieldRecordKey = "RecordKey";
    }
}
