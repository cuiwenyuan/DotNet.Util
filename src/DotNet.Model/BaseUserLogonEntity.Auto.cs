//-----------------------------------------------------------------------
// <copyright file="BaseUserLogonEntity.Auto.cs" company="DotNet">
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
    /// BaseUserLogonEntity
    /// 用户登录信息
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
    public partial class BaseUserLogonEntity : BaseEntity
    {
        /// <summary>
        /// 用户编号
        /// </summary>
        [FieldDescription("用户编号")]
        [Description("用户编号")]
        [Column(FieldUserId)]
        public int UserId { get; set; } = 0;

        /// <summary>
        /// 用户密码
        /// </summary>
        [FieldDescription("用户密码")]
        [Description("用户密码")]
        [Column(FieldUserPassword)]
        public string UserPassword { get; set; } = string.Empty;

        /// <summary>
        /// 单点登录标识
        /// </summary>
        [FieldDescription("单点登录标识")]
        [Description("单点登录标识")]
        [Column(FieldOpenId)]
        public string OpenId { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>
        /// 允许登录时间开始
        /// </summary>
        [FieldDescription("允许登录时间开始")]
        [Description("允许登录时间开始")]
        [Column(FieldAllowStartTime)]
        public DateTime? AllowStartTime { get; set; } = null;

        /// <summary>
        /// 允许登录时间结束
        /// </summary>
        [FieldDescription("允许登录时间结束")]
        [Description("允许登录时间结束")]
        [Column(FieldAllowEndTime)]
        public DateTime? AllowEndTime { get; set; } = null;

        /// <summary>
        /// 暂停用户开始日期
        /// </summary>
        [FieldDescription("暂停用户开始日期")]
        [Description("暂停用户开始日期")]
        [Column(FieldLockStartTime)]
        public DateTime? LockStartTime { get; set; } = null;

        /// <summary>
        /// 暂停用户结束日期
        /// </summary>
        [FieldDescription("暂停用户结束日期")]
        [Description("暂停用户结束日期")]
        [Column(FieldLockEndTime)]
        public DateTime? LockEndTime { get; set; } = null;

        /// <summary>
        /// 第一次访问时间
        /// </summary>
        [FieldDescription("第一次访问时间")]
        [Description("第一次访问时间")]
        [Column(FieldFirstVisitTime)]
        public DateTime? FirstVisitTime { get; set; } = null;

        /// <summary>
        /// 上一次访问时间
        /// </summary>
        [FieldDescription("上一次访问时间")]
        [Description("上一次访问时间")]
        [Column(FieldPreviousVisitTime)]
        public DateTime? PreviousVisitTime { get; set; } = null;

        /// <summary>
        /// 最后访问时间
        /// </summary>
        [FieldDescription("最后访问时间")]
        [Description("最后访问时间")]
        [Column(FieldLastVisitTime)]
        public DateTime? LastVisitTime { get; set; } = null;

        /// <summary>
        /// 最后修改密码日期
        /// </summary>
        [FieldDescription("最后修改密码日期")]
        [Description("最后修改密码日期")]
        [Column(FieldChangePasswordTime)]
        public DateTime? ChangePasswordTime { get; set; } = null;

        /// <summary>
        /// 登录次数
        /// </summary>
        [FieldDescription("登录次数")]
        [Description("登录次数")]
        [Column(FieldLogonCount)]
        public int LogonCount { get; set; } = 0;

        /// <summary>
        /// 是否并发用户
        /// </summary>
        [FieldDescription("是否并发用户")]
        [Description("是否并发用户")]
        [Column(FieldConcurrentUser)]
        public int ConcurrentUser { get; set; } = 0;

        /// <summary>
        /// 展示次数
        /// </summary>
        [FieldDescription("展示次数")]
        [Description("展示次数")]
        [Column(FieldShowCount)]
        public int ShowCount { get; set; } = 0;

        /// <summary>
        /// 密码连续错误次数
        /// </summary>
        [FieldDescription("密码连续错误次数")]
        [Description("密码连续错误次数")]
        [Column(FieldPasswordErrorCount)]
        public int PasswordErrorCount { get; set; } = 0;

        /// <summary>
        /// 在线状态
        /// </summary>
        [FieldDescription("在线状态")]
        [Description("在线状态")]
        [Column(FieldUserOnline)]
        public int UserOnline { get; set; } = 0;

        /// <summary>
        /// IP访问限制
        /// </summary>
        [FieldDescription("IP访问限制")]
        [Description("IP访问限制")]
        [Column(FieldCheckIpAddress)]
        public int CheckIpAddress { get; set; } = 0;

        /// <summary>
        /// 验证码
        /// </summary>
        [FieldDescription("验证码")]
        [Description("验证码")]
        [Column(FieldVerificationCode)]
        public string VerificationCode { get; set; } = string.Empty;

        /// <summary>
        /// 登录IP地址
        /// </summary>
        [FieldDescription("登录IP地址")]
        [Description("登录IP地址")]
        [Column(FieldIpAddress)]
        public string IpAddress { get; set; } = string.Empty;

        /// <summary>
        /// 登录MAC地址
        /// </summary>
        [FieldDescription("登录MAC地址")]
        [Description("登录MAC地址")]
        [Column(FieldMacAddress)]
        public string MacAddress { get; set; } = string.Empty;

        /// <summary>
        /// 密码提示问题
        /// </summary>
        [FieldDescription("密码提示问题")]
        [Description("密码提示问题")]
        [Column(FieldQuestion)]
        public string Question { get; set; } = string.Empty;

        /// <summary>
        /// 密码提示答案
        /// </summary>
        [FieldDescription("密码提示答案")]
        [Description("密码提示答案")]
        [Column(FieldAnswerQuestion)]
        public string AnswerQuestion { get; set; } = string.Empty;

        /// <summary>
        /// 密码加盐
        /// </summary>
        [FieldDescription("密码加盐")]
        [Description("密码加盐")]
        [Column(FieldSalt)]
        public string Salt { get; set; } = string.Empty;

        /// <summary>
        /// OpenId过期时间
        /// </summary>
        [FieldDescription("OpenId过期时间")]
        [Description("OpenId过期时间")]
        [Column(FieldOpenIdTimeoutTime)]
        public DateTime? OpenIdTimeoutTime { get; set; } = null;

        /// <summary>
        /// 子系统编码
        /// </summary>
        [FieldDescription("子系统编码")]
        [Description("子系统编码")]
        [Column(FieldSystemCode)]
        public string SystemCode { get; set; } = string.Empty;

        /// <summary>
        /// IP地址所在位置名称
        /// </summary>
        [FieldDescription("IP地址所在位置名称")]
        [Description("IP地址所在位置名称")]
        [Column(FieldIpAddressName)]
        public string IpAddressName { get; set; } = string.Empty;

        /// <summary>
        /// 密码强度
        /// </summary>
        [FieldDescription("密码强度")]
        [Description("密码强度")]
        [Column(FieldPasswordStrength)]
        public int? PasswordStrength { get; set; } = null;

        /// <summary>
        /// 电脑名
        /// </summary>
        [FieldDescription("电脑名")]
        [Description("电脑名")]
        [Column(FieldComputerName)]
        public string ComputerName { get; set; } = string.Empty;

        /// <summary>
        /// 是否需要修改密码
        /// </summary>
        [FieldDescription("是否需要修改密码")]
        [Description("是否需要修改密码")]
        [Column(FieldNeedModifyPassword)]
        public int NeedModifyPassword { get; set; } = 0;

        /// <summary>
        /// 从数据行读取
        /// </summary>
        /// <param name="dr">数据行</param>
        protected override BaseEntity GetFrom(IDataRow dr)
        {
            GetFromExtend(dr);
            GetBase(dr);
            if (dr.TryGetInt32(FieldUserId, out var mappedFieldUserId))
            {
                UserId = mappedFieldUserId;
            }
            if (dr.TryGetString(FieldUserPassword, out var mappedFieldUserPassword))
            {
                UserPassword = mappedFieldUserPassword;
            }
            if (dr.TryGetString(FieldOpenId, out var mappedFieldOpenId))
            {
                OpenId = mappedFieldOpenId;
            }
            if (dr.TryGetNullableDateTime(FieldAllowStartTime, out var mappedFieldAllowStartTime))
            {
                AllowStartTime = mappedFieldAllowStartTime;
            }
            if (dr.TryGetNullableDateTime(FieldAllowEndTime, out var mappedFieldAllowEndTime))
            {
                AllowEndTime = mappedFieldAllowEndTime;
            }
            if (dr.TryGetNullableDateTime(FieldLockStartTime, out var mappedFieldLockStartTime))
            {
                LockStartTime = mappedFieldLockStartTime;
            }
            if (dr.TryGetNullableDateTime(FieldLockEndTime, out var mappedFieldLockEndTime))
            {
                LockEndTime = mappedFieldLockEndTime;
            }
            if (dr.TryGetNullableDateTime(FieldFirstVisitTime, out var mappedFieldFirstVisitTime))
            {
                FirstVisitTime = mappedFieldFirstVisitTime;
            }
            if (dr.TryGetNullableDateTime(FieldPreviousVisitTime, out var mappedFieldPreviousVisitTime))
            {
                PreviousVisitTime = mappedFieldPreviousVisitTime;
            }
            if (dr.TryGetNullableDateTime(FieldLastVisitTime, out var mappedFieldLastVisitTime))
            {
                LastVisitTime = mappedFieldLastVisitTime;
            }
            if (dr.TryGetNullableDateTime(FieldChangePasswordTime, out var mappedFieldChangePasswordTime))
            {
                ChangePasswordTime = mappedFieldChangePasswordTime;
            }
            if (dr.TryGetInt32(FieldLogonCount, out var mappedFieldLogonCount))
            {
                LogonCount = mappedFieldLogonCount;
            }
            if (dr.TryGetInt32(FieldConcurrentUser, out var mappedFieldConcurrentUser))
            {
                ConcurrentUser = mappedFieldConcurrentUser;
            }
            if (dr.TryGetInt32(FieldShowCount, out var mappedFieldShowCount))
            {
                ShowCount = mappedFieldShowCount;
            }
            if (dr.TryGetInt32(FieldPasswordErrorCount, out var mappedFieldPasswordErrorCount))
            {
                PasswordErrorCount = mappedFieldPasswordErrorCount;
            }
            if (dr.TryGetInt32(FieldUserOnline, out var mappedFieldUserOnline))
            {
                UserOnline = mappedFieldUserOnline;
            }
            if (dr.TryGetInt32(FieldCheckIpAddress, out var mappedFieldCheckIpAddress))
            {
                CheckIpAddress = mappedFieldCheckIpAddress;
            }
            if (dr.TryGetString(FieldVerificationCode, out var mappedFieldVerificationCode))
            {
                VerificationCode = mappedFieldVerificationCode;
            }
            if (dr.TryGetString(FieldIpAddress, out var mappedFieldIpAddress))
            {
                IpAddress = mappedFieldIpAddress;
            }
            if (dr.TryGetString(FieldMacAddress, out var mappedFieldMacAddress))
            {
                MacAddress = mappedFieldMacAddress;
            }
            if (dr.TryGetString(FieldQuestion, out var mappedFieldQuestion))
            {
                Question = mappedFieldQuestion;
            }
            if (dr.TryGetString(FieldAnswerQuestion, out var mappedFieldAnswerQuestion))
            {
                AnswerQuestion = mappedFieldAnswerQuestion;
            }
            if (dr.TryGetString(FieldSalt, out var mappedFieldSalt))
            {
                Salt = mappedFieldSalt;
            }
            if (dr.TryGetNullableDateTime(FieldOpenIdTimeoutTime, out var mappedFieldOpenIdTimeoutTime))
            {
                OpenIdTimeoutTime = mappedFieldOpenIdTimeoutTime;
            }
            if (dr.TryGetString(FieldSystemCode, out var mappedFieldSystemCode))
            {
                SystemCode = mappedFieldSystemCode;
            }
            if (dr.TryGetString(FieldIpAddressName, out var mappedFieldIpAddressName))
            {
                IpAddressName = mappedFieldIpAddressName;
            }
            if (dr.TryGetNullableByte(FieldPasswordStrength, out var mappedFieldPasswordStrength))
            {
                PasswordStrength = mappedFieldPasswordStrength;
            }
            if (dr.TryGetString(FieldComputerName, out var mappedFieldComputerName))
            {
                ComputerName = mappedFieldComputerName;
            }
            if (dr.TryGetInt32(FieldNeedModifyPassword, out var mappedFieldNeedModifyPassword))
            {
                NeedModifyPassword = mappedFieldNeedModifyPassword;
            }
            return this;
        }

        ///<summary>
        /// 用户登录信息
        ///</summary>
        [FieldDescription("用户登录信息")]
        public const string CurrentTableName = "BaseUserLogon";

        ///<summary>
        /// 表名
        ///</summary>
        public const string CurrentTableDescription = "用户登录信息";

        ///<summary>
        /// 用户编号
        ///</summary>
        public const string FieldUserId = "UserId";

        ///<summary>
        /// 用户密码
        ///</summary>
        public const string FieldUserPassword = "UserPassword";

        ///<summary>
        /// 单点登录标识
        ///</summary>
        public const string FieldOpenId = "OpenId";

        ///<summary>
        /// 允许登录时间开始
        ///</summary>
        public const string FieldAllowStartTime = "AllowStartTime";

        ///<summary>
        /// 允许登录时间结束
        ///</summary>
        public const string FieldAllowEndTime = "AllowEndTime";

        ///<summary>
        /// 暂停用户开始日期
        ///</summary>
        public const string FieldLockStartTime = "LockStartTime";

        ///<summary>
        /// 暂停用户结束日期
        ///</summary>
        public const string FieldLockEndTime = "LockEndTime";

        ///<summary>
        /// 第一次访问时间
        ///</summary>
        public const string FieldFirstVisitTime = "FirstVisitTime";

        ///<summary>
        /// 上一次访问时间
        ///</summary>
        public const string FieldPreviousVisitTime = "PreviousVisitTime";

        ///<summary>
        /// 最后访问时间
        ///</summary>
        public const string FieldLastVisitTime = "LastVisitTime";

        ///<summary>
        /// 最后修改密码日期
        ///</summary>
        public const string FieldChangePasswordTime = "ChangePasswordTime";

        ///<summary>
        /// 登录次数
        ///</summary>
        public const string FieldLogonCount = "LogonCount";

        ///<summary>
        /// 是否并发用户
        ///</summary>
        public const string FieldConcurrentUser = "ConcurrentUser";

        ///<summary>
        /// 展示次数
        ///</summary>
        public const string FieldShowCount = "ShowCount";

        ///<summary>
        /// 密码连续错误次数
        ///</summary>
        public const string FieldPasswordErrorCount = "PasswordErrorCount";

        ///<summary>
        /// 在线状态
        ///</summary>
        public const string FieldUserOnline = "UserOnline";

        ///<summary>
        /// IP访问限制
        ///</summary>
        public const string FieldCheckIpAddress = "CheckIpAddress";

        ///<summary>
        /// 验证码
        ///</summary>
        public const string FieldVerificationCode = "VerificationCode";

        ///<summary>
        /// 登录IP地址
        ///</summary>
        public const string FieldIpAddress = "IpAddress";

        ///<summary>
        /// 登录MAC地址
        ///</summary>
        public const string FieldMacAddress = "MacAddress";

        ///<summary>
        /// 密码提示问题
        ///</summary>
        public const string FieldQuestion = "Question";

        ///<summary>
        /// 密码提示答案
        ///</summary>
        public const string FieldAnswerQuestion = "AnswerQuestion";

        ///<summary>
        /// 密码加盐
        ///</summary>
        public const string FieldSalt = "Salt";

        ///<summary>
        /// OpenId过期时间
        ///</summary>
        public const string FieldOpenIdTimeoutTime = "OpenIdTimeoutTime";

        ///<summary>
        /// 子系统编码
        ///</summary>
        public const string FieldSystemCode = "SystemCode";

        ///<summary>
        /// IP地址所在位置名称
        ///</summary>
        public const string FieldIpAddressName = "IpAddressName";

        ///<summary>
        /// 密码强度
        ///</summary>
        public const string FieldPasswordStrength = "PasswordStrength";

        ///<summary>
        /// 电脑名
        ///</summary>
        public const string FieldComputerName = "ComputerName";

        ///<summary>
        /// 是否需要修改密码
        ///</summary>
        public const string FieldNeedModifyPassword = "NeedModifyPassword";
    }
}
