using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Reflection;
using DotNet.Util;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    /// <summary>
    /// 第 17 轮复查修复回归用例
    /// </summary>
    [Collection(DotNet.Util.Tests.CompatibilitySwitchTestCollection.Name)]
    public class Round17FixTests
    {
        [Fact]
        public void EncodingUtil_Detect_DataEndingWithE2AtSecondLastByte_DoesNotThrow()
        {
            // 修复 R17：DetectSuspiciousUTF8SequenceLength 的 buf.Length >= pos + 2 差一，
            // 数据倒数第二字节为 0xE2 且 ANSI 代码页为多字节（zh-CN = 936）会走到该分支并越界访问 buf[pos + 2]
            var oldCulture = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = new CultureInfo("zh-CN");
                var data = new byte[] { 0xE2, 0x39, 0xE2, 0x39, 0x41, 0xE2 };
                var encoding = EncodingUtil.Detect(data);
                Assert.True(encoding == null || encoding.CodePage != 0);

                // 直接调用私有启发式：pos 恰为 Length - 2 且字节为 0xE2，修复前此处越界
                var method = typeof(EncodingUtil).GetMethod("DetectSuspiciousUTF8SequenceLength", BindingFlags.NonPublic | BindingFlags.Static);
                Assert.NotNull(method);
                Assert.Equal(0, (int)method.Invoke(null, new object[] { data, data.Length - 2 }));
            }
            finally
            {
                CultureInfo.CurrentUICulture = oldCulture;
            }
        }

        [Fact]
        public void MailUtil_SplitMailAddresses_HandlesMixedSeparatorsAndWhitespace()
        {
            // 修复 R17：支持逗号/分号（含全角）混用，并去除分隔符前后空白
            var method = typeof(MailUtil).GetMethod("SplitMailAddresses", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(method);

            var result = (string[])method.Invoke(null, new object[] { " a@b.com , c@d.com;e@f.com；f@g.com ，" });
            Assert.Equal(new[] { "a@b.com", "c@d.com", "e@f.com", "f@g.com" }, result);

            Assert.Empty((string[])method.Invoke(null, new object[] { "   " }));
            Assert.Empty((string[])method.Invoke(null, new object[] { null }));
        }

        [Fact]
        public void EncodingUtil_GetEncoding_SupportsGb2312AndGbk()
        {
            // 修复 R17：.NET Core/5+ 下 GBK/GB2312 等 ANSI 代码页需先注册 CodePagesEncodingProvider
            var gb2312 = EncodingUtil.GetEncoding("gb2312");
            Assert.Equal(936, gb2312.CodePage);
            Assert.Equal("中文", gb2312.GetString(gb2312.GetBytes("中文")));

            var gbk = EncodingUtil.GetEncoding("GBK");
            Assert.Equal(936, gbk.CodePage);
        }

        [Fact]
        public void SecretUtil_EncodeBase64_Gb2312_RoundTrips()
        {
            var encoded = SecretUtil.EncodeBase64("gb2312", "中文测试");
            Assert.Equal("中文测试", SecretUtil.DecodeBase64("gb2312", encoded));
        }

        [Fact]
        public void Validation_NullInputs_ReturnFalse()
        {
            // 修复 R17：null 输入不再抛 NRE / ArgumentNullException，统一返回 false
            Assert.False(Validation.IsDateTime(null));
            Assert.False(Validation.IsEmail(null));
            Assert.False(Validation.IsMobile(null));
            Assert.False(Validation.IsPassword(null));
            Assert.False(Validation.IsLoginName(null));
            Assert.False(Validation.IsQq(null));
        }

        [Fact]
        public void Paging_SortDirection_NullFallbackToDesc()
        {
            var paging = new Paging { SortDirection = "asc" };
            Assert.Equal("asc", paging.SortDirection);
            paging.SortDirection = null;
            Assert.Equal("DESC", paging.SortDirection);
        }

        [Fact]
        public void CsvUtil_ExportCsvDataSet_InsertsNewlineBetweenTables()
        {
            // 修复 R17：多表串联时补换行，避免上一张表最后一行与下一张表表头粘连
            var ds = new DataSet();
            var t1 = new DataTable("A");
            t1.Columns.Add("c1");
            t1.Rows.Add("v1");
            var t2 = new DataTable("B");
            t2.Columns.Add("c2");
            t2.Rows.Add("v2");
            ds.Tables.Add(t1);
            ds.Tables.Add(t2);

            var path = Path.Combine(Path.GetTempPath(), "r17_csv_" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                CsvUtil.ExportCsv(ds, path);
                var text = File.ReadAllText(path);
                var lines = text.Replace("\r\n", "\n").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                Assert.Equal(4, lines.Length);
                Assert.Equal("c1", lines[0]);
                Assert.Equal("v1", lines[1]);
                Assert.Equal("c2", lines[2]);
                Assert.Equal("v2", lines[3]);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void ReflectionUtil_ReplaceDataTableColumnType_UsesNewType()
        {
            // 修复 R17：新列类型应取 NewType 而非硬编码 byte[]
            var dt = new DataTable();
            dt.Columns.Add("Id", typeof(int));
            dt.Rows.Add(7);

            ReflectionUtil.ReplaceDataTableColumnType<int, string>(dt, i => "v" + i);

            Assert.Equal(typeof(string), dt.Columns["Id"].DataType);
            Assert.Equal("v7", dt.Rows[0]["Id"]);
        }

        [Fact]
        public void StringUtil_NullInputs_AreHandled()
        {
            // 修复 R17：补充空值防护，不再抛 NRE
            Assert.Null(StringUtil.ConvertToCamel(null, "_"));
            Assert.Equal(string.Empty, StringUtil.StringToUnicode(null));
            Assert.Equal(string.Empty, StringUtil.BytesToHexString(null));
            Assert.Empty(StringUtil.SplitMobile(null));
            Assert.True(StringUtil.IsAllEnglishLetterUpperCase(null));
            Assert.True(StringUtil.IsAllEnglishLetterLowerCase(null));
        }

#if NETFRAMEWORK
        [Fact]
        public void Utils_FormatBytesStr_UsesInvariantCulture()
        {
            var oldCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                Assert.Equal("2K", Utils.FormatBytesStr(2048));
                Assert.Equal("2M", Utils.FormatBytesStr(2097152));
                Assert.Equal("2G", Utils.FormatBytesStr(2147483647));
            }
            finally
            {
                CultureInfo.CurrentCulture = oldCulture;
            }
        }
#endif
    }
}
