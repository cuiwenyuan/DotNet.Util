//-----------------------------------------------------------------------
// <copyright file="BaseCalendarEntity.Auto.cs" company="DotNet">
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
    /// BaseCalendarEntity
    /// 日历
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
    public partial class BaseCalendarEntity : BaseEntity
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
        /// 年度
        /// </summary>
        [FieldDescription("年度")]
        [Description("年度")]
        [Column(FieldFiscalYear)]
        public int? FiscalYear { get; set; } = null;

        /// <summary>
        /// 月份
        /// </summary>
        [FieldDescription("月份")]
        [Description("月份")]
        [Column(FieldFiscalMonth)]
        public int? FiscalMonth { get; set; } = null;

        /// <summary>
        /// 日
        /// </summary>
        [FieldDescription("日")]
        [Description("日")]
        [Column(FieldFiscalDay)]
        public int? FiscalDay { get; set; } = null;

        /// <summary>
        /// 操作日期
        /// </summary>
        [FieldDescription("操作日期")]
        [Description("操作日期")]
        [Column(FieldTransactionDate)]
        public DateTime? TransactionDate { get; set; } = DateTime.Now;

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
            if (dr.TryGetNullableInt32(FieldFiscalYear, out var mappedFieldFiscalYear))
            {
                FiscalYear = mappedFieldFiscalYear;
            }
            if (dr.TryGetNullableByte(FieldFiscalMonth, out var mappedFieldFiscalMonth))
            {
                FiscalMonth = mappedFieldFiscalMonth;
            }
            if (dr.TryGetNullableByte(FieldFiscalDay, out var mappedFieldFiscalDay))
            {
                FiscalDay = mappedFieldFiscalDay;
            }
            if (dr.TryGetNullableDateTime(FieldTransactionDate, out var mappedFieldTransactionDate))
            {
                TransactionDate = mappedFieldTransactionDate;
            }
            return this;
        }

        ///<summary>
        /// 日历
        ///</summary>
        [FieldDescription("日历")]
        public const string CurrentTableName = "BaseCalendar";

        ///<summary>
        /// 表名
        ///</summary>
        public const string CurrentTableDescription = "日历";

        ///<summary>
        /// 公司编号
        ///</summary>
        public const string FieldUserCompanyId = "UserCompanyId";

        ///<summary>
        /// 子公司编号
        ///</summary>
        public const string FieldUserSubCompanyId = "UserSubCompanyId";

        ///<summary>
        /// 年度
        ///</summary>
        public const string FieldFiscalYear = "FiscalYear";

        ///<summary>
        /// 月份
        ///</summary>
        public const string FieldFiscalMonth = "FiscalMonth";

        ///<summary>
        /// 日
        ///</summary>
        public const string FieldFiscalDay = "FiscalDay";

        ///<summary>
        /// 操作日期
        ///</summary>
        public const string FieldTransactionDate = "TransactionDate";
    }
}
