//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using DotNet.Util;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using System.Reflection;
using System.Text;

namespace DotNet.Model
{
    /// <remarks>
    /// BaseEntity
    /// 基础实体
    /// 
    /// 修改记录
    /// 
    ///	版本：5.0 2022.10.17  Troy.Cui    基类的公共字段、属性、赋值等完善。
    ///	版本：5.0 2022.01.12  Troy.Cui    参数完善。
    ///	版本：1.0 2015.07.08  JiRiGaLa    IDataReader 进行完善。
    ///	
    /// <author>  
    ///		<name>Troy.Cui</name>
    ///		<date>2015.07.08</date>
    /// </author> 
    /// </remarks>
    [Serializable]
    public abstract class BaseEntity : IBaseEntity
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        protected BaseEntity()
        {
        }

        #region 公共属性

        /// <summary>
        /// 编号
        /// </summary>
        [Key]
        [FieldDescription("编号")]
        [Description("编号")]
        [Column(FieldId)]
        public int Id { get; set; }

        /// <summary>
        /// 排序编号
        /// </summary>
        [FieldDescription("排序编号")]
        [Description("排序编号")]
        [Column(FieldSortCode)]
        public int SortCode { get; set; } = 0;

        /// <summary>
        /// 是否删除
        /// </summary>
        [FieldDescription("是否删除")]
        [Description("是否删除")]
        [Column(FieldDeleted)]
        public int Deleted { get; set; } = 0;

        /// <summary>
        /// 是否有效
        /// </summary>
        [FieldDescription("是否有效")]
        [Description("是否有效")]
        [Column(FieldEnabled)]
        public int Enabled { get; set; } = 1;

        /// <summary>
        /// 创建时间
        /// </summary>
        [FieldDescription("创建时间")]
        [Description("创建时间")]
        [Column(FieldCreateTime)]
        public DateTime CreateTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 创建人编号
        /// </summary>
        [FieldDescription("创建人编号")]
        [Description("创建人编号")]
        [Column(FieldCreateUserId)]
        public int CreateUserId { get; set; } = 0;

        /// <summary>
        /// 创建人用户名
        /// </summary>
        [FieldDescription("创建人用户名")]
        [Description("创建人用户名")]
        [Column(FieldCreateUserName)]
        public string CreateUserName { get; set; } = string.Empty;

        /// <summary>
        /// 创建人姓名
        /// </summary>
        [FieldDescription("创建人姓名")]
        [Description("创建人姓名")]
        [Column(FieldCreateBy)]
        public string CreateBy { get; set; } = string.Empty;

        /// <summary>
        /// 创建IP
        /// </summary>
        [FieldDescription("创建IP")]
        [Description("创建IP")]
        [Column(FieldCreateIp)]
        public string CreateIp { get; set; } = string.Empty;

        /// <summary>
        /// 修改时间
        /// </summary>
        [FieldDescription("修改时间")]
        [Description("修改时间")]
        [Column(FieldUpdateTime)]
        public DateTime UpdateTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 修改人编号
        /// </summary>
        [FieldDescription("修改人编号")]
        [Description("修改人编号")]
        [Column(FieldUpdateUserId)]
        public int UpdateUserId { get; set; } = 0;

        /// <summary>
        /// 修改人姓名
        /// </summary>
        [FieldDescription("修改人姓名")]
        [Description("修改人姓名")]
        [Column(FieldUpdateBy)]
        public string UpdateBy { get; set; } = string.Empty;

        /// <summary>
        /// 修改人用户名
        /// </summary>
        [FieldDescription("修改人用户名")]
        [Description("修改人用户名")]
        [Column(FieldUpdateUserName)]
        public string UpdateUserName { get; set; } = string.Empty;

        /// <summary>
        /// 修改IP
        /// </summary>
        [FieldDescription("修改IP")]
        [Description("修改IP")]
        [Column(FieldUpdateIp)]
        public string UpdateIp { get; set; } = string.Empty;

        #endregion

        #region 公共字段

        ///<summary>
        /// 编号
        ///</summary>
        public const string FieldId = "Id";

        ///<summary>
        /// 排序编号
        ///</summary>
        public const string FieldSortCode = "SortCode";

        ///<summary>
        /// 是否删除
        ///</summary>
        public const string FieldDeleted = "Deleted";

        ///<summary>
        /// 是否有效
        ///</summary>
        public const string FieldEnabled = "Enabled";

        ///<summary>
        /// 创建时间
        ///</summary>
        public const string FieldCreateTime = "CreateTime";

        ///<summary>
        /// 创建人编号
        ///</summary>
        public const string FieldCreateUserId = "CreateUserId";

