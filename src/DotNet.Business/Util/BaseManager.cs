//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;

namespace DotNet.Business
{
    using Model;
    using Util;

    /// <summary>
    ///	BaseManager
    /// 通用基类部分
    ///
    /// 总觉得自己写的程序不上档次，这些新技术也玩玩，也许做出来的东西更专业了。
    /// 修改记录
    ///
    ///		2012.02.04 版本：1.5 JiRiGaLa 文件进行分割，简化处理。
    ///		2010.06.23 版本：1.4 JiRiGaLa 删除简化了一些重复的函数功能。
    ///		2007.11.22 版本：1.3 JiRiGaLa 创建没有BaseSystemInfo的构造函数。
    ///		2007.11.20 版本：1.2 JiRiGaLa 完善有数据库连接、当前用户信息的构造函数、增加NonSerialized。
    ///		2007.11.15 版本：1.1 JiRiGaLa 设置 SetParameter 函数功能。
    ///		2007.08.01 版本：1.0 JiRiGaLa 提炼了最基础的方法部分、觉得这些是很有必要的方法。
    ///
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2012.02.04</date>
    /// </author>
    /// </summary>
    public partial class BaseManager : IBaseManager
    {
        /// <summary>
        /// 任务标识
        /// </summary>
        public string TaskId = string.Empty;

        /// <summary>
        /// 数据表主键，需要用单一字段做为主键，建议默认为Id字段
        /// </summary>
        public string PrimaryKey = "Id";

        /// <summary>
        /// 是否自增量？大并发数据主键生成需要用这个方法
        /// 不是所有的情况下，都是在进行插入操作的，也不都是有Id字段的
        /// </summary>
        public bool Identity = true;

        /// <summary>
        /// 插入数据时，是否需要返回主键
        /// 默认都是需要插入操作时都要返回主键的
        /// </summary>
        public bool ReturnId = true;

        /// <summary>
        /// 选取的字段
        /// </summary>
        public string SelectFields { get; set; } = "*";

        /// <summary>
        /// 当前表名
        /// </summary>
        public string CurrentTableName { get; set; }

        /// <summary>
        /// 当前表备注
        /// </summary>
        public string CurrentTableDescription { get; set; }

        /// <summary>
        /// 当前索引
        /// </summary>
        public string CurrentIndex { get; set; }

        /// <summary>
        /// 保护 dbHelper 惰性初始化的锁。
        /// 修复 P-9 放大器：原实现是 private static readonly，全进程所有 BaseManager 实例
        /// （含全部派生类）共用同一把锁，而锁内要执行 DbHelperFactory.Create()（实测 2 µs 反射），
        /// 高并发下构成全局串行点。dbHelper 是**实例**字段，用实例锁即可，
        /// 语义与原来的双检锁完全一致，只是把竞争范围从"全进程"收窄回"本实例"。
        /// 注意：本锁保护的是实例字段 dbHelper，所有派生类必须保持 dbHelper 为实例字段；
        /// 若将来把 dbHelper 改为 static，须同步把本锁改回 static，否则双检锁失效。
        /// </summary>
        private readonly object _locker = new Object();

        /// <summary>
        /// 当前的数据库连接
        /// </summary>
        protected IDbHelper dbHelper = null;
        /// <summary>
        /// 当前的数据库连接
        /// </summary>
        public IDbHelper DbHelper
        {
            set => dbHelper = value;
            get
            {
                if (dbHelper == null)
                {
                    lock (_locker)
                    {
                        if (dbHelper == null)
                        {
                            //dbHelper = DbHelperFactory.Create(BaseSystemInfo.UserCenterDbType, BaseSystemInfo.UserCenterReadDbConnection);
                            //Troy 20160521不要强制默认UserCenter，要读取当前的数据库
                            dbHelper = DbHelperFactory.Create();
                        }
                    }
                }
                return dbHelper;
            }
        }

        /// <summary>
        /// 用户信息
        /// </summary>
        protected BaseUserInfo UserInfo = null;

