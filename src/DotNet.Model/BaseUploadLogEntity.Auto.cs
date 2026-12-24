//-----------------------------------------------------------------------
// <copyright file="BaseUploadLogEntity.Auto.cs" company="DotNet">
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
    /// BaseUploadLogEntity
    /// 文件上传日志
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
    public partial class BaseUploadLogEntity : BaseEntity
    {
        /// <summary>
        /// 子系统编码
        /// </summary>
        [FieldDescription("子系统编码")]
        [Description("子系统编码")]
        [Column(FieldSystemCode)]
        public string SystemCode { get; set; } = "Base";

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
        /// 文件名
        /// </summary>
        [FieldDescription("文件名")]
        [Description("文件名")]
        [Column(FieldFileName)]
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// 文件扩展名
        /// </summary>
        [FieldDescription("文件扩展名")]
        [Description("文件扩展名")]
        [Column(FieldFileExtension)]
        public string FileExtension { get; set; } = string.Empty;

        /// <summary>
        /// 文件名
        /// </summary>
        [FieldDescription("文件名")]
        [Description("文件名")]
        [Column(FieldFilePath)]
        public string FilePath { get; set; } = string.Empty;

        /// <summary>
        /// 文件大小
        /// </summary>
        [FieldDescription("文件大小")]
        [Description("文件大小")]
        [Column(FieldFileSize)]
        public int? FileSize { get; set; } = null;

        /// <summary>
        /// 备注
        /// </summary>
        [FieldDescription("备注")]
        [Description("备注")]
        [Column(FieldRemark)]
        public string Remark { get; set; } = string.Empty;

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
            if (dr.TryGetInt32(FieldUserCompanyId, out var mappedFieldUserCompanyId))
            {
                UserCompanyId = mappedFieldUserCompanyId;
            }
            if (dr.TryGetInt32(FieldUserSubCompanyId, out var mappedFieldUserSubCompanyId))
            {
                UserSubCompanyId = mappedFieldUserSubCompanyId;
            }
            if (dr.TryGetString(FieldFileName, out var mappedFieldFileName))
            {
                FileName = mappedFieldFileName;
            }
            if (dr.TryGetString(FieldFileExtension, out var mappedFieldFileExtension))
            {
                FileExtension = mappedFieldFileExtension;
            }
            if (dr.TryGetString(FieldFilePath, out var mappedFieldFilePath))
            {
                FilePath = mappedFieldFilePath;
            }
            if (dr.TryGetNullableInt32(FieldFileSize, out var mappedFieldFileSize))
            {
                FileSize = mappedFieldFileSize;
            }
            if (dr.TryGetString(FieldRemark, out var mappedFieldRemark))
            {
                Remark = mappedFieldRemark;
            }
            return this;
        }

        ///<summary>
        /// 文件上传日志
        ///</summary>
        [FieldDescription("文件上传日志")]
        public const string CurrentTableName = "BaseUploadLog";

        ///<summary>
        /// 表名
        ///</summary>
        public const string CurrentTableDescription = "文件上传日志";

        ///<summary>
        /// 子系统编码
        ///</summary>
        public const string FieldSystemCode = "SystemCode";

        ///<summary>
        /// 公司编号
        ///</summary>
        public const string FieldUserCompanyId = "UserCompanyId";

        ///<summary>
        /// 子公司编号
        ///</summary>
        public const string FieldUserSubCompanyId = "UserSubCompanyId";

        ///<summary>
        /// 文件名
        ///</summary>
        public const string FieldFileName = "FileName";

        ///<summary>
        /// 文件扩展名
        ///</summary>
        public const string FieldFileExtension = "FileExtension";

        ///<summary>
        /// 文件名
        ///</summary>
        public const string FieldFilePath = "FilePath";

        ///<summary>
        /// 文件大小
        ///</summary>
        public const string FieldFileSize = "FileSize";

        ///<summary>
        /// 备注
        ///</summary>
        public const string FieldRemark = "Remark";
    }
}