        ///<summary>
        /// 创建人用户名
        ///</summary>
        public const string FieldCreateUserName = "CreateUserName";

        ///<summary>
        /// 创建人姓名
        ///</summary>
        public const string FieldCreateBy = "CreateBy";

        ///<summary>
        /// 创建IP
        ///</summary>
        public const string FieldCreateIp = "CreateIp";

        ///<summary>
        /// 修改时间
        ///</summary>
        public const string FieldUpdateTime = "UpdateTime";

        ///<summary>
        /// 修改人编号
        ///</summary>
        public const string FieldUpdateUserId = "UpdateUserId";

        ///<summary>
        /// 修改人姓名
        ///</summary>
        public const string FieldUpdateBy = "UpdateBy";

        ///<summary>
        /// 修改人用户名
        ///</summary>
        public const string FieldUpdateUserName = "UpdateUserName";

        ///<summary>
        /// 修改IP
        ///</summary>
        public const string FieldUpdateIp = "UpdateIp";

        #endregion

        #region IBaseEntity 成员
        /// <summary>
        /// GetFrom
        /// </summary>
        /// <param name="dr"></param>
        /// <returns></returns>
        protected abstract BaseEntity GetFrom(IDataRow dr);

        /// <summary>
        /// GetFrom
        /// </summary>
        /// <param name="dr"></param>
        /// <returns></returns>
        public BaseEntity GetFrom(DataRow dr)
        {
            return GetFrom(new DrDataRow(dr));
        }
        /// <summary>
        /// GetFrom
        /// </summary>
        /// <param name="dataReader"></param>
        /// <returns></returns>
        public BaseEntity GetFrom(IDataReader dataReader)
        {
            return GetFrom(new DrDataReader(dataReader));
        }
        /// <summary>
        /// GetSingle
        /// </summary>
        /// <param name="dt"></param>
        /// <returns></returns>
        public BaseEntity GetSingle(DataTable dt)
        {
            if ((dt == null) || (dt.Rows.Count == 0))
            {
                return null;
            }
            // 修复 B-14：原实现 foreach + break 只是为了取第一行，
            // 会额外分配 DataRow 枚举器（DataRowCollection 的枚举器是 IEnumerator 装箱）。
            // 直接按索引取；上方已判 dt == null 且 Rows.Count > 0，此处 dt.Rows[0] 不会越界。
            GetFrom(dt.Rows[0]);
            return this;
        }

        #endregion

        #region public virtual void GetFromExtend(DataRow dr) 从数据行读取
        /// <summary>
        /// 从数据行读取
        /// </summary>
        /// <param name="dr">数据行</param>
        public virtual void GetFromExtend(DataRow dr)
        {
            GetFromExtend(new DrDataRow(dr));
        }
        #endregion

        #region public virtual void GetFromExtend(IDataReader dataReader) 从数据流读取
        /// <summary>
        /// 从数据流读取
        /// </summary>
        /// <param name="dataReader">数据流</param>
        public virtual void GetFromExtend(IDataReader dataReader)
        {
            GetFromExtend(new DrDataReader(dataReader));
        }

        #endregion

        #region public virtual void GetFromExtend(IDataRow dr) 从自定义数据流读取
        /// <summary>
        /// 从自定义数据流读取
        /// </summary>
        /// <param name="dr">数据流</param>
        public virtual void GetFromExtend(IDataRow dr)
        {
        }
        #endregion

