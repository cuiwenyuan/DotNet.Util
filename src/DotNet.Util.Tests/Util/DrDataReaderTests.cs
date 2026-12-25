using System.Data;
using DotNet.Model;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    /// <summary>
    /// DrDataReader 测试（IDataReader 包装器，使用内存 DataTable 构造 IDataReader）
    /// </summary>
    public class DrDataReaderTests
    {
        private static DataTable CreateTable()
        {
            var dt = new DataTable("t");
            dt.Columns.Add("Id", typeof(int));
            dt.Columns.Add("Name", typeof(string));
            dt.Columns.Add("Remark", typeof(string));
            dt.Rows.Add(1, "Troy", DBNull.Value);
            dt.Rows.Add(2, "Cui", "ok");
            return dt;
        }

        /// <summary>
        /// 返回已定位到第一行的 IDataReader
        /// </summary>
        private static IDataReader CreateReaderOnFirstRow()
        {
            var reader = CreateTable().CreateDataReader();
            reader.Read();
            return reader;
        }

        [Fact]
        public void Indexer_ByName_ReturnsCurrentRowValue()
        {
            using var reader = CreateReaderOnFirstRow();
            var dr = new DrDataReader(reader);

            Assert.Equal(1, Convert.ToInt32(dr["Id"]));
            Assert.Equal("Troy", dr["Name"].ToString());
        }

        [Fact]
        public void Indexer_ByOrdinal_ReturnsCurrentRowValue()
        {
            using var reader = CreateReaderOnFirstRow();
            var dr = new DrDataReader(reader);

            Assert.Equal(1, Convert.ToInt32(dr[0]));
            Assert.Equal("Troy", dr[1].ToString());
        }

        [Fact]
        public void Indexer_NullColumn_ReturnsDbNull()
        {
            using var reader = CreateReaderOnFirstRow();
            var dr = new DrDataReader(reader);

            Assert.Equal(DBNull.Value, dr["Remark"]);
        }

        [Fact]
        public void Indexer_FollowsReaderPosition()
        {
            using var reader = CreateReaderOnFirstRow();
            var dr = new DrDataReader(reader);
            Assert.Equal("Troy", dr["Name"].ToString());

            reader.Read();

            Assert.Equal("Cui", dr["Name"].ToString());
            Assert.Equal("ok", dr["Remark"].ToString());
        }

        [Fact]
        public void ContainsColumn_IsCaseInsensitive()
        {
            using var reader = CreateReaderOnFirstRow();
            var dr = new DrDataReader(reader);

            Assert.True(dr.ContainsColumn("Name"));
            // 源码使用 OrdinalIgnoreCase 比较（兼容 Oracle 自动大写）
            Assert.True(dr.ContainsColumn("NAME"));
            Assert.True(dr.ContainsColumn("id"));
        }

        [Fact]
        public void ContainsColumn_MissingColumn_ReturnsFalse()
        {
            using var reader = CreateReaderOnFirstRow();
            var dr = new DrDataReader(reader);

            Assert.False(dr.ContainsColumn("NotExists"));
        }

        [Fact]
        public void NextResult_SameFieldCount_ClearsOrdinalCache()
        {
            var ds = new System.Data.DataSet();
            var first = new DataTable("First");
            first.Columns.Add("X", typeof(int));
            first.Columns.Add("Y", typeof(string));
            first.Rows.Add(10, "ten");
            ds.Tables.Add(first);

            var second = new DataTable("Second");
            second.Columns.Add("P", typeof(string));
            second.Columns.Add("Q", typeof(string));
            second.Rows.Add("hello", "world");
            ds.Tables.Add(second);

            using var rawReader = ds.CreateDataReader();
            var dr = new DrDataReader(rawReader);
            Assert.True(rawReader.Read());
            Assert.True(dr.TryGetInt32("X", out var x));
            Assert.Equal(10, x);

            // 用包装器自带的 NextResult 切换：即使两个结果集列数相同（都是 2 列），也不串用旧序号
            Assert.True(dr.NextResult());
            Assert.True(rawReader.Read());
            Assert.True(dr.TryGetString("P", out var p));
            Assert.Equal("hello", p);
            Assert.True(dr.TryGetString("Q", out var q));
            Assert.Equal("world", q);
            Assert.False(dr.TryGetString("Y", out _));
        }

        [Fact]
        public void RawNextResult_WithClearCache_AndTypeChange_DoesNotThrowInvalidCast()
        {
            var ds = new System.Data.DataSet();
            var first = new DataTable("First");
            first.Columns.Add("Id", typeof(int));
            first.Columns.Add("Name", typeof(string));
            first.Rows.Add(1, "A");
            ds.Tables.Add(first);

            var second = new DataTable("Second");
            second.Columns.Add("Name", typeof(int));
            second.Columns.Add("Code", typeof(string));
            second.Rows.Add(99, "B");
            ds.Tables.Add(second);

            using var rawReader = ds.CreateDataReader();
            var dr = new DrDataReader(rawReader);
            rawReader.Read();
            Assert.True(dr.TryGetString("Name", out var name1));
            Assert.Equal("A", name1);

            // 外部直接操作底层 reader 后调用 ClearCache，且 Name 列类型由 string 变为 int 也不抛 InvalidCastException
            Assert.True(rawReader.NextResult());
            dr.ClearCache();
            Assert.True(rawReader.Read());
            Assert.True(dr.TryGetInt32("Name", out var name2));
            Assert.Equal(99, name2);
        }
    }
}
