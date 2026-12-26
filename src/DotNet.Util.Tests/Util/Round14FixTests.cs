using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Xml;
using DotNet.Util;
using DotNet.Util.Tests.Db;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    public class Round14FixTests
    {
        [Fact]
        public void SqlBuilder_SetWhere_DoesNotStripAndroidPrefix()
        {
            var builder = new SqlBuilder(CurrentDbType.SqlServer);
            builder.BeginSelect("Demo");
            builder.SetWhere("ANDROID = 1");
            Assert.Equal("SELECT * FROM Demo WHERE ANDROID = 1", builder.PrepareCommand(out _));
        }

        [Fact]
        public void SqlBuilder_SetWhere_StillStripsLeadingAndKeyword()
        {
            var builder = new SqlBuilder(CurrentDbType.SqlServer);
            builder.BeginSelect("Demo");
            builder.SetWhere("  AND Id = 1");
            Assert.Equal("SELECT * FROM Demo WHERE Id = 1", builder.PrepareCommand(out _));
        }

        [Fact]
        public void DbHelper_OpenAsync_InTransaction_Throws()
        {
            var helper = new TestDbHelper { InTransaction = true };
            Assert.Throws<InvalidOperationException>(() => helper.OpenAsync("Server=.;Database=Test;"));
        }

#if NETFRAMEWORK
        [Fact]
        public void Utils_ReplaceString_TreatsReplacementLiterally()
        {
            Assert.Equal("cost $2", Utils.ReplaceString("cost $1", "$1", "$2", false));
            Assert.Equal("$9", Utils.ReplaceString("abc", "abc", "$9", false));
        }
#endif

        [Fact]
        public void XmlUtil_CreateXmlFile_WithBareFileName_Succeeds()
        {
            var name = "r14_bare_" + Guid.NewGuid().ToString("N") + ".xml";
            try
            {
                Assert.True(XmlUtil.CreateXmlFile(name, "<root/>", null));
                Assert.True(File.Exists(name));
            }
            finally
            {
                if (File.Exists(name)) File.Delete(name);
            }
        }

        [Fact]
        public void StringUtil_ReplaceFirst_TreatsDelimiterLiterally()
        {
            Assert.Equal("a-b.c", StringUtil.ReplaceFirst("a.b.c", ".", "-"));
            Assert.Equal("a-b_c", StringUtil.ReplaceFirst("a_b_c", "_", "-"));
        }

        [Fact]
        public void UserConfigUtil_SetValue_ToleratesAddNodeWithoutKeyAttribute()
        {
            var doc = new XmlDocument();
            doc.LoadXml("<appSettings><add value=\"v\"/><add key=\"K\" value=\"old\"/></appSettings>");
            Assert.True(UserConfigUtil.SetValue(doc, "//appSettings/add", "K", "new", true));
            var node = doc.SelectSingleNode("//appSettings/add[@key='K']");
            Assert.NotNull(node);
            Assert.Equal("new", node.Attributes["value"].Value);
        }

        [Fact]
        public void TraceabilityUtil_UnMixup_EmptyOrNull_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => TraceabilityUtil.UnMixup(string.Empty));
            Assert.Throws<ArgumentException>(() => TraceabilityUtil.UnMixup(null));
        }

        private sealed class IndexedRow
        {
            public int Id { get; set; }
            public string this[int index] => "x";
        }

        [Fact]
        public void ListUtil_ListToDataTable_SkipsIndexerProperties()
        {
            var dt = ListUtil.ListToDataTable(new List<IndexedRow> { new IndexedRow { Id = 1 } });
            Assert.Single(dt.Columns);
            Assert.Equal("Id", dt.Columns[0].ColumnName);
            Assert.Single(dt.Rows);
            Assert.Equal(1, dt.Rows[0]["Id"]);
        }

        [Fact]
        public void CalculateExpression_DeepNesting_ThrowsInsteadOfStackOverflow()
        {
            var expression = new string('(', 200) + "1" + new string(')', 200);
            Assert.Throws<ArgumentException>(() => CalculateExpression.Calculate(expression));
        }

        [Fact]
        public void CsvUtil_ExportCsv_DoesNotMutateCallerFieldList()
        {
            var dt = new DataTable("Demo");
            dt.Columns.Add("Id", typeof(int));
            dt.Rows.Add(1);
            var fields = new Dictionary<string, string> { { "Id", "编号" }, { "Missing", "不存在" } };
            var file = Path.Combine(Path.GetTempPath(), "r14_" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                CsvUtil.ExportCsv(dt, file, fields);
                Assert.Equal(2, fields.Count);
                Assert.True(File.Exists(file));
            }
            finally
            {
                if (File.Exists(file)) File.Delete(file);
            }
        }
    }
}