        #region public virtual void GetBase(IDataRow dr) 标准字段赋值
        /// <summary>
        /// 标准字段赋值
        /// </summary>
        /// <param name="dr">数据流</param>
        public virtual void GetBase(IDataRow dr)
        {
            if (dr.TryGetInt32(FieldId, out var mappedFieldId))
            {
                Id = mappedFieldId;
            }
            if (dr.TryGetInt32(FieldSortCode, out var mappedFieldSortCode))
            {
                SortCode = mappedFieldSortCode;
            }
            if (dr.TryGetInt32(FieldDeleted, out var mappedFieldDeleted))
            {
                Deleted = mappedFieldDeleted;
            }
            if (dr.TryGetInt32(FieldEnabled, out var mappedFieldEnabled))
            {
                Enabled = mappedFieldEnabled;
            }
            if (dr.TryGetDateTime(FieldCreateTime, out var mappedFieldCreateTime))
            {
                CreateTime = mappedFieldCreateTime;
            }
            if (dr.TryGetInt32(FieldCreateUserId, out var mappedFieldCreateUserId))
            {
                CreateUserId = mappedFieldCreateUserId;
            }
            if (dr.TryGetString(FieldCreateUserName, out var mappedFieldCreateUserName))
            {
                CreateUserName = mappedFieldCreateUserName;
            }
            if (dr.TryGetString(FieldCreateBy, out var mappedFieldCreateBy))
            {
                CreateBy = mappedFieldCreateBy;
            }
            if (dr.TryGetString(FieldCreateIp, out var mappedFieldCreateIp))
            {
                CreateIp = mappedFieldCreateIp;
            }
            if (dr.TryGetDateTime(FieldUpdateTime, out var mappedFieldUpdateTime))
            {
                UpdateTime = mappedFieldUpdateTime;
            }
            if (dr.TryGetInt32(FieldUpdateUserId, out var mappedFieldUpdateUserId))
            {
                UpdateUserId = mappedFieldUpdateUserId;
            }
            if (dr.TryGetString(FieldUpdateBy, out var mappedFieldUpdateBy))
            {
                UpdateBy = mappedFieldUpdateBy;
            }
            if (dr.TryGetString(FieldUpdateUserName, out var mappedFieldUpdateUserName))
            {
                UpdateUserName = mappedFieldUpdateUserName;
            }
            if (dr.TryGetString(FieldUpdateIp, out var mappedFieldUpdateIp))
            {
                UpdateIp = mappedFieldUpdateIp;
            }
        }

        #endregion

        #region P-12 校验反射结果缓存
        /// <summary>
        /// 编码名 → Encoding 缓存。
        /// 修复 P-12：原实现每次 GetLength 都要 Encoding.GetEncoding 查一次编码表。
        /// </summary>
        private static readonly ConcurrentDictionary<string, Encoding> EncodingCache = new();

        /// <summary>
        /// 实体类型 →「属性 + 其 StringLengthAttribute」数组 的缓存。
        /// 修复 P-12：原实现每次 IsValid 都要 GetProperties 枚举，循环内再 GetProperty(name) + GetCustomAttributes，
        /// 反射开销与属性数成正比；这里按类型缓存一次，之后只做 GetValue。
        /// 注意：仍然对每个属性调用 GetValue，与原实现一致（保留属性 getter 的副作用与异常行为）。
        /// </summary>
        private static readonly ConcurrentDictionary<Type, (PropertyInfo Property, StringLengthAttribute Attribute)[]> ValidPropertyCache = new();

        private static (PropertyInfo Property, StringLengthAttribute Attribute)[] GetValidProperties(Type type)
        {
            return ValidPropertyCache.GetOrAdd(type, t =>
            {
                var properties = t.GetProperties(BindingFlags.Public | BindingFlags.Instance);
                var list = new List<(PropertyInfo, StringLengthAttribute)>(properties.Length);
                foreach (var p in properties)
                {
                    // 与原实现完全一致：先 GetProperty(name)（可能为 null），再取特性数组的第一个
                    var validObject = t.GetProperty(p.Name)?.GetCustomAttributes(typeof(StringLengthAttribute), false);
                    var attribute = validObject != null && validObject.Length > 0
                        ? (StringLengthAttribute)validObject[0]
                        : null;
                    list.Add((p, attribute));
                }
                return list.ToArray();
            });
        }
        #endregion

        #region private int GetLength(string text, string encoding = "gb2312")

        /// <summary>
        /// 可以按各种特殊需要获取字符串的长度
        /// </summary>
        /// <param name="text">字符串</param>
        /// <param name="encoding">编码，默认gb2312，可选UTF8</param>
        /// <returns>长度</returns>
        private int GetLength(string text, string encoding = "gb2312")
        {
            // 修复 P-12：编码按名缓存；encoding 为 null 时 GetEncoding 同样抛 ArgumentNullException，与原实现一致
            // 修复 R18：.NET Core/5+ 未注册 CodePagesEncodingProvider 时 Encoding.GetEncoding("gb2312") 抛 ArgumentException，
            // 导致 IsValid 对任何带 [StringLength] 的实体直接崩溃（测试工程里是手动注册 provider 才绕过的）。
            // 改用 EncodingUtil.GetEncoding：按需注册 CodePages 提供程序后重试。
            return EncodingCache.GetOrAdd(encoding, EncodingUtil.GetEncoding).GetBytes(text).Length;
        }

        #endregion

