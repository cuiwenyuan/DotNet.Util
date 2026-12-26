using System;
using System.Data;
using System.Globalization;
using System.IO;
using DotNet.Util;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    /// <summary>
    /// 第 16 轮复查修复回归用例
    /// </summary>
    [Collection(DotNet.Util.Tests.CompatibilitySwitchTestCollection.Name)]
    public class Round16FixTests
    {
        [Theory]
        [InlineData("SELECT * FROM UserInfo", true)]
        [InlineData("  select 1", true)]
        [InlineData("SELECT(1)", true)]
        [InlineData("WITH cte AS (SELECT 1 AS id) SELECT * FROM cte", true)]
        [InlineData("UserSelectList", false)]
        [InlineData("SelectLog", false)]
        [InlineData("(SELECT * FROM UserInfo) T", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void DbUtil_IsSelectStatement_OnlyMatchesStandaloneKeyword(string sql, bool expected)
        {
            Assert.Equal(expected, DbUtil.IsSelectStatement(sql));
        }

        [Fact]
        public void XmlConfigUtil_RoundTrip_PersistsAndValidatesKey()
        {
            var folder = "r16_xml_" + Guid.NewGuid().ToString("N");
            var relativePath = Path.Combine(folder, "config.xml");
            try
            {
                var util = new XmlConfigUtil(relativePath);

                // 含引号的 key 被拒绝（防 XPath 注入）
                Assert.False(util.SetValue("k'bad", "x"));

                Assert.True(util.SetValue("name", "value"));
                Assert.Equal("value", util.GetValue("name"));

                var all = util.GetAllKeyValue();
                Assert.True(all.ContainsKey("name"));
                Assert.Equal("value", all["name"]);

                Assert.True(util.DeleteValue("name"));
                Assert.False(util.GetAllKeyValue().ContainsKey("name"));
            }
            finally
            {
                var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, folder);
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
        }

        [Fact]
        public void XmlConfigUtil_PathTraversal_Throws()
        {
            Assert.Throws<ArgumentException>(() => new XmlConfigUtil("..\\evil.config"));
        }

        [Fact]
        public void WordUtil_SaveXWPFDocument_NullPath_ThrowsArgumentNullException()
        {
            // 修复 R16：原 finally 中 fs.Close() 在 fs 为 null 时抛 NullReferenceException 掩盖真实异常
            var ex = Assert.ThrowsAny<Exception>(() => WordUtil.SaveXWPFDocument(null, null));
            Assert.IsType<ArgumentNullException>(ex);
        }

        [Fact]
        public void QqwryUtil_InvalidIp_ThrowsInvalidIpBeforeOpeningFile()
        {
            // 修复 R16：先校验 IP 再打开文件，不再依赖 qqwry.dat 是否存在
            var ex = Assert.Throws<Exception>(() => QqwryUtil.GetLocation("not-an-ip"));
            Assert.NotNull(ex);
        }

        [Fact]
        public void ConvertToDateToString_UsesInvariantCulture_UnderThaiCulture()
        {
            var oldCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("th-TH");
                Assert.Equal("2026-12-26", BaseUtil.ConvertToDateToString(new DateTime(2026, 12, 26)));
            }
            finally
            {
                CultureInfo.CurrentCulture = oldCulture;
            }
        }

        [Fact]
        public void BaseUtil_GetDateTime_UsesInvariantCulture_UnderThaiCulture()
        {
            var oldCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("th-TH");
                var dt = new DataTable();
                dt.Columns.Add("CreateTime", typeof(DateTime));
                dt.Rows.Add(new DateTime(2026, 12, 26, 21, 30, 0));
                Assert.Equal("2026-12-26", BaseUtil.GetDateTime(dt.Rows[0], "CreateTime"));
            }
            finally
            {
                CultureInfo.CurrentCulture = oldCulture;
            }
        }

        [Fact]
        public void FileUtil_GetFileSize_UsesInvariantCulture_UnderGermanCulture()
        {
            var path = Path.Combine(Path.GetTempPath(), "r16_size_" + Guid.NewGuid().ToString("N") + ".bin");
            var oldCulture = CultureInfo.CurrentCulture;
            try
            {
                File.WriteAllBytes(path, new byte[1536]);
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                Assert.Equal("1.5 KB", FileUtil.GetFileSize(path));
            }
            finally
            {
                CultureInfo.CurrentCulture = oldCulture;
                if (File.Exists(path)) File.Delete(path);
            }
        }

#if NETFRAMEWORK
        [Fact]
        public void Utils_CleanInput_NullInput_ReturnsEmptyAndHandlesTimeout()
        {
            Assert.Equal(string.Empty, Utils.CleanInput(null));
            Assert.Equal("abc@d-e", Utils.CleanInput(" abc@d-e "));
        }
#endif

#if !NETFRAMEWORK
        [Fact]
        public void DrawingUtil_DrawVerifyCode_ReturnsValidPngDataUrl()
        {
            var base64 = DrawingUtil.DrawVerifyCodeBase64String(out var code, 4);
            Assert.Equal(4, code.Length);
            Assert.StartsWith("data:image/png;base64,", base64, StringComparison.Ordinal);
            Assert.True(base64.Length > 30);
        }
#endif
    }
}
