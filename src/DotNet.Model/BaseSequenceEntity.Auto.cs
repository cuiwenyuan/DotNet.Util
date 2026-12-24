//-----------------------------------------------------------------------
// <copyright file="BaseSequenceEntity.Auto.cs" company="DotNet">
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
    /// BaseSequenceEntity
    /// 序列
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
    public partial class BaseSequenceEntity : BaseEntity
    {
        /// <summary>
        /// 名称
        /// </summary>
        [FieldDescription("名称")]
        [Description("名称")]
        [Column(FieldName)]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 前缀
        /// </summary>
        [FieldDescription("前缀")]
        [Description("前缀")]
        [Column(FieldPrefix)]
        public string Prefix { get; set; } = string.Empty;

        /// <summary>
        /// 分隔符
        /// </summary>
        [FieldDescription("分隔符")]
        [Description("分隔符")]
        [Column(FieldDelimiter)]
        public string Delimiter { get; set; } = string.Empty;

        /// <summary>
        /// 升序序列
        /// </summary>
        [FieldDescription("升序序列")]
        [Description("升序序列")]
        [Column(FieldSequence)]
        public int Sequence { get; set; } = 10000000;

        /// <summary>
        /// 倒序序列
        /// </summary>
        [FieldDescription("倒序序列")]
        [Description("倒序序列")]
        [Column(FieldReduction)]
        public int Reduction { get; set; } = 9999999;

        /// <summary>
        /// 步长
        /// </summary>
        [FieldDescription("步长")]
        [Description("步长")]
        [Column(FieldStep)]
        public int Step { get; set; } = 1;

        /// <summary>
        /// 是否显示
        /// </summary>
        [FieldDescription("是否显示")]
        [Description("是否显示")]
        [Column(FieldIsVisible)]
        public int IsVisible { get; set; } = 1;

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
            if (dr.TryGetString(FieldName, out var mappedFieldName))
            {
                Name = mappedFieldName;
            }
            if (dr.TryGetString(FieldPrefix, out var mappedFieldPrefix))
            {
                Prefix = mappedFieldPrefix;
            }
            if (dr.TryGetString(FieldDelimiter, out var mappedFieldDelimiter))
            {
                Delimiter = mappedFieldDelimiter;
            }
            if (dr.TryGetInt32(FieldSequence, out var mappedFieldSequence))
            {
                Sequence = mappedFieldSequence;
            }
            if (dr.TryGetInt32(FieldReduction, out var mappedFieldReduction))
            {
                Reduction = mappedFieldReduction;
            }
            if (dr.TryGetInt32(FieldStep, out var mappedFieldStep))
            {
                Step = mappedFieldStep;
            }
            if (dr.TryGetInt32(FieldIsVisible, out var mappedFieldIsVisible))
            {
                IsVisible = mappedFieldIsVisible;
            }
            if (dr.TryGetString(FieldDescription, out var mappedFieldDescription))
            {
                Description = mappedFieldDescription;
            }
            return this;
        }

        ///<summary>
        /// 序列
        ///</summary>
        [FieldDescription("序列")]
        public const string CurrentTableName = "BaseSequence";

        ///<summary>
        /// 表名
        ///</summary>
        public const string CurrentTableDescription = "序列";

        ///<summary>
        /// 名称
        ///</summary>
        public const string FieldName = "Name";

        ///<summary>
        /// 前缀
        ///</summary>
        public const string FieldPrefix = "Prefix";

        ///<summary>
        /// 分隔符
        ///</summary>
        public const string FieldDelimiter = "Delimiter";

        ///<summary>
        /// 升序序列
        ///</summary>
        public const string FieldSequence = "Sequence";

        ///<summary>
        /// 倒序序列
        ///</summary>
        public const string FieldReduction = "Reduction";

        ///<summary>
        /// 步长
        ///</summary>
        public const string FieldStep = "Step";

        ///<summary>
        /// 是否显示
        ///</summary>
        public const string FieldIsVisible = "IsVisible";

        ///<summary>
        /// 描述
        ///</summary>
        public const string FieldDescription = "Description";
    }
}