        #region public virtual bool IsValid(out string message)
        /// <summary>
        /// 后台输入验证
        /// 2013.06.12 JiRiGaLa 完善
        /// </summary>
        /// <returns></returns>
        public virtual bool IsValid(out string message)
        {
            var result = true;
            message = string.Empty;
            // 修复 P-12：属性与特性按类型缓存，不再每轮反射查找
            foreach (var item in GetValidProperties(GetType()))
            {
                var propertyInfo = item.Property;
                var value = propertyInfo.GetValue(this, null);
                if ((propertyInfo.PropertyType.IsValueType || propertyInfo.PropertyType.Name.StartsWith("String")) && value != null)
                {
                    var stringLengthAttribute = item.Attribute;
                    if (stringLengthAttribute != null)
                    {
                        if (stringLengthAttribute.MaximumLength < GetLength(value.ToString()))
                        {
                            result = false;
                            // name 这个可以是返回的字段
                            // value 这个可以是返回的出错的内容
                            // 这里是返回消息
                            message = stringLengthAttribute.ErrorMessage;
                            break;
                        }
                    }
                }
            }
            return result;
        }
        #endregion

        #region public static T Create<T>()
        /// <summary>
        /// 创建实体
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public static T Create<T>() where T : BaseEntity, new()
        {
            return new T();
        }
        #endregion

        #region public static T Create<T>(DataTable dt)
        /// <summary>
        /// 创建实体
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="dt"></param>
        /// <returns></returns>
        public static T Create<T>(DataTable dt) where T : BaseEntity, new()
        {
            if ((dt == null) || (dt.Rows.Count == 0))
            {
                return null;
            }
            var entity = Create<T>();
            entity.GetFrom(dt.Rows[0]);
            return entity;
        }
        #endregion

        #region public static T Create<T>(DataRow dr)
        /// <summary>
        /// 创建实体
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="dr"></param>
        /// <returns></returns>
        public static T Create<T>(DataRow dr) where T : BaseEntity, new()
        {
            var entity = Create<T>();
            entity.GetFrom(dr);
            return entity;
        }
        #endregion

        #region public static T Create<T>(IDataReader dataReader, bool close = true)
        /// <summary>
        /// 创建实体(没有对象时需要返回null)
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="dataReader"></param>
        /// <param name="onlyFirstRow">只读取第一行</param>
        /// <returns></returns>
        public static T Create<T>(IDataReader dataReader, bool onlyFirstRow = true) where T : BaseEntity, new()
        {
            T entity = null;
            if (onlyFirstRow)
            {
                if (dataReader != null && !dataReader.IsClosed)
                {
                    while (dataReader.Read())
                    {
                        entity = Create<T>();
                        entity.GetFrom(dataReader);
                        //只读取第一行
                        break;
                    }
                    dataReader.Close();
                }
            }
            else
            {
                entity = Create<T>();
                entity.GetFrom(dataReader);
            }
            return entity;
        }
        #endregion

        #region public static T Create<T>(IDataRow dr) 从自定义数据行创建实体
        /// <summary>
        /// 从自定义数据行创建实体
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="dr">自定义数据行</param>
        /// <returns></returns>
        public static T Create<T>(IDataRow dr) where T : BaseEntity, new()
        {
            var entity = Create<T>();
            entity.GetFrom(dr);
            return entity;
        }
        #endregion

        #region public static List<T> GetList<T>(DataTable dt)
        /// <summary>
        /// 获取List
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="dt"></param>
        /// <returns></returns>
        public static List<T> GetList<T>(DataTable dt) where T : BaseEntity, new()
        {
            if ((dt == null) || (dt.Rows.Count == 0))
            {
                return new List<T>();
            }
            // 修复 P-11：行数已知，预分配容量避免 List<T> 多次扩容与数组复制
            var ls = new List<T>(dt.Rows.Count);
            foreach (DataRow dr in dt.Rows)
            {
                ls.Add(Create<T>(dr));
            }
            return ls;
        }
        #endregion

        #region public static List<T> GetList<T>(IDataReader dataReader)
        /// <summary>
        /// 获取List
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="dataReader"></param>
        /// <returns></returns>
        public static List<T> GetList<T>(IDataReader dataReader) where T : BaseEntity, new()
        {
            var ls = new List<T>();
            if (dataReader != null && !dataReader.IsClosed)
            {
                // 修复 P-3：整个结果集只建一次 DrDataReader，让它的「字段名 → 列序号」映射跨行复用。
                // 原实现每行都走 Create<T>(dataReader, false) → GetFrom(IDataReader) → new DrDataReader(dataReader)，
                // 列序映射每行都要重建，缓存完全用不上。
                var dr = new DrDataReader(dataReader);
                while (dataReader.Read())
                {
                    ls.Add(Create<T>(dr));
                }
                dataReader.Close();
            }

            return ls;
        }
        #endregion
    }
}