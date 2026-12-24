//-----------------------------------------------------------------------
// <copyright file="BaseRoleEntity.Auto.cs" company="DotNet">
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
    /// BaseRoleEntity
    /// 角色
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
    public partial class BaseRoleEntity : BaseEntity
    {
        /// <summary>
        /// 子系统编码
        /// </summary>
        [FieldDescription("子系统编码")]
        [Description("子系统编码")]
        [Column(FieldSystemCode)]
        public string SystemCode { get; set; } = "Base";

        /// <summary>
        /// 组织机构主键
        /// </summary>
        [FieldDescription("组织机构主键")]
        [Description("组织机构主键")]
        [Column(FieldOrganizationId)]
        public int OrganizationId { get; set; } = 0;

        /// <summary>
        /// 角色编号
        /// </summary>
        [FieldDescription("角色编号")]
        [Description("角色编号")]
        [Column(FieldCode)]
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// 角色名称
        /// </summary>
        [FieldDescription("角色名称")]
        [Description("角色名称")]
        [Column(FieldName)]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 角色分类
        /// </summary>
        [FieldDescription("角色分类")]
        [Description("角色分类")]
        [Column(FieldCategoryCode)]
        public string CategoryCode { get; set; } = string.Empty;

        /// <summary>
        /// 允许编辑
        /// </summary>
        [FieldDescription("允许编辑")]
        [Description("允许编辑")]
        [Column(FieldAllowEdit)]
        public int AllowEdit { get; set; } = 1;

        /// <summary>
        /// 允许删除
        /// </summary>
        [FieldDescription("允许删除")]
        [Description("允许删除")]
        [Column(FieldAllowDelete)]
        public int AllowDelete { get; set; } = 1;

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
            if (dr.TryGetString(FieldSystemCode, out var mappedFieldSystemCode))
            {
                SystemCode = mappedFieldSystemCode;
            }
            if (dr.TryGetInt32(FieldOrganizationId, out var mappedFieldOrganizationId))
            {
                OrganizationId = mappedFieldOrganizationId;
            }
            if (dr.TryGetString(FieldCode, out var mappedFieldCode))
            {
                Code = mappedFieldCode;
            }
            if (dr.TryGetString(FieldName, out var mappedFieldName))
            {
                Name = mappedFieldName;
            }
            if (dr.TryGetString(FieldCategoryCode, out var mappedFieldCategoryCode))
            {
                CategoryCode = mappedFieldCategoryCode;
            }
            if (dr.TryGetInt32(FieldAllowEdit, out var mappedFieldAllowEdit))
            {
                AllowEdit = mappedFieldAllowEdit;
            }
            if (dr.TryGetInt32(FieldAllowDelete, out var mappedFieldAllowDelete))
            {
                AllowDelete = mappedFieldAllowDelete;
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
        /// 角色
        ///</summary>
        [FieldDescription("角色")]
        public const string CurrentTableName = "BaseRole";

        ///<summary>
        /// 表名
        ///</summary>
        public const string CurrentTableDescription = "角色";

        ///<summary>
        /// 子系统编码
        ///</summary>
        public const string FieldSystemCode = "SystemCode";

        ///<summary>
        /// 组织机构主键
        ///</summary>
        public const string FieldOrganizationId = "OrganizationId";

        ///<summary>
        /// 角色编号
        ///</summary>
        public const string FieldCode = "Code";

        ///<summary>
        /// 角色名称
        ///</summary>
        public const string FieldName = "Name";

        ///<summary>
        /// 角色分类
        ///</summary>
        public const string FieldCategoryCode = "CategoryCode";

        ///<summary>
        /// 允许编辑
        ///</summary>
        public const string FieldAllowEdit = "AllowEdit";

        ///<summary>
        /// 允许删除
        ///</summary>
        public const string FieldAllowDelete = "AllowDelete";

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