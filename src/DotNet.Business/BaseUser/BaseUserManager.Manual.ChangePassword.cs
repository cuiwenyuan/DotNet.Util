//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;

namespace DotNet.Business
{
    using Model;
    using Util;

    /// <summary>
    /// BaseUserManager
    /// 用户管理
    /// 
    /// 修改记录
    /// 
    ///		2016.05.20 版本：2.2 JiRiGaLa	修改时间等进行完善。
    ///		2015.12.09 版本：2.1 JiRiGaLa	修改用户密码，多一个userId参数，增加修改日志。
    ///		2015.01.19 版本：2.0 JiRiGaLa	用户修改密码的日志。
    ///		2011.10.17 版本：1.0 JiRiGaLa	主键整理。
    /// 
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2016.05.20</date>
    /// </author> 
    /// </summary>
    public partial class BaseUserManager : BaseManager
    {
        /// <summary>
        /// 更新密码
        /// </summary>
        /// <param name="userId">用户主键、方便外部系统调用，若能传递参数过来</param>
        /// <param name="oldPassword">原密码</param>
        /// <param name="newPassword">新密码</param>
        /// <returns>影响行数</returns>
        public virtual BaseUserInfo ChangePassword(string userId, string oldPassword, string newPassword)
        {
            #if DEBUG
                var milliStart = Environment.TickCount;
            #endif

            var encryptNewPassword = newPassword;

            BaseUserInfo userInfo = null;
            // 密码强度检查
            if (BaseSystemInfo.CheckPasswordStrength)
            {
                if (newPassword.IsNullOrEmpty())
                {
                    Status = Status.PasswordCanNotBeNull;
                    StatusCode = Status.PasswordCanNotBeNull.ToString();
                    return userInfo;
                }
            }
            // 判断输入原始密码是否正确
            // 修复 R15-10：原实现固定用 UserInfo.UserId 校验原密码，但更新条件用的是参数 userId；
            // 外部以其他用户身份改密（userId != 当前登录用户）时会校验错人的密码甚至越权修改。
            var targetUserId = !userId.IsNullOrEmpty() ? userId : UserInfo?.UserId.ToString();
            if (targetUserId.IsNullOrEmpty())
            {
                Status = Status.UserNotFound;
                StatusCode = Status.UserNotFound.ToString();
                return userInfo;
            }
            var entity = new BaseUserLogonManager(DbHelper, UserInfo).GetEntityByUserId(targetUserId);
            if (entity == null)
            {
                // 修复 R15-10：原实现未判空，用户不存在时下一行 entity.UserPassword 抛 NRE
                Status = Status.UserNotFound;
                StatusCode = Status.UserNotFound.ToString();
                return userInfo;
            }
            if (entity.UserPassword == null)
            {
                entity.UserPassword = string.Empty;
            }

            // 校验原密码是否正确（R9-1 双路径：新 PBKDF2 / 老 MD5 兼容）
            var oldPasswordOk = BaseSystemInfo.ServerEncryptPassword
                ? VerifyUserPassword(oldPassword, entity.UserPassword, entity.Salt, out _)
                : string.Equals(entity.UserPassword, oldPassword, StringComparison.OrdinalIgnoreCase);

            // 密码错误
            if (!oldPasswordOk)
            {
                Status = Status.OldPasswordError;
                StatusCode = Status.OldPasswordError.ToString();
                return userInfo;
            }
            // 对比是否最近2次用过这个密码
            if (BaseSystemInfo.CheckPasswordStrength)
            {
                /*
                int i = 0;
                BaseParameterManager manager = new BaseParameterManager(this.DbHelper, this.UserInfo);
                var dt = manager.GetDataTableParameterCode("User", this.UserInfo.Id, "Password");
                foreach (DataRow dr in dt.Rows)
                {
                    string parameter = dr[BaseParameterEntity.FieldParameterContent].ToString();
                    if (parameter.Equals(newPassword))
                    {
                        this.StatusCode = Status.PasswordCanNotBeRepeat.ToString();
                        return userInfo;
                    }
                    i++;
                    {
                        // 判断连续2个密码就是可以了
                        if (i > 2)
                        {
                            break;
                        }
                    }
                }
                */
            }
            
            // 更改密码，同时修改密码的修改时间，这里需要兼容多数据库
            if (BaseSystemInfo.ServerEncryptPassword && !newPassword.IsNullOrEmpty())
            {
                // R9-1 改用加盐 PBKDF2，盐内嵌于哈希字符串，Salt 列置空
                encryptNewPassword = SecretUtil.HashPassword(newPassword);
            }
            var sqlBuilder = new SqlBuilder(DbHelper);
            sqlBuilder.BeginUpdate(BaseUserLogonEntity.CurrentTableName);
            if (BaseSystemInfo.ServerEncryptPassword)
            {
                sqlBuilder.SetValue(BaseUserLogonEntity.FieldSalt, string.Empty);
            }
            // 宋彪：此处增加更新密码强度级别
            sqlBuilder.SetValue(BaseUserLogonEntity.FieldPasswordStrength, SecretUtil.GetUserPassWordRate(newPassword));
            sqlBuilder.SetValue(BaseUserLogonEntity.FieldUserPassword, encryptNewPassword);
            // 2015-08-04 吉日嘎拉 修改了密码后,把需要修改密码字段设置为 0
            sqlBuilder.SetValue(BaseUserLogonEntity.FieldNeedModifyPassword, 0);
            sqlBuilder.SetDbNow(BaseUserLogonEntity.FieldChangePasswordTime);
            sqlBuilder.SetDbNow(BaseUserLogonEntity.FieldUpdateTime);
            if (UserInfo != null)
            {
                sqlBuilder.SetValue(BaseUserLogonEntity.FieldUpdateUserId, UserInfo.UserId);
                sqlBuilder.SetValue(BaseUserLogonEntity.FieldUpdateBy, UserInfo.RealName);
            }
            sqlBuilder.SetWhere(BaseUserLogonEntity.FieldUserId, targetUserId);
            var result = sqlBuilder.EndUpdate();

            if (result == 1)
            {
                // 2015-12-09 吉日嘎拉 确认已经记录了修改密码日志
                // BaseLogonLogManager.AddLog(this.UserInfo, Status.ChangePassword.ToDescription()); 

                // 2015-12-09 吉日嘎拉 增加日志功能、谁什么时候设置了谁的密码？
                var baseChangeLogEntity = new BaseChangeLogEntity
                {
                    TableName = BaseUserLogonEntity.CurrentTableName,
                    TableDescription = CurrentTableDescription,
                    ColumnName = BaseUserLogonEntity.FieldUserPassword,
                    ColumnDescription = "用户密码",
                    RecordKey = targetUserId.ToString(),
                    NewValue = "修改密码"
                };
                new BaseChangeLogManager(UserInfo).Add(baseChangeLogEntity, true, false);

                /*
                // 若是强类型密码检查，那就保存密码修改历史，防止最近2-3次的密码相同的功能实现。
                if (BaseSystemInfo.CheckPasswordStrength)
                {
                    BaseParameterManager parameterManager = new BaseParameterManager(this.DbHelper, this.UserInfo);
                    BaseParameterEntity parameterEntity = new BaseParameterEntity();
                    parameterEntity.CategoryCode = "User";
                    parameterEntity.ParameterId = this.UserInfo.Id;
                    parameterEntity.ParameterCode = "Password";
                    parameterEntity.ParameterContent = newPassword;
                    parameterEntity.Deleted = 0;
                    parameterEntity.Enabled = true;
                    parameterManager.AddEntity(parameterEntity);
                }
                */
                
                // 修复 R15-10：UserInfo 为 null 时原实现抛 NRE
                if (UserInfo != null)
                {
                    userInfo = LogonByOpenId(UserInfo.OpenId, UserInfo.SystemCode).UserInfo;
                }
                // 同步处理其他系统的密码修改动作
                if (BaseSystemInfo.ServerEncryptPassword)
                {
                    // AfterChangePassword(this.UserInfo.Id, salt, oldPassword, newPassword);
                }
                // 修改密码成功，写入状态
                Status = Status.ChangePasswordOk;
                StatusCode = Status.ChangePasswordOk.ToString();
            }
            else
            {
                // 数据可能被删除
                Status = Status.ErrorDeleted;
                StatusCode = Status.ErrorDeleted.ToString();
            }

            return userInfo;
        }
    }
}