        /// <summary>
        /// 构造函数
        /// </summary>
        public BaseManager()
        {
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="dbHelper">数据库帮助接口</param>
        public BaseManager(IDbHelper dbHelper) : this()
        {
            DbHelper = dbHelper;
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="dbHelper">数据库帮助接口</param>
        /// <param name="userInfo">用户信息</param>
        public BaseManager(IDbHelper dbHelper, BaseUserInfo userInfo) : this()
        {
            DbHelper = dbHelper;
            UserInfo = userInfo;
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="dbHelper">数据库帮助接口</param>
        /// <param name="tableName">表名</param>
        public BaseManager(IDbHelper dbHelper, string tableName) : this()
        {
            DbHelper = dbHelper;
            CurrentTableName = tableName;
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="tableName">表名</param>
        public BaseManager(string tableName) : this()
        {
            CurrentTableName = tableName;
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="userInfo">用户信息</param>
        public BaseManager(BaseUserInfo userInfo) : this()
        {
            UserInfo = userInfo;
        }
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="userInfo">用户信息</param>
        /// <param name="tableName">表名</param>
        public BaseManager(BaseUserInfo userInfo, string tableName) : this()
        {
            UserInfo = userInfo;
            CurrentTableName = tableName;
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="dbHelper">数据库帮助接口</param>
        /// <param name="userInfo">用户信息</param>
        /// <param name="tableName">表名</param>
        public BaseManager(IDbHelper dbHelper, BaseUserInfo userInfo, string tableName) : this()
        {
            DbHelper = dbHelper;
            UserInfo = userInfo;
            CurrentTableName = tableName;
        }

        #region public void SetConnection(IDbHelper dbHelper)

        /// <summary>
        /// 设置数据库连接
        /// </summary>
        /// <param name="dbHelper">数据库帮助接口</param>
        public void SetConnection(IDbHelper dbHelper)
        {
            DbHelper = dbHelper;
        }

        #endregion

        #region public void SetConnection(BaseUserInfo userInfo)
        /// <summary>
        /// 设置当前用户
        /// </summary>
        /// <param name="userInfo">用户信息</param>
        public void SetConnection(BaseUserInfo userInfo)
        {
            UserInfo = userInfo;
        }
        #endregion

        #region public void SetConnection(IDbHelper dbHelper, BaseUserInfo userInfo)
        /// <summary>
        /// 设置数据库连接、当前用户
        /// </summary>
        /// <param name="dbHelper">数据库连接接口</param>
        /// <param name="userInfo">用户信息</param>
        public void SetConnection(IDbHelper dbHelper, BaseUserInfo userInfo)
        {
            SetConnection(dbHelper);
            UserInfo = userInfo;
        }
        #endregion

        #region public virtual void SetParameter(IDbHelper dbHelper)
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="dbHelper">数据库连接接口</param>
        public virtual void SetParameter(IDbHelper dbHelper)
        {
            DbHelper = dbHelper;
        }
        #endregion

        #region public virtual void SetParameter(BaseUserInfo userInfo)
        /// <summary>
        /// 设置参数
        /// </summary>
        /// <param name="userInfo">用户信息</param>
        public virtual void SetParameter(BaseUserInfo userInfo)
        {
            UserInfo = userInfo;
        }
        #endregion

        #region public virtual void SetParameter(IDbHelper dbHelper, BaseUserInfo userInfo)
        /// <summary>
        /// 设置参数
        /// </summary>
        /// <param name="dbHelper">数据库连接接口</param>
        /// <param name="userInfo">用户信息</param>
        public virtual void SetParameter(IDbHelper dbHelper, BaseUserInfo userInfo)
        {
            DbHelper = dbHelper;
            UserInfo = userInfo;
        }
        #endregion

        #region 新增和更新

        #region public virtual string Add<T>(T t, bool identity = true, bool returnId = true, string createIp = null)
        /// <summary>
        /// 添加, 这里可以人工干预，提高程序的性能
        /// </summary>
        /// <param name="t">泛型实体</param>
        /// <param name="identity">自增量方式，表主键是否采用自增的策略</param>
        /// <param name="returnId">返回主键，不返回程序允许速度会快，主要是为了主细表批量插入数据优化用的</param>
        /// <param name="createIp">创建IP</param>
        /// <returns>主键</returns>
        public virtual string Add<T>(T t, bool identity = true, bool returnId = true, string createIp = null)
        {
            Identity = identity;
            ReturnId = returnId;
            if (t is BaseEntity entity)
            {
                entity.Id = AddEntity(t, createIp: createIp).ToInt();
                return entity.Id.ToString();
            }
            else
            {
                return null;
            }
        }

        #endregion

        #region public virtual string AddOrUpdate<T>(T t, bool identity = true, bool returnId = true, string createIp = null)
        /// <summary>
        /// 添加或更新(主键是否为0)
        /// </summary>
        /// <param name="t">泛型实体</param>
        /// <param name="identity">自增量方式，表主键是否采用自增的策略</param>
        /// <param name="returnId">返回主键，不返回程序允许速度会快，主要是为了主细表批量插入数据优化用的</param>
        /// <param name="createIp">创建IP</param>
        /// <returns>主键</returns>
        public virtual string AddOrUpdate<T>(T t, bool identity = true, bool returnId = true, string createIp = null)
        {
            Identity = identity;
            ReturnId = returnId;
            if (t is BaseEntity entity)
            {
                if (entity.Id == 0)
                {
                    entity.Id = AddEntity(t, createIp: createIp).ToInt();
                    return entity.Id.ToString();
                }
                else
                {
                    return UpdateEntity(t, updateIp: createIp) > 0 ? entity.Id.ToString() : string.Empty;
                }
            }
            else
            {
                return null;
            }
        }

        #endregion

        #region public virtual int Update<T>(T t, string updateIp = null)

        /// <summary>
        /// 更新
        /// </summary>
        /// <param name="t">泛型实体</param>
        /// <param name="updateIp">修改IP</param>
        public virtual int Update<T>(T t, string updateIp = null)
        {
            return UpdateEntity(t, updateIp: updateIp);
        }

        #endregion

        #region public virtual string AddEntity<T>(T t, string createIp = null)
        /// <summary>
        /// 添加实体
        /// </summary>
        /// <param name="t">泛型实体</param>
        /// <param name="createIp">创建IP</param>
        public virtual string AddEntity<T>(T t, string createIp = null)
        {
            var key = string.Empty;
            if (t is BaseEntity)
            {
                var sqlBuilder = new SqlBuilder(DbHelper, Identity, ReturnId);
                sqlBuilder.BeginInsert(CurrentTableName, PrimaryKey);
                SetEntity(sqlBuilder, t);
                SetEntityCreate(sqlBuilder, t, createIp: createIp);
                SetEntityUpdate(sqlBuilder, t, updateIp: createIp);
                key = AddEntity(sqlBuilder, t);
                if (!string.IsNullOrWhiteSpace(key))
                {
                    RemoveCache();
                }
            }
            return key;
        }

        #endregion

        #region public virtual int UpdateEntity<T>(T t, string updateIp = null)

        /// <summary>
        /// 更新实体
        /// </summary>
        /// <param name="t">泛型实体</param>
        /// <param name="updateIp">修改IP</param>
        public virtual int UpdateEntity<T>(T t, string updateIp = null)
        {
            var result = 0;
            if (t is BaseEntity entity)
            {
                var sqlBuilder = new SqlBuilder(DbHelper);
                sqlBuilder.BeginUpdate(CurrentTableName);
                SetEntity(sqlBuilder, t);
                // Mode B 隔离：共用 BaseXxx 表下 Id 可能跨子系统非全局唯一，更新须按 Id + SystemCode 双条件，避免误改他子系统行
                if (TryStampSystemCode(t, out var effectiveSystemCode))
                {
                    sqlBuilder.SetWhere("SystemCode", effectiveSystemCode);
                }
                SetEntityUpdate(sqlBuilder, t, updateIp: updateIp);
                result = UpdateEntity(sqlBuilder, t);
                if (result > 0)
                {
                    RemoveCache(entity.Id);
                }
            }
            return result;
        }

        #endregion

        #endregion

        #region 获取实体

        /// <summary>
        /// 获取实体
        /// </summary>
        /// <param name="id">主键</param>
        public virtual T GetEntity<T>(string id) where T : BaseEntity, new()
        {
            return ValidateUtil.IsInt(id) ? GetEntity<T>(id.ToInt()) : null;
        }

        /// <summary>
        /// 获取实体
        /// </summary>
        /// <param name="id">主键</param>
        public virtual T GetEntity<T>(int id) where T : BaseEntity, new()
        {
            return BaseEntity.Create<T>(GetDataTable(new KeyValuePair<string, object>(PrimaryKey, id)));
            //var cacheKey = CurrentTableName + ".Entity." + id;
            //var cacheTime = TimeSpan.FromMilliseconds(86400000);
            //return CacheUtil.Cache<BaseUserRoleEntity>(cacheKey, () => BaseEntity.Create<BaseUserRoleEntity>(GetDataTable(new KeyValuePair<string, object>(PrimaryKey, id))), true, false, cacheTime);
        }

        /// <summary>
        /// 获取实体
        /// </summary>
        /// <param name="parameters">参数</param>
        public virtual T GetEntity<T>(List<KeyValuePair<string, object>> parameters) where T : BaseEntity, new()
        {
            return BaseEntity.Create<T>(GetDataTable(parameters));
        }

        #endregion

        #region 删除

        #region public virtual int DeleteEntity(object id)

        /// <summary>
        /// 删除对象
        /// </summary>
        /// <param name="id">编号</param>
        /// <returns></returns>
        public virtual int DeleteEntity(object id)
        {
            return DeleteEntity(new KeyValuePair<string, object>(PrimaryKey, id));
        }

        #endregion

        #region public virtual int DeleteEntity(params KeyValuePair<string, object>[] parameters)

        /// <summary>
        /// 删除对象
        /// </summary>
        /// <param name="parameters">参数</param>
        /// <returns></returns>
        public virtual int DeleteEntity(params KeyValuePair<string, object>[] parameters)
        {
            var parametersList = new List<KeyValuePair<string, object>>();
            for (var i = 0; i < parameters.Length; i++)
            {
                parametersList.Add(parameters[i]);
            }
            return MyDelete(parametersList);
            //return DbUtil.Delete(DbHelper, this.CurrentTableName, parametersList);
        }

        #endregion

        #region public virtual int Delete(int id)

        /// <summary>
        /// 删除实体
        /// </summary>
        /// <param name="id">主键</param>
        /// <returns>影响行数</returns>
        public virtual int Delete(int id)
        {
            var result = Delete(new List<KeyValuePair<string, object>> { new KeyValuePair<string, object>(PrimaryKey, id) });
            if (result > 0)
            {
                RemoveCache(id);
            }
            return result;
        }

        #endregion

        #region public virtual int Delete(string id)

        /// <summary>
        /// 删除实体
        /// </summary>
        /// <param name="id">主键</param>
        /// <returns>影响行数</returns>
        public virtual int Delete(string id)
        {
            var result = Delete(new List<KeyValuePair<string, object>> { new KeyValuePair<string, object>(PrimaryKey, id) });
            if (result > 0)
            {
                RemoveCache(id);
            }
            return result;
        }

        #endregion

        #endregion

        #region 对象事件触发器（编写程序的人员，可以不实现这些方法）

        /// <summary>
        /// 增加后（这个函数需要覆盖）
        /// </summary>
        /// <returns></returns>
        public virtual bool AddBefore()
        {
            return true;
        }
        /// <summary>
        /// 增加前（这个函数需要覆盖）
        /// </summary>
        /// <returns></returns>
        public virtual bool AddAfter()
        {
            return true;
        }

        /// <summary>
        /// 更新前（这个函数需要覆盖）
        /// </summary>
        /// <returns></returns>
        public virtual bool UpdateBefore()
        {
            return true;
        }

        /// <summary>
        /// 更新后（这个函数需要覆盖）
        /// </summary>
        /// <returns></returns>
        public virtual bool UpdateAfter()
        {
            return true;
        }

        /// <summary>
        /// 获取前（这个函数需要覆盖）
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public virtual bool GetBefore(string id)
        {
            return true;
        }

        /// <summary>
        /// 获取后（这个函数需要覆盖）
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public virtual bool GetAfter(string id)
        {
            return true;
        }
        /// <summary>
        /// 删除前（这个函数需要覆盖）
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public virtual bool DeleteBefore(string id)
        {
            // 这个函数需要覆盖
            return true;
        }

        /// <summary>
        /// 删除后（这个函数需要覆盖）
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public virtual bool DeleteAfter(string id)
        {
            return true;
        }

        /// <summary>
        /// 批量操作保存（这个函数需要覆盖）
        /// </summary>
        /// <param name="dt"></param>
        /// <returns></returns>
        public virtual int BatchSave(DataTable dt)
        {
            return 0;
        }

        #endregion

        #region 状态
        /// <summary>
        /// 状态码的获取
        /// </summary>
        private Status _status = Status.Error;

        /// <summary>
        /// 运行状态返回值
        /// </summary>
        public Status Status
        {
            get => _status;
            set => _status = value;
        }

        /// <summary>
        /// 状态码的获取
        /// </summary>
        private string _statusCode = Status.Error.ToString();

        /// <summary>
        /// 运行状态返回值
        /// </summary>
        public string StatusCode
        {
            get => _statusCode;
            set => _statusCode = value;
        }

        private string _statusMessage = string.Empty;
        /// <summary>
        /// 运行状态的信息
        /// </summary>
        public string StatusMessage
        {
            get => _statusMessage;
            set => _statusMessage = value;
        }
        /// <summary>
        /// 获取状态信息
        /// </summary>
        /// <returns></returns>
        public string GetStateMessage()
        {
            StatusMessage = GetStateMessage(StatusCode);
            return StatusMessage;
        }
        /// <summary>
        /// 获取状态信息
        /// </summary>
        /// <param name="statusCode"></param>
        /// <returns></returns>
        public string GetStateMessage(string statusCode)
        {
            if (statusCode.IsNullOrEmpty())
            {
                return string.Empty;
            }
            //修复：未知状态码时 Enum.Parse 会抛 ArgumentException，改为安全解析并回退到 Error
            if (Enum.TryParse(statusCode, true, out Status status))
            {
                return GetStateMessage(status);
            }
            return GetStateMessage(Status.Error);
        }

        #endregion

        #region public string GetStateMessage(StatusCode statusCode) 获得状态的信息
        /// <summary>
        /// 获得状态的信息
        /// </summary>
        /// <param name="statusCode">程序运行状态</param>
        /// <returns>返回信息</returns>
        public string GetStateMessage(Status statusCode)
        {
            var result = string.Empty;

            switch (statusCode)
            {
                case Status.AccessDeny:
                    result = Msg.Get("System.AccessDenied");
                    break;
                case Status.DbError:
                    result = Msg.Get("System.DbConnectionFailed");
                    break;
                case Status.Error:
                    result = Msg.Get("Common.UnknownError");
                    break;
                case Status.Ok:
                    result = Msg.Get("Result.ExecuteSuccess");
                    break;
                case Status.UserNotFound:
                    result = Msg.Get("Logon.UserNotFoundCaseSensitive");
                    break;
                case Status.PasswordError:
                    result = Msg.Get("Logon.PasswordIncorrectCaseSensitive");
                    break;
                case Status.LogonDeny:
                    result = Msg.Get("Logon.AccountDisabled");
                    break;
                case Status.ErrorOnline:
                    result = Msg.Get("Logon.UserAlreadyOnline");
                    break;
                case Status.ErrorMacAddress:
                    result = Msg.Get("Logon.MacAddressNotAllowed");
                    break;
                case Status.ErrorIpAddress:
                    result = Msg.Format("Logon.IpAddressRestricted", UserInfo.IpAddress);
                    break;
                case Status.ErrorOnlineLimit:
                    result = Msg.Get("Logon.MaxOnlineUsersReached");
                    break;
                case Status.PasswordCanNotBeNull:
                    result = Msg.Format("Common.ParameterRequired", Msg.Get("Common.OldPassword"));
                    break;
                case Status.PasswordCanNotBeRepeat:
                    result = Msg.Format("Logon.PasswordSequentialNotAllowed");
                    break;
                case Status.ErrorDeleted:
                    result = Msg.Get("Common.RecordNotFound");
                    break;
                case Status.SetPasswordOk:
                    result = Msg.Format("Result.SetSuccess", Msg.Get("Common.Password"));
                    break;
                case Status.OldPasswordError:
                    result = Msg.Format("Common.ItemError", Msg.Get("Common.OldPassword"));
                    break;
                case Status.ChangePasswordOk:
                    result = Msg.Format("Result.ModifySuccess", Msg.Get("Common.Password"));
                    break;
                case Status.OkAdd:
                    result = Msg.Get("Result.AddSuccess");
                    break;
                case Status.CanNotLock:
                    result = Msg.Get("Common.LockFailed");
                    break;
                case Status.LockOk:
                    result = Msg.Get("Common.LockSuccess");
                    break;
                case Status.OkUpdate:
                    result = Msg.Get("Result.UpdateSuccess");
                    break;
                case Status.OkDelete:
                    result = Msg.Get("Result.DeleteSuccess");
                    break;
                case Status.Exist:
                    // "编号已存在,不可以重复."
                    result = Msg.Format("Validation.Duplicated", Msg.Get("Common.Data"));
                    break;
                case Status.ErrorCodeExist:
                    // "编号已存在,不可以重复."
                    result = Msg.Format("Validation.Duplicated", Msg.Get("Common.Code"));
                    break;
                case Status.ErrorNameExist:
                    // "名称已存在,不可以重复."
                    result = Msg.Format("Validation.Duplicated", Msg.Get("Common.Name"));
                    break;
                case Status.ErrorValueExist:
                    // "值已存在,不可以重复."
                    result = Msg.Format("Validation.Duplicated", Msg.Get("Common.Value"));
                    break;
                case Status.ErrorUserExist:
                    // "用户名已存在,不可以重复."
                    result = Msg.Format("Validation.Duplicated", Msg.Get("Common.UserName"));
                    break;
                case Status.ErrorDataRelated:
                    result = Msg.Get("Common.DataReferenced");
                    break;
                case Status.ErrorChanged:
                    result = Msg.Get("Common.DataChangedByOthers");
                    break;

                case Status.UserNotEmail:
                    result = Msg.Get("Logon.EmailNotConfigured");
                    break;

                case Status.UserLocked:
                    result = Msg.Get("Logon.AccountLockedRetryAfterOneMinute");
                    break;

                case Status.WaitForAudit:
                case Status.UserNotActive:
                    result = Msg.Get("Logon.AccountNotActivated");
                    break;

                case Status.UserIsActivate:
                    result = Msg.Get("Logon.AccountAlreadyActivated");
                    break;

                case Status.NotFound:
                    result = Msg.Get("Common.NoRecordMatched");
                    break;

                case Status.ErrorLogon:
                    result = Msg.Get("Logon.UserNameOrPasswordIncorrect");
                    break;

                case Status.UserDuplicate:
                    result = Msg.Format("Validation.Duplicated", Msg.Get("Common.UserName"));
                    break;
                case Status.ServiceNotStart:
                    result = Msg.Get("System.ServiceNotStarted");
                    break;
                case Status.ServiceExpired:
                    result = Msg.Get("System.ServiceExpired");
                    break;
            }
            StatusMessage = result;
            return result;
        }
        #endregion

        #region public int BatchSetSortCode(string[] ids, string[] codes) 重置编号
        /// <summary>
        /// 重置编号
        /// </summary>
        /// <param name="ids">主键数组</param>
        /// <param name="codes">编号数组</param>
        /// <returns>影响行数</returns>
        public int BatchSetSortCode(string[] ids, string[] codes)
        {
            var result = 0;
            for (var i = 0; i < ids.Length; i++)
            {
                result += Update(ids[i], new KeyValuePair<string, object>(BaseUtil.FieldCode, codes[i]));
            }
            return result;
        }
        #endregion

        #region public int BatchSetSortCode(string[] ids) 批量设置排序码
        /// <summary>
        /// 批量设置排序码
        /// </summary>
        /// <param name="ids">主键数组</param>
        /// <returns>影响行数</returns>
        public int BatchSetSortCode(string[] ids)
        {
            var result = 0;
            var managerSequence = new BaseSequenceManager(dbHelper);
            var sortCodes = managerSequence.GetBatchSequence(CurrentTableName, ids.Length);
            for (var i = 0; i < ids.Length; i++)
            {
                result += Update(ids[i], new KeyValuePair<string, object>(BaseUtil.FieldSortCode, sortCodes[i]));
            }
            return result;
        }
        #endregion

        #region public virtual int ResetSortCode() 重新设置表的排序码
        /// <summary>
        /// 重新设置表的排序码
        /// </summary>
        /// <returns>影响行数</returns>
        public virtual int ResetSortCode()
        {
            var result = 0;
            var dt = GetDataTable(0, BaseUtil.FieldSortCode);
            var managerSequence = new BaseSequenceManager(dbHelper);
            var sortCode = managerSequence.GetBatchSequence(CurrentTableName, dt.Rows.Count);
            var i = 0;
            foreach (DataRow dr in dt.Rows)
            {
                result += Update(dr[BaseUtil.FieldId].ToString(), new KeyValuePair<string, object>(BaseUtil.FieldSortCode, sortCode[i]));
                i++;
            }
            return result;
        }
        #endregion

        #region public virtual int ChangeEnabled(object id) 变更有效状态
        /// <summary>
        /// 变更有效状态
        /// </summary>
        /// <param name="id">主键</param>
        /// <returns>影响行数</returns>
        public virtual int ChangeEnabled(object id)
        {
            var result = 0;
            var sb = PoolUtil.StringBuilder.Get();
            sb.Append("UPDATE " + CurrentTableName + " SET " + BaseUtil.FieldEnabled + " = (CASE " + BaseUtil.FieldEnabled + " WHEN 0 THEN 1 WHEN 1 THEN 0 END) WHERE (" + BaseUtil.FieldDeleted + " = 0 AND " + BaseUtil.FieldId + " = " + DbHelper.GetParameter(BaseUtil.FieldId) + ")");
            var names = new string[1];
            var values = new Object[1];
            names[0] = BaseUtil.FieldId;
            values[0] = id;
            result = DbHelper.ExecuteNonQuery(sb.Return(), DbHelper.MakeParameters(names, values));
            return result;
        }
        #endregion

        #region private bool TryStampSystemCode<T>(T t, out string effectiveSystemCode) 写路径 SystemCode 兜底（Mode B 隔离）
        /// <summary>
        /// 确保分区表实体在写路径带正确的 SystemCode。
        /// Mode B（BaseSystemInfo.UseBaseTable=true，共用 BaseXxx 表靠 SystemCode 列区分各子系统）下，
        /// 若调用方/种子数据漏设或保留默认 "Base"，行会落入错误的子系统、破坏隔离。
        /// 故在写路径集中兜底：当实体含可写 string SystemCode 属性且其值为空或 "Base" 时，
        /// 对齐为 effSC = UserInfo.SystemCode ?? BaseSystemInfo.SystemCode ?? "Base"（与读侧 B1 过滤同源，保证读写同码）。
        /// 实体类型无 SystemCode 属性（非分区表）则直接跳过，不影响其它表。
        /// </summary>
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, System.Reflection.PropertyInfo> SystemCodePropertyCache = new System.Collections.Concurrent.ConcurrentDictionary<Type, System.Reflection.PropertyInfo>();

        private bool TryStampSystemCode<T>(T t, out string effectiveSystemCode)
        {
            effectiveSystemCode = UserInfo != null ? UserInfo.SystemCode : null;
            if (string.IsNullOrEmpty(effectiveSystemCode))
            {
                effectiveSystemCode = BaseSystemInfo.SystemCode;
            }
            if (string.IsNullOrEmpty(effectiveSystemCode))
            {
                effectiveSystemCode = "Base";
            }

            if (t == null)
            {
                return false;
            }
            var prop = SystemCodePropertyCache.GetOrAdd(t.GetType(), ty => ty.GetProperty("SystemCode"));
            if (prop == null || !prop.CanWrite || prop.PropertyType != typeof(string))
            {
                return false;
            }

            var current = prop.GetValue(t) as string;
            // B2-B：空或默认 "Base" 都对齐为 effSC，确保 Mode B 读写同码、隔离闭环；调用方显式设置的其它值保持不变
            if (string.IsNullOrWhiteSpace(current) || current == "Base")
            {
                prop.SetValue(t, effectiveSystemCode);
            }
            return true;
        }
        #endregion

        #region public virtual void SetEntity<T>(SqlBuilder sqlBuilder, T t) 给实体赋值

        /// <summary>
        /// 给实体赋值
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="sqlBuilder"></param>
        /// <param name="t"></param>
        public virtual void SetEntity<T>(SqlBuilder sqlBuilder, T t)
        {
            // B2：写路径集中兜底 SystemCode，确保 Mode B（共用 BaseXxx 表靠 SystemCode 列区分子系统）隔离闭环
            TryStampSystemCode(t, out _);

            var table = EntityUtil.GetTableExpression(t);
            //var columns = table.Columns.Where(it => !it.IsKey).ToList();
            foreach (var column in table.Columns)
            {
                // 跳过14个BaseEntity必备字段
                if (column.MemberInfo.Name.Equals(BaseEntity.FieldId, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseEntity.FieldSortCode, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseEntity.FieldEnabled, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseEntity.FieldDeleted, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseEntity.FieldCreateUserId, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseEntity.FieldCreateUserName, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseEntity.FieldCreateBy, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseEntity.FieldCreateTime, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseEntity.FieldCreateIp, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseEntity.FieldUpdateUserId, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseEntity.FieldUpdateUserName, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseEntity.FieldUpdateBy, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseEntity.FieldUpdateTime, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseEntity.FieldUpdateIp, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                // 跳过5个非必备，但要自动新增的字段
                else if (column.MemberInfo.Name.Equals(BaseUtil.FieldUserCompanyId, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseUtil.FieldUserSubCompanyId, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseUtil.FieldUserDepartmentId, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseUtil.FieldUserSubDepartmentId, StringComparison.OrdinalIgnoreCase) ||
                    column.MemberInfo.Name.Equals(BaseUtil.FieldUserWorkgroupId, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                sqlBuilder.SetValue(column.ColumnName, t.GetPropertyValue(column.MemberInfo.Name));
            }
        }
        #endregion

        #region public virtual void SetEntityCreate<T>(SqlBuilder sqlBuilder, T t, string createIp = null) 设置创建信息
        /// <summary>
        /// 设置创建信息
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="sqlBuilder"></param>
        /// <param name="t"></param>
        /// <param name="createIp">创建IP</param>
        public virtual void SetEntityCreate<T>(SqlBuilder sqlBuilder, T t, string createIp = null)
        {
            if (t is BaseEntity entity)
            {
                if (entity.SortCode == 0 && !CurrentTableName.Equals("BaseSequence", StringComparison.OrdinalIgnoreCase) && !CurrentTableName.Equals("Base_Sequence", StringComparison.OrdinalIgnoreCase))
                {
                    var sortCode = string.Empty;
                    var managerSequence = new BaseSequenceManager(DbHelper, Identity);
                    if (DbHelper.CurrentDbType == CurrentDbType.Oracle || DbHelper.CurrentDbType == CurrentDbType.Db2)
                    {
                        sortCode = managerSequence.Increment($"SC_{CurrentTableName}_SEQ");
                    }
                    else
                    {
                        sortCode = managerSequence.Increment(CurrentTableName);
                    }
                    entity.SortCode = sortCode.ToInt();
                }

                if (!Identity)
                {
                    // 这里已经是指定了主键了，所以不需要返回主键了
                    sqlBuilder.ReturnId = false;
                    sqlBuilder.SetValue(PrimaryKey, entity.Id);
                }
                else
                {
                    if (!ReturnId && (DbHelper.CurrentDbType == CurrentDbType.Oracle || DbHelper.CurrentDbType == CurrentDbType.Db2))
                    {
                        if (DbHelper.CurrentDbType == CurrentDbType.Oracle)
                        {
                            sqlBuilder.SetFormula(PrimaryKey, $"{CurrentTableName}_SEQ.NEXTVAL");
                        }
                        if (DbHelper.CurrentDbType == CurrentDbType.Db2)
                        {
                            sqlBuilder.SetFormula(PrimaryKey, $"NEXT VALUE FOR {CurrentTableName}_SEQ");
                        }
                    }
                    else
                    {
                        if (Identity && (DbHelper.CurrentDbType == CurrentDbType.Oracle || DbHelper.CurrentDbType == CurrentDbType.Db2))
                        {
                            var managerSequence = new BaseSequenceManager(DbHelper);
                            entity.Id = managerSequence.Increment($"{CurrentTableName}_SEQ").ToInt();
                            sqlBuilder.SetValue(PrimaryKey, entity.Id);
                        }
                    }
                }

                if (UserInfo != null)
                {
                    entity.CreateUserId = UserInfo.UserId;
                    entity.CreateUserName = UserInfo.UserName;
                    entity.CreateBy = UserInfo.RealName;
                    sqlBuilder.SetValue(BaseEntity.FieldCreateUserId, UserInfo.UserId);
                    sqlBuilder.SetValue(BaseEntity.FieldCreateUserName, UserInfo.UserName);
                    sqlBuilder.SetValue(BaseEntity.FieldCreateBy, UserInfo.RealName);
                    // 5个非必备，但要自动新增的字段
                    var table = EntityUtil.GetTableExpression(t);
                    var columns = table.Columns.Where(it => it.ColumnName.Equals(BaseUtil.FieldUserCompanyId, StringComparison.OrdinalIgnoreCase) ||
                    it.ColumnName.Equals(BaseUtil.FieldUserSubCompanyId, StringComparison.OrdinalIgnoreCase) ||
                    it.ColumnName.Equals(BaseUtil.FieldUserDepartmentId, StringComparison.OrdinalIgnoreCase) ||
                    it.ColumnName.Equals(BaseUtil.FieldUserSubDepartmentId, StringComparison.OrdinalIgnoreCase) ||
                    it.ColumnName.Equals(BaseUtil.FieldUserWorkgroupId, StringComparison.OrdinalIgnoreCase)).ToList();
                    foreach (var column in columns)
                    {
                        //var fi = entity.GetType().GetProperty(column.MemberInfo.Name);
                        switch (column.ColumnName)
                        {
                            case BaseUtil.FieldUserCompanyId:
                                //fi.SetValue(entity, UserInfo.CompanyId.ToInt());
                                entity.SetPropertyValue(column.MemberInfo.Name, UserInfo.CompanyId.ToInt());
                                sqlBuilder.SetValue(BaseUtil.FieldUserCompanyId, UserInfo.CompanyId.ToInt());
                                break;
                            case BaseUtil.FieldUserSubCompanyId:
                                //fi.SetValue(entity, UserInfo.SubCompanyId.ToInt());
                                entity.SetPropertyValue(column.MemberInfo.Name, UserInfo.SubCompanyId.ToInt());
                                sqlBuilder.SetValue(BaseUtil.FieldUserSubCompanyId, UserInfo.SubCompanyId.ToInt());
                                break;
                            case BaseUtil.FieldUserDepartmentId:
                                //fi.SetValue(entity, UserInfo.DepartmentId.ToInt());
                                entity.SetPropertyValue(column.MemberInfo.Name, UserInfo.DepartmentId.ToInt());
                                sqlBuilder.SetValue(BaseUtil.FieldUserDepartmentId, UserInfo.DepartmentId.ToInt());
                                break;
                            case BaseUtil.FieldUserSubDepartmentId:
                                //fi.SetValue(entity, UserInfo.SubDepartmentId.ToInt());
                                entity.SetPropertyValue(column.MemberInfo.Name, UserInfo.SubDepartmentId.ToInt());
                                sqlBuilder.SetValue(BaseUtil.FieldUserSubDepartmentId, UserInfo.SubDepartmentId.ToInt());
                                break;
                            case BaseUtil.FieldUserWorkgroupId:
                                //fi.SetValue(entity, UserInfo.WorkgroupId.ToInt());
                                entity.SetPropertyValue(column.MemberInfo.Name, UserInfo.WorkgroupId.ToInt());
                                sqlBuilder.SetValue(BaseUtil.FieldUserWorkgroupId, UserInfo.WorkgroupId.ToInt());
                                break;
                        }
                    }
                }
                else
                {
                    sqlBuilder.SetValue(BaseEntity.FieldCreateBy, entity.CreateBy);
                    sqlBuilder.SetValue(BaseEntity.FieldCreateUserName, entity.CreateUserName);
                }
                // 取数据库时间，还是UTC时间，还是本机时间？
                entity.CreateTime = DateTime.Now;
                entity.CreateIp = !createIp.IsNullOrEmpty() ? createIp : Utils.GetIp();
                sqlBuilder.SetDbNow(BaseEntity.FieldCreateTime);
                sqlBuilder.SetValue(BaseEntity.FieldCreateIp, !createIp.IsNullOrEmpty() ? createIp : Utils.GetIp());
            }
        }
        #endregion

        #region public virtual void SetEntityUpdate<T>(SqlBuilder sqlBuilder, T t, string updateIp = null) 设置更新信息
        /// <summary>
        /// 设置更新信息
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="sqlBuilder"></param>
        /// <param name="t"></param>
        /// <param name="updateIp">修改IP</param>
        public virtual void SetEntityUpdate<T>(SqlBuilder sqlBuilder, T t, string updateIp = null)
        {
            if (t is BaseEntity entity)
            {
                // 不论新增还是更新都会调用到此处代码
                sqlBuilder.SetValue(BaseEntity.FieldSortCode, entity.SortCode);
                sqlBuilder.SetValue(BaseEntity.FieldDeleted, entity.Deleted);
                sqlBuilder.SetValue(BaseEntity.FieldEnabled, entity.Enabled);

                // 更改时不能、不允许更新任何Create开头的5个字段

                if (UserInfo != null)
                {
                    entity.UpdateUserId = UserInfo.UserId;
                    entity.UpdateUserName = UserInfo.UserName;
                    entity.UpdateBy = UserInfo.RealName;
                    sqlBuilder.SetValue(BaseEntity.FieldUpdateUserId, UserInfo.UserId);
                    sqlBuilder.SetValue(BaseEntity.FieldUpdateUserName, UserInfo.UserName);
                    sqlBuilder.SetValue(BaseEntity.FieldUpdateBy, UserInfo.RealName);
                }
                else
                {
                    sqlBuilder.SetValue(BaseEntity.FieldUpdateBy, entity.CreateBy);
                    sqlBuilder.SetValue(BaseEntity.FieldUpdateUserName, entity.CreateUserName);
                }
                // 取数据库时间，还是UTC时间，还是本机时间？
                entity.UpdateTime = DateTime.Now;
                entity.UpdateIp = !updateIp.IsNullOrEmpty() ? updateIp : Utils.GetIp();
                sqlBuilder.SetDbNow(BaseEntity.FieldUpdateTime);
                sqlBuilder.SetValue(BaseEntity.FieldUpdateIp, !updateIp.IsNullOrEmpty() ? updateIp : Utils.GetIp());
            }
        }
        #endregion

        #region public virtual string AddEntity<T>(SqlBuilder sqlBuilder, T t) 新增实体新增实体
        /// <summary>
        /// 新增实体返回主键
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="sqlBuilder"></param>
        /// <param name="t"></param>
        /// <returns></returns>
        public virtual string AddEntity<T>(SqlBuilder sqlBuilder, T t)
        {
            var result = string.Empty;
            if (t is BaseEntity entity)
            {
                if (Identity && (DbHelper.CurrentDbType == CurrentDbType.SqlServer || DbHelper.CurrentDbType == CurrentDbType.Access))
                {
                    result = sqlBuilder.EndInsert().ToString();
                }
                else
                {
                    sqlBuilder.EndInsert();
                }
                if (Identity && (DbHelper.CurrentDbType == CurrentDbType.Oracle || DbHelper.CurrentDbType == CurrentDbType.Db2))
                {
                    result = entity.Id.ToString();
                }
                entity.Id = result.ToInt();
            }
            return result;
        }
        #endregion

        #region public virtual int UpdateEntity<T>(SqlBuilder sqlBuilder, T t) 更新实体返回影响行数
        /// <summary>
        /// 更新实体返回影响行数
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="sqlBuilder"></param>
        /// <param name="t"></param>
        /// <returns></returns>
        public virtual int UpdateEntity<T>(SqlBuilder sqlBuilder, T t)
        {
            var result = 0;
            if (t is BaseEntity entity)
            {
                sqlBuilder.SetWhere(PrimaryKey, entity.Id);
                result = sqlBuilder.EndUpdate();
            }
            return result;
        }
        #endregion

    }
}
