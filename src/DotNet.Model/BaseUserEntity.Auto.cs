//-----------------------------------------------------------------------
// <copyright file="BaseUserEntity.Auto.cs" company="DotNet">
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
    /// BaseUserEntity
    /// 用户账号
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
    public partial class BaseUserEntity : BaseEntity
    {
        /// <summary>
        /// 来源
        /// </summary>
        [FieldDescription("来源")]
        [Description("来源")]
        [Column(FieldUserFrom)]
        public string UserFrom { get; set; } = string.Empty;

        /// <summary>
        /// 用户名
        /// </summary>
        [FieldDescription("用户名")]
        [Description("用户名")]
        [Column(FieldUserName)]
        public string UserName { get; set; } = string.Empty;

        /// <summary>
        /// 姓名
        /// </summary>
        [FieldDescription("姓名")]
        [Description("姓名")]
        [Column(FieldRealName)]
        public string RealName { get; set; } = string.Empty;

        /// <summary>
        /// 呢称
        /// </summary>
        [FieldDescription("呢称")]
        [Description("呢称")]
        [Column(FieldNickName)]
        public string NickName { get; set; } = string.Empty;

        /// <summary>
        /// 头像
        /// </summary>
        [FieldDescription("头像")]
        [Description("头像")]
        [Column(FieldAvatarUrl)]
        public string AvatarUrl { get; set; } = string.Empty;

        /// <summary>
        /// 编号
        /// </summary>
        [FieldDescription("编号")]
        [Description("编号")]
        [Column(FieldCode)]
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// 工号
        /// </summary>
        [FieldDescription("工号")]
        [Description("工号")]
        [Column(FieldEmployeeNumber)]
        public string EmployeeNumber { get; set; } = string.Empty;

        /// <summary>
        /// 身份证号码
        /// </summary>
        [FieldDescription("身份证号码")]
        [Description("身份证号码")]
        [Column(FieldIdCard)]
        public string IdCard { get; set; } = string.Empty;

        /// <summary>
        /// 快速查询
        /// </summary>
        [FieldDescription("快速查询")]
        [Description("快速查询")]
        [Column(FieldQuickQuery)]
        public string QuickQuery { get; set; } = string.Empty;

        /// <summary>
        /// 简拼
        /// </summary>
        [FieldDescription("简拼")]
        [Description("简拼")]
        [Column(FieldSimpleSpelling)]
        public string SimpleSpelling { get; set; } = string.Empty;

        /// <summary>
        /// 公司主键
        /// </summary>
        [FieldDescription("公司主键")]
        [Description("公司主键")]
        [Column(FieldCompanyId)]
        public int CompanyId { get; set; } = 0;

        /// <summary>
        /// 公司编码
        /// </summary>
        [FieldDescription("公司编码")]
        [Description("公司编码")]
        [Column(FieldCompanyCode)]
        public string CompanyCode { get; set; } = string.Empty;

        /// <summary>
        /// 公司名称
        /// </summary>
        [FieldDescription("公司名称")]
        [Description("公司名称")]
        [Column(FieldCompanyName)]
        public string CompanyName { get; set; } = string.Empty;

        /// <summary>
        /// 分支机构主键
        /// </summary>
        [FieldDescription("分支机构主键")]
        [Description("分支机构主键")]
        [Column(FieldSubCompanyId)]
        public int SubCompanyId { get; set; } = 0;

        /// <summary>
        /// 分支机构名称
        /// </summary>
        [FieldDescription("分支机构名称")]
        [Description("分支机构名称")]
        [Column(FieldSubCompanyName)]
        public string SubCompanyName { get; set; } = string.Empty;

        /// <summary>
        /// 部门主键
        /// </summary>
        [FieldDescription("部门主键")]
        [Description("部门主键")]
        [Column(FieldDepartmentId)]
        public int DepartmentId { get; set; } = 0;

        /// <summary>
        /// 部门名称
        /// </summary>
        [FieldDescription("部门名称")]
        [Description("部门名称")]
        [Column(FieldDepartmentName)]
        public string DepartmentName { get; set; } = string.Empty;

        /// <summary>
        /// 子部门主键
        /// </summary>
        [FieldDescription("子部门主键")]
        [Description("子部门主键")]
        [Column(FieldSubDepartmentId)]
        public int SubDepartmentId { get; set; } = 0;

        /// <summary>
        /// 子部门名称
        /// </summary>
        [FieldDescription("子部门名称")]
        [Description("子部门名称")]
        [Column(FieldSubDepartmentName)]
        public string SubDepartmentName { get; set; } = string.Empty;

        /// <summary>
        /// 工作组主键
        /// </summary>
        [FieldDescription("工作组主键")]
        [Description("工作组主键")]
        [Column(FieldWorkgroupId)]
        public int WorkgroupId { get; set; } = 0;

        /// <summary>
        /// 工作组名称
        /// </summary>
        [FieldDescription("工作组名称")]
        [Description("工作组名称")]
        [Column(FieldWorkgroupName)]
        public string WorkgroupName { get; set; } = string.Empty;

        /// <summary>
        /// 工作行业
        /// </summary>
        [FieldDescription("工作行业")]
        [Description("工作行业")]
        [Column(FieldWorkCategory)]
        public string WorkCategory { get; set; } = string.Empty;

        /// <summary>
        /// 安全级别
        /// </summary>
        [FieldDescription("安全级别")]
        [Description("安全级别")]
        [Column(FieldSecurityLevel)]
        public int SecurityLevel { get; set; } = 0;

        /// <summary>
        /// 职称、职位
        /// </summary>
        [FieldDescription("职称、职位")]
        [Description("职称、职位")]
        [Column(FieldTitle)]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// 岗位
        /// </summary>
        [FieldDescription("岗位")]
        [Description("岗位")]
        [Column(FieldDuty)]
        public string Duty { get; set; } = string.Empty;

        /// <summary>
        /// 语言
        /// </summary>
        [FieldDescription("语言")]
        [Description("语言")]
        [Column(FieldLang)]
        public string Lang { get; set; } = "CN";

        /// <summary>
        /// 性别
        /// </summary>
        [FieldDescription("性别")]
        [Description("性别")]
        [Column(FieldGender)]
        public string Gender { get; set; } = string.Empty;

        /// <summary>
        /// 生日
        /// </summary>
        [FieldDescription("生日")]
        [Description("生日")]
        [Column(FieldBirthday)]
        public DateTime? Birthday { get; set; } = null;

        /// <summary>
        /// 积分
        /// </summary>
        [FieldDescription("积分")]
        [Description("积分")]
        [Column(FieldScore)]
        public int? Score { get; set; } = 0;

        /// <summary>
        /// 粉丝数量
        /// </summary>
        [FieldDescription("粉丝数量")]
        [Description("粉丝数量")]
        [Column(FieldFans)]
        public int? Fans { get; set; } = 0;

        /// <summary>
        /// 家庭住址
        /// </summary>
        [FieldDescription("家庭住址")]
        [Description("家庭住址")]
        [Column(FieldHomeAddress)]
        public string HomeAddress { get; set; } = string.Empty;

        /// <summary>
        /// 个性签名
        /// </summary>
        [FieldDescription("个性签名")]
        [Description("个性签名")]
        [Column(FieldSignature)]
        public string Signature { get; set; } = string.Empty;

        /// <summary>
        /// 系统样式选择
        /// </summary>
        [FieldDescription("系统样式选择")]
        [Description("系统样式选择")]
        [Column(FieldTheme)]
        public string Theme { get; set; } = string.Empty;

        /// <summary>
        /// 是否员工
        /// </summary>
        [FieldDescription("是否员工")]
        [Description("是否员工")]
        [Column(FieldIsStaff)]
        public int IsStaff { get; set; } = 0;

        /// <summary>
        /// 是否显示
        /// </summary>
        [FieldDescription("是否显示")]
        [Description("是否显示")]
        [Column(FieldIsVisible)]
        public int IsVisible { get; set; } = 1;

        /// <summary>
        /// 国家
        /// </summary>
        [FieldDescription("国家")]
        [Description("国家")]
        [Column(FieldCountry)]
        public string Country { get; set; } = string.Empty;

        /// <summary>
        /// 州
        /// </summary>
        [FieldDescription("州")]
        [Description("州")]
        [Column(FieldState)]
        public string State { get; set; } = string.Empty;

        /// <summary>
        /// 省份
        /// </summary>
        [FieldDescription("省份")]
        [Description("省份")]
        [Column(FieldProvince)]
        public string Province { get; set; } = string.Empty;

        /// <summary>
        /// 城市
        /// </summary>
        [FieldDescription("城市")]
        [Description("城市")]
        [Column(FieldCity)]
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// 区域
        /// </summary>
        [FieldDescription("区域")]
        [Description("区域")]
        [Column(FieldDistrict)]
        public string District { get; set; } = string.Empty;

        /// <summary>
        /// 审核状态
        /// </summary>
        [FieldDescription("审核状态")]
        [Description("审核状态")]
        [Column(FieldAuditStatus)]
        public string AuditStatus { get; set; } = string.Empty;

        /// <summary>
        /// 经理用户编号
        /// </summary>
        [FieldDescription("经理用户编号")]
        [Description("经理用户编号")]
        [Column(FieldManagerUserId)]
        public int ManagerUserId { get; set; } = 0;

        /// <summary>
        /// 是否系统管理员
        /// </summary>
        [FieldDescription("是否系统管理员")]
        [Description("是否系统管理员")]
        [Column(FieldIsAdministrator)]
        public int IsAdministrator { get; set; } = 0;

        /// <summary>
        /// 是否检查余额
        /// </summary>
        [FieldDescription("是否检查余额")]
        [Description("是否检查余额")]
        [Column(FieldIsCheckBalance)]
        public int IsCheckBalance { get; set; } = 0;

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
            if (dr.TryGetString(FieldUserFrom, out var mappedFieldUserFrom))
            {
                UserFrom = mappedFieldUserFrom;
            }
            if (dr.TryGetString(FieldUserName, out var mappedFieldUserName))
            {
                UserName = mappedFieldUserName;
            }
            if (dr.TryGetString(FieldRealName, out var mappedFieldRealName))
            {
                RealName = mappedFieldRealName;
            }
            if (dr.TryGetString(FieldNickName, out var mappedFieldNickName))
            {
                NickName = mappedFieldNickName;
            }
            if (dr.TryGetString(FieldAvatarUrl, out var mappedFieldAvatarUrl))
            {
                AvatarUrl = mappedFieldAvatarUrl;
            }
            if (dr.TryGetString(FieldCode, out var mappedFieldCode))
            {
                Code = mappedFieldCode;
            }
            if (dr.TryGetString(FieldEmployeeNumber, out var mappedFieldEmployeeNumber))
            {
                EmployeeNumber = mappedFieldEmployeeNumber;
            }
            if (dr.TryGetString(FieldIdCard, out var mappedFieldIdCard))
            {
                IdCard = mappedFieldIdCard;
            }
            if (dr.TryGetString(FieldQuickQuery, out var mappedFieldQuickQuery))
            {
                QuickQuery = mappedFieldQuickQuery;
            }
            if (dr.TryGetString(FieldSimpleSpelling, out var mappedFieldSimpleSpelling))
            {
                SimpleSpelling = mappedFieldSimpleSpelling;
            }
            if (dr.TryGetInt32(FieldCompanyId, out var mappedFieldCompanyId))
            {
                CompanyId = mappedFieldCompanyId;
            }
            if (dr.TryGetString(FieldCompanyCode, out var mappedFieldCompanyCode))
            {
                CompanyCode = mappedFieldCompanyCode;
            }
            if (dr.TryGetString(FieldCompanyName, out var mappedFieldCompanyName))
            {
                CompanyName = mappedFieldCompanyName;
            }
            if (dr.TryGetInt32(FieldSubCompanyId, out var mappedFieldSubCompanyId))
            {
                SubCompanyId = mappedFieldSubCompanyId;
            }
            if (dr.TryGetString(FieldSubCompanyName, out var mappedFieldSubCompanyName))
            {
                SubCompanyName = mappedFieldSubCompanyName;
            }
            if (dr.TryGetInt32(FieldDepartmentId, out var mappedFieldDepartmentId))
            {
                DepartmentId = mappedFieldDepartmentId;
            }
            if (dr.TryGetString(FieldDepartmentName, out var mappedFieldDepartmentName))
            {
                DepartmentName = mappedFieldDepartmentName;
            }
            if (dr.TryGetInt32(FieldSubDepartmentId, out var mappedFieldSubDepartmentId))
            {
                SubDepartmentId = mappedFieldSubDepartmentId;
            }
            if (dr.TryGetString(FieldSubDepartmentName, out var mappedFieldSubDepartmentName))
            {
                SubDepartmentName = mappedFieldSubDepartmentName;
            }
            if (dr.TryGetInt32(FieldWorkgroupId, out var mappedFieldWorkgroupId))
            {
                WorkgroupId = mappedFieldWorkgroupId;
            }
            if (dr.TryGetString(FieldWorkgroupName, out var mappedFieldWorkgroupName))
            {
                WorkgroupName = mappedFieldWorkgroupName;
            }
            if (dr.TryGetString(FieldWorkCategory, out var mappedFieldWorkCategory))
            {
                WorkCategory = mappedFieldWorkCategory;
            }
            if (dr.TryGetInt32(FieldSecurityLevel, out var mappedFieldSecurityLevel))
            {
                SecurityLevel = mappedFieldSecurityLevel;
            }
            if (dr.TryGetString(FieldTitle, out var mappedFieldTitle))
            {
                Title = mappedFieldTitle;
            }
            if (dr.TryGetString(FieldDuty, out var mappedFieldDuty))
            {
                Duty = mappedFieldDuty;
            }
            if (dr.TryGetString(FieldLang, out var mappedFieldLang))
            {
                Lang = mappedFieldLang;
            }
            if (dr.TryGetString(FieldGender, out var mappedFieldGender))
            {
                Gender = mappedFieldGender;
            }
            if (dr.TryGetNullableDateTime(FieldBirthday, out var mappedFieldBirthday))
            {
                Birthday = mappedFieldBirthday;
            }
            if (dr.TryGetNullableInt32(FieldScore, out var mappedFieldScore))
            {
                Score = mappedFieldScore;
            }
            if (dr.TryGetNullableInt32(FieldFans, out var mappedFieldFans))
            {
                Fans = mappedFieldFans;
            }
            if (dr.TryGetString(FieldHomeAddress, out var mappedFieldHomeAddress))
            {
                HomeAddress = mappedFieldHomeAddress;
            }
            if (dr.TryGetString(FieldSignature, out var mappedFieldSignature))
            {
                Signature = mappedFieldSignature;
            }
            if (dr.TryGetString(FieldTheme, out var mappedFieldTheme))
            {
                Theme = mappedFieldTheme;
            }
            if (dr.TryGetInt32(FieldIsStaff, out var mappedFieldIsStaff))
            {
                IsStaff = mappedFieldIsStaff;
            }
            if (dr.TryGetInt32(FieldIsVisible, out var mappedFieldIsVisible))
            {
                IsVisible = mappedFieldIsVisible;
            }
            if (dr.TryGetString(FieldCountry, out var mappedFieldCountry))
            {
                Country = mappedFieldCountry;
            }
            if (dr.TryGetString(FieldState, out var mappedFieldState))
            {
                State = mappedFieldState;
            }
            if (dr.TryGetString(FieldProvince, out var mappedFieldProvince))
            {
                Province = mappedFieldProvince;
            }
            if (dr.TryGetString(FieldCity, out var mappedFieldCity))
            {
                City = mappedFieldCity;
            }
            if (dr.TryGetString(FieldDistrict, out var mappedFieldDistrict))
            {
                District = mappedFieldDistrict;
            }
            if (dr.TryGetString(FieldAuditStatus, out var mappedFieldAuditStatus))
            {
                AuditStatus = mappedFieldAuditStatus;
            }
            if (dr.TryGetInt32(FieldManagerUserId, out var mappedFieldManagerUserId))
            {
                ManagerUserId = mappedFieldManagerUserId;
            }
            if (dr.TryGetInt32(FieldIsAdministrator, out var mappedFieldIsAdministrator))
            {
                IsAdministrator = mappedFieldIsAdministrator;
            }
            if (dr.TryGetInt32(FieldIsCheckBalance, out var mappedFieldIsCheckBalance))
            {
                IsCheckBalance = mappedFieldIsCheckBalance;
            }
            if (dr.TryGetString(FieldDescription, out var mappedFieldDescription))
            {
                Description = mappedFieldDescription;
            }
            return this;
        }

        ///<summary>
        /// 用户账号
        ///</summary>
        [FieldDescription("用户账号")]
        public const string CurrentTableName = "BaseUser";

        ///<summary>
        /// 表名
        ///</summary>
        public const string CurrentTableDescription = "用户账号";

        ///<summary>
        /// 来源
        ///</summary>
        public const string FieldUserFrom = "UserFrom";

        ///<summary>
        /// 用户名
        ///</summary>
        public const string FieldUserName = "UserName";

        ///<summary>
        /// 姓名
        ///</summary>
        public const string FieldRealName = "RealName";

        ///<summary>
        /// 呢称
        ///</summary>
        public const string FieldNickName = "NickName";

        ///<summary>
        /// 头像
        ///</summary>
        public const string FieldAvatarUrl = "AvatarUrl";

        ///<summary>
        /// 编号
        ///</summary>
        public const string FieldCode = "Code";

        ///<summary>
        /// 工号
        ///</summary>
        public const string FieldEmployeeNumber = "EmployeeNumber";

        ///<summary>
        /// 身份证号码
        ///</summary>
        public const string FieldIdCard = "IdCard";

        ///<summary>
        /// 快速查询
        ///</summary>
        public const string FieldQuickQuery = "QuickQuery";

        ///<summary>
        /// 简拼
        ///</summary>
        public const string FieldSimpleSpelling = "SimpleSpelling";

        ///<summary>
        /// 公司主键
        ///</summary>
        public const string FieldCompanyId = "CompanyId";

        ///<summary>
        /// 公司编码
        ///</summary>
        public const string FieldCompanyCode = "CompanyCode";

        ///<summary>
        /// 公司名称
        ///</summary>
        public const string FieldCompanyName = "CompanyName";

        ///<summary>
        /// 分支机构主键
        ///</summary>
        public const string FieldSubCompanyId = "SubCompanyId";

        ///<summary>
        /// 分支机构名称
        ///</summary>
        public const string FieldSubCompanyName = "SubCompanyName";

        ///<summary>
        /// 部门主键
        ///</summary>
        public const string FieldDepartmentId = "DepartmentId";

        ///<summary>
        /// 部门名称
        ///</summary>
        public const string FieldDepartmentName = "DepartmentName";

        ///<summary>
        /// 子部门主键
        ///</summary>
        public const string FieldSubDepartmentId = "SubDepartmentId";

        ///<summary>
        /// 子部门名称
        ///</summary>
        public const string FieldSubDepartmentName = "SubDepartmentName";

        ///<summary>
        /// 工作组主键
        ///</summary>
        public const string FieldWorkgroupId = "WorkgroupId";

        ///<summary>
        /// 工作组名称
        ///</summary>
        public const string FieldWorkgroupName = "WorkgroupName";

        ///<summary>
        /// 工作行业
        ///</summary>
        public const string FieldWorkCategory = "WorkCategory";

        ///<summary>
        /// 安全级别
        ///</summary>
        public const string FieldSecurityLevel = "SecurityLevel";

        ///<summary>
        /// 职称、职位
        ///</summary>
        public const string FieldTitle = "Title";

        ///<summary>
        /// 岗位
        ///</summary>
        public const string FieldDuty = "Duty";

        ///<summary>
        /// 语言
        ///</summary>
        public const string FieldLang = "Lang";

        ///<summary>
        /// 性别
        ///</summary>
        public const string FieldGender = "Gender";

        ///<summary>
        /// 生日
        ///</summary>
        public const string FieldBirthday = "Birthday";

        ///<summary>
        /// 积分
        ///</summary>
        public const string FieldScore = "Score";

        ///<summary>
        /// 粉丝数量
        ///</summary>
        public const string FieldFans = "Fans";

        ///<summary>
        /// 家庭住址
        ///</summary>
        public const string FieldHomeAddress = "HomeAddress";

        ///<summary>
        /// 个性签名
        ///</summary>
        public const string FieldSignature = "Signature";

        ///<summary>
        /// 系统样式选择
        ///</summary>
        public const string FieldTheme = "Theme";

        ///<summary>
        /// 是否员工
        ///</summary>
        public const string FieldIsStaff = "IsStaff";

        ///<summary>
        /// 是否显示
        ///</summary>
        public const string FieldIsVisible = "IsVisible";

        ///<summary>
        /// 国家
        ///</summary>
        public const string FieldCountry = "Country";

        ///<summary>
        /// 州
        ///</summary>
        public const string FieldState = "State";

        ///<summary>
        /// 省份
        ///</summary>
        public const string FieldProvince = "Province";

        ///<summary>
        /// 城市
        ///</summary>
        public const string FieldCity = "City";

        ///<summary>
        /// 区域
        ///</summary>
        public const string FieldDistrict = "District";

        ///<summary>
        /// 审核状态
        ///</summary>
        public const string FieldAuditStatus = "AuditStatus";

        ///<summary>
        /// 经理用户编号
        ///</summary>
        public const string FieldManagerUserId = "ManagerUserId";

        ///<summary>
        /// 是否系统管理员
        ///</summary>
        public const string FieldIsAdministrator = "IsAdministrator";

        ///<summary>
        /// 是否检查余额
        ///</summary>
        public const string FieldIsCheckBalance = "IsCheckBalance";

        ///<summary>
        /// 描述
        ///</summary>
        public const string FieldDescription = "Description";
    }
}