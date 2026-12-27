using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Xml;
using DotNet.Model;
using DotNet.Util;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    /// <summary>
    /// 第 18 轮复查修复回归用例
    /// </summary>
    [Collection(CompatibilitySwitchTestCollection.Name)]
    public class Round18FixTests
    {
        #region R18-1 BaseEntity.IsValid 不再依赖外部注册 CodePages
        private class R18Entity : BaseEntity
        {
            protected override BaseEntity GetFrom(IDataRow dr)
            {
                GetBase(dr);
                return this;
            }

            [System.ComponentModel.DataAnnotations.StringLength(5, ErrorMessage = "Name 不能超过 5 个字符")]
            public string Name { get; set; } = string.Empty;
        }

        [Fact]
        public void BaseEntity_IsValid_WorksWithDefaultGb2312Encoding()
        {
            var entity = new R18Entity { Name = "abc" };
            Assert.True(entity.IsValid(out var message));
            Assert.Equal(string.Empty, message);

            var tooLong = new R18Entity { Name = "abcdefghij" };
            Assert.False(tooLong.IsValid(out _));
        }
        #endregion

        #region R18-2 BaseUserInfo.GetUrl / GetUserParameter
        [Fact]
        public void BaseUserInfo_GetUrl_AbsoluteUrls_NotPrefixedWithWebHost()
        {
            var user = new BaseUserInfo();
            Assert.Equal("https://example.com/a", user.GetUrl("https://example.com/a"));
            Assert.Equal("http://example.com/a", user.GetUrl("http://example.com/a"));
            Assert.Equal("//cdn.example.com/a.js", user.GetUrl("//cdn.example.com/a.js"));
            // 相对路径仍然拼 WebHost
            Assert.Equal(BaseSystemInfo.WebHost + "/Home/Index", user.GetUrl("/Home/Index"));
        }

        [Fact]
        public void BaseUserInfo_GetUserParameter_CodeKeywordInPath_StillAppendsCode()
        {
            var user = new BaseUserInfo();
            // 路径里含 code 子串不应被误判为"已带 code 参数"
            Assert.Equal("http://host/decode/list?code=abc", user.GetUserParameter("http://host/decode/list", "abc"));
            Assert.Equal("http://host/barcode?x=1&code=abc", user.GetUserParameter("http://host/barcode?x=1", "abc"));
        }

        [Fact]
        public void BaseUserInfo_GetUserParameter_ExistingCodeParam_NotDuplicated()
        {
            var user = new BaseUserInfo();
            Assert.Equal("http://host/x?code=zzz", user.GetUserParameter("http://host/x?code=zzz", "abc"));
            Assert.Equal("http://host/x?a=1&code=zzz", user.GetUserParameter("http://host/x?a=1&code=zzz", "abc"));
        }

        [Fact]
        public void BaseUserInfo_GetUserParameter_Placeholder_IsReplaced()
        {
            var user = new BaseUserInfo();
            Assert.Equal("http://host/x?code=abc", user.GetUserParameter("http://host/x?code={code}", "abc"));
            Assert.Equal("http://host/x?a=1&code=abc", user.GetUserParameter("http://host/x?a=1&code={code}", "abc"));
        }
        #endregion

        #region R18-4 Utils.CutString 空值
#if NETFRAMEWORK
        // Utils.CutString 仅在 NET462_OR_GREATER 内编译
        [Fact]
        public void Utils_CutString_NullString_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, Utils.CutString(null, 0, 5));
            Assert.Equal(string.Empty, Utils.CutString(null, 3, 5));
            Assert.Equal("bc", Utils.CutString("abcd", 1, 2));
        }
#endif
        #endregion

        #region R18-5 ValidateUtil 校验空值语义
        [Fact]
        public void ValidateUtil_IsTelephone_EmptyOrInvalid_ReturnsFalse()
        {
            Assert.False(ValidateUtil.IsTelephone(null));
            Assert.False(ValidateUtil.IsTelephone(string.Empty));
            Assert.False(ValidateUtil.IsTelephone("---"));
            Assert.False(ValidateUtil.IsTelephone("abc123"));
            Assert.True(ValidateUtil.IsTelephone("021-12345678"));
            Assert.True(ValidateUtil.IsTelephone("12345678"));
        }

        [Fact]
        public void ValidateUtil_CheckPasswordStrength_Empty_ReturnsFalse()
        {
            Assert.False(ValidateUtil.CheckPasswordStrength(null));
            Assert.False(ValidateUtil.CheckPasswordStrength(string.Empty));
            Assert.False(ValidateUtil.CheckPasswordStrength("abc123"));
            Assert.False(ValidateUtil.CheckPasswordStrength("abcd1234"));
            Assert.True(ValidateUtil.CheckPasswordStrength("abcd5678"));
        }
        #endregion

        #region R18-6 JsonSplit 转义还原
        [Fact]
        public void JsonUtil_Split_UnescapesJsonSequences()
        {
            var dic = JsonUtil.Split("{\"a\":\"x\\ny\",\"b\":\"t\\tt\",\"c\":\"\\u4e2d\\u6587\",\"d\":\"p\\\\q\",\"e\":\"say \\\"hi\\\"\",\"f\":\"\\/\"}");
            Assert.NotNull(dic);
            Assert.Equal("x\ny", dic["a"]);
            Assert.Equal("t\tt", dic["b"]);
            Assert.Equal("中文", dic["c"]);
            Assert.Equal("p\\q", dic["d"]);
            Assert.Equal("say \"hi\"", dic["e"]);
            Assert.Equal("/", dic["f"]);
        }

        [Fact]
        public void JsonUtil_Split_PlainAndNestedValues_Unchanged()
        {
            var dic = JsonUtil.Split("{\"name\":\"Troy\",\"age\":30,\"child\":{\"k\":\"v\"}}");
            Assert.NotNull(dic);
            Assert.Equal("Troy", dic["name"]);
            Assert.Equal("30", dic["age"]);
            Assert.Equal("{\"k\":\"v\"}", dic["child"]);
            Assert.True(JsonUtil.IsJson("{\"name\":\"Troy\"}"));
        }
        #endregion

        #region R18-7 UserConfigUtil.SetValue 返回值
        [Fact]
        public void UserConfigUtil_SetValue_CheckExists_AddsNodeAndReturnsTrue()
        {
            var doc = new XmlDocument();
            doc.LoadXml("<configuration><appSettings></appSettings></configuration>");
            var added = UserConfigUtil.SetValue(doc, "R18NewKey", "v1", checkExists: true);
            Assert.True(added);
            Assert.Equal("v1", UserConfigUtil.GetValue(doc, "R18NewKey"));
            // 已存在时走更新分支，同样返回 true
            Assert.True(UserConfigUtil.SetValue(doc, "R18NewKey", "v2", checkExists: true));
            Assert.Equal("v2", UserConfigUtil.GetValue(doc, "R18NewKey"));
            Assert.Single(doc.SelectNodes("//appSettings/add"));
            // 未传 checkExists 且 key 不存在：不新增、返回 false
            Assert.False(UserConfigUtil.SetValue(doc, "R18Missing", "x"));
        }
        #endregion

        #region R18-8 ExcelUtil
        private static string CreateXlsx(Action<ISheet> fill)
        {
            var path = Path.Combine(Path.GetTempPath(), "r18_" + Guid.NewGuid().ToString("N") + ".xlsx");
            using (var fs = File.Create(path))
            {
                var wb = new XSSFWorkbook();
                var sheet = wb.CreateSheet("S");
                fill(sheet);
                wb.Write(fs);
            }
            return path;
        }

        public class R18ExcelEntity
        {
            public string Name { get; set; }
            public int Age { get; set; }
        }

        [Fact]
        public void ExcelUtil_ExcelToDataTable_DuplicateHeaders_AreUniquified()
        {
            var path = CreateXlsx(sheet =>
            {
                var header = sheet.CreateRow(0);
                header.CreateCell(0).SetCellValue("金额");
                header.CreateCell(1).SetCellValue("金额");
                header.CreateCell(2).SetCellValue("");
                var row = sheet.CreateRow(1);
                row.CreateCell(0).SetCellValue("1");
                row.CreateCell(1).SetCellValue("2");
                row.CreateCell(2).SetCellValue("3");
            });
            try
            {
                var dt = ExcelUtil.ExcelToDataTable(path);
                Assert.NotNull(dt);
                Assert.Equal(3, dt.Columns.Count);
                Assert.Equal("金额", dt.Columns[0].ColumnName);
                Assert.Equal("金额1", dt.Columns[1].ColumnName);
                Assert.Equal("Columns2", dt.Columns[2].ColumnName);
                Assert.Single(dt.Rows);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void ExcelUtil_ExcelToEntityList_KeyWithTrailingDot_DoesNotThrow()
        {
            var path = CreateXlsx(sheet =>
            {
                var header = sheet.CreateRow(0);
                header.CreateCell(0).SetCellValue("姓名");
                header.CreateCell(1).SetCellValue("年龄");
                var row = sheet.CreateRow(1);
                row.CreateCell(0).SetCellValue("Troy");
                row.CreateCell(1).SetCellValue(42);
            });
            try
            {
                var cellHeader = new Dictionary<string, string>
                {
                    { "Sub.", "姓名" },
                    { "Age", "年龄" }
                };
                var list = ExcelUtil.ExcelToEntityList<R18ExcelEntity>(cellHeader, path, out _);
                Assert.Single(list);
                Assert.Equal(42, list[0].Age);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
        #endregion
    }
}
