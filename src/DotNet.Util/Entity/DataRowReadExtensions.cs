//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using DotNet.Util;

namespace DotNet.Model
{
    /// <summary>
    /// 按列名读取。列不存在时返回 false，不给属性赋值；列存在时（含 DBNull）返回 true。
    /// DrDataReader 走序号上的类型化读取，避免每列装箱。其他 IDataRow 仍走原来的 ConvertTo*。
    /// </summary>
    public static class DataRowReadExtensions
    {
        public static bool TryGetString(this IDataRow row, string columnName, out string value)
        {
            if (row is DrDataReader reader)
            {
                return reader.TryReadString(columnName, out value);
            }

            if (row != null && row.ContainsColumn(columnName))
            {
                value = BaseUtil.ConvertToString(row[columnName]);
                return true;
            }

            value = null;
            return false;
        }

        public static bool TryGetInt32(this IDataRow row, string columnName, out int value)
        {
            if (row is DrDataReader reader)
            {
                return reader.TryReadInt32(columnName, out value);
            }

            if (row != null && row.ContainsColumn(columnName))
            {
                value = BaseUtil.ConvertToInt(row[columnName]);
                return true;
            }

            value = 0;
            return false;
        }

        public static bool TryGetNullableInt32(this IDataRow row, string columnName, out int? value)
        {
            if (row is DrDataReader reader)
            {
                return reader.TryReadNullableInt32(columnName, out value);
            }

            if (row != null && row.ContainsColumn(columnName))
            {
                value = BaseUtil.ConvertToNullableInt(row[columnName]);
                return true;
            }

            value = null;
            return false;
        }

        public static bool TryGetNullableByte(this IDataRow row, string columnName, out byte? value)
        {
            if (row is DrDataReader reader)
            {
                return reader.TryReadNullableByte(columnName, out value);
            }

            if (row != null && row.ContainsColumn(columnName))
            {
                value = BaseUtil.ConvertToNullableByteInt(row[columnName]);
                return true;
            }

            value = null;
            return false;
        }

        public static bool TryGetDateTime(this IDataRow row, string columnName, out DateTime value)
        {
            if (row is DrDataReader reader)
            {
                return reader.TryReadDateTime(columnName, out value);
            }

            if (row != null && row.ContainsColumn(columnName))
            {
                value = BaseUtil.ConvertToDateTime(row[columnName]);
                return true;
            }

            value = default;
            return false;
        }

        public static bool TryGetNullableDateTime(this IDataRow row, string columnName, out DateTime? value)
        {
            if (row is DrDataReader reader)
            {
                return reader.TryReadNullableDateTime(columnName, out value);
            }

            if (row != null && row.ContainsColumn(columnName))
            {
                value = BaseUtil.ConvertToNullableDateTime(row[columnName]);
                return true;
            }

            value = null;
            return false;
        }

        public static bool TryGetNullableDecimal(this IDataRow row, string columnName, out decimal? value)
        {
            if (row is DrDataReader reader)
            {
                return reader.TryReadNullableDecimal(columnName, out value);
            }

            if (row != null && row.ContainsColumn(columnName))
            {
                value = BaseUtil.ConvertToNullableDecimal(row[columnName]);
                return true;
            }

            value = null;
            return false;
        }
    }
}
