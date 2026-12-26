using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using DotNet.Business;
using DotNet.Util;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    /// <summary>
    /// 第 15 轮复查修复回归用例
    /// </summary>
    public class Round15FixTests
    {
        public class R15Entity
        {
            public string Name { get; set; }
            public int Age { get; set; }
            public decimal Amount { get; set; }
            public Guid Id { get; set; }
            public DateTime Birthday { get; set; }
        }

        private static string CreateXlsx(Action<ISheet, IWorkbook> fill)
        {
            var path = Path.Combine(Path.GetTempPath(), "r15_" + Guid.NewGuid().ToString("N") + ".xlsx");
            using (var fs = File.Create(path))
            {
                var wb = new XSSFWorkbook();
                var sheet = wb.CreateSheet("S");
                fill(sheet, wb);
                wb.Write(fs);
            }
            return path;
        }

        [Fact]
        public void ImportUtil_NumericCell_WithoutDateFormat_ReturnsNumber()
        {
            var path = CreateXlsx((sheet, wb) =>
            {
                var header = sheet.CreateRow(0);
                header.CreateCell(0).SetCellValue("Value");
                var row = sheet.CreateRow(1);
                row.CreateCell(0).SetCellValue(123.0);
            });
            try
            {
                var dt = ImportUtil.ImportExcel(path);
                // 修复 R15-3：原实现 NPOI DateCellValue 会把 123 当成 1900/5/2 日期
                Assert.Equal("123", dt.Rows[0]["Value"].ToString());
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void ImportUtil_NumericCell_WithDateFormat_ReturnsDate()
        {
            var path = CreateXlsx((sheet, wb) =>
            {
                var header = sheet.CreateRow(0);
                header.CreateCell(0).SetCellValue("Value");
                var row = sheet.CreateRow(1);
                var cell = row.CreateCell(0);
                cell.SetCellValue(new DateTime(2026, 12, 26, 21, 30, 0));
                var style = wb.CreateCellStyle();
                style.DataFormat = wb.CreateDataFormat().GetFormat("yyyy-mm-dd hh:mm:ss");
                cell.CellStyle = style;
            });
            try
            {
                var dt = ImportUtil.ImportExcel(path);
                var text = dt.Rows[0]["Value"].ToString();
                Assert.Contains("2026", text);
                Assert.DoesNotContain("1900", text);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void ExcelUtil_ExcelToDataTable_WithMissingRowInBetween_DoesNotThrow()
        {
            var path = CreateXlsx((sheet, wb) =>
            {
                var header = sheet.CreateRow(0);
                header.CreateCell(0).SetCellValue("Name");
                var row1 = sheet.CreateRow(1);
                row1.CreateCell(0).SetCellValue("A");
                // 第 2 行留空（GetRow(2) 为 null），第 3 行有数据
                var row3 = sheet.CreateRow(3);
                row3.CreateCell(0).SetCellValue("B");
            });
            try
            {
                var dt = ExcelUtil.ExcelToDataTable(path);
                Assert.NotNull(dt);
                Assert.Equal(2, dt.Rows.Count);
                Assert.Equal("A", dt.Rows[0][0].ToString());
                Assert.Equal("B", dt.Rows[1][0].ToString());
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void ExcelUtil_ExcelToDataTable_EmptySheet_ReturnsEmptyTable()
        {
            var path = CreateXlsx((sheet, wb) =>
            {
                // 仅有空表，无任何行
            });
            try
            {
                var dt = ExcelUtil.ExcelToDataTable(path);
                Assert.NotNull(dt);
                Assert.Equal(0, dt.Rows.Count);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void ExcelUtil_ExcelToEntityList_ConvertsTextNumericGuidAndDate()
        {
            var guid = Guid.NewGuid();
            var path = CreateXlsx((sheet, wb) =>
            {
                var header = sheet.CreateRow(0);
                header.CreateCell(0).SetCellValue("姓名");
                header.CreateCell(1).SetCellValue("年龄");
                header.CreateCell(2).SetCellValue("金额");
                header.CreateCell(3).SetCellValue("编号");
                header.CreateCell(4).SetCellValue("生日");

                var row = sheet.CreateRow(1);
                row.CreateCell(0).SetCellValue("Troy");
                // 文本单元格转 int：原实现访问 NumericCellValue 会抛 InvalidOperationException
                row.CreateCell(1).SetCellValue("42");
                row.CreateCell(2).SetCellValue(12.5);
                // 文本单元格转 Guid：原实现 Convert.ChangeType 不支持 Guid，必失败
                row.CreateCell(3).SetCellValue(guid.ToString());
                var dateCell = row.CreateCell(4);
                dateCell.SetCellValue(new DateTime(2026, 12, 26, 21, 30, 0));
                var style = wb.CreateCellStyle();
                style.DataFormat = wb.CreateDataFormat().GetFormat("yyyy-mm-dd hh:mm:ss");
                dateCell.CellStyle = style;
            });
            try
            {
                var cellHeader = new Dictionary<string, string>
                {
                    { "Name", "姓名" },
                    { "Age", "年龄" },
                    { "Amount", "金额" },
                    { "Id", "编号" },
                    { "Birthday", "生日" }
                };
                var list = ExcelUtil.ExcelToEntityList<R15Entity>(cellHeader, path, out var errorMsg);
                Assert.Single(list);
                Assert.Equal("Troy", list[0].Name);
                Assert.Equal(42, list[0].Age);
                Assert.Equal(12.5m, list[0].Amount);
                Assert.Equal(guid, list[0].Id);
                Assert.Equal(new DateTime(2026, 12, 26, 21, 30, 0), list[0].Birthday);
                Assert.True(errorMsg.Length == 0, errorMsg.ToString());
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void LogonStatistics_AccumulatesCountsAndUniqueUsers()
        {
            var oldLogonStatistics = BaseSystemInfo.LogonStatistics;
            BaseSystemInfo.LogonStatistics = true;
            try
            {
                var monthKey = DateTime.Now.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                var userCountKey = "Logon:Count:" + monthKey;
                var uniqueKey = "Logon:UserCount:" + monthKey;
                var companyKey = "Logon:CompanyCount:" + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                var before = CacheUtil.Get<int>(userCountKey);
                var userId = Guid.NewGuid().ToString("N");
                var companyId = Guid.NewGuid().ToString("N");

                // 修复 R15-2：原实现 HashSet 为 null 时 NRE、把 Add 的 bool 写回缓存、CacheUtil.Set 未传 1 年 TTL
                BaseUserManager.LogonStatistics(new BaseUserInfo { Id = userId, CompanyId = companyId });
                BaseUserManager.LogonStatistics(new BaseUserInfo { Id = userId, CompanyId = companyId });

                Assert.Equal(before + 2, CacheUtil.Get<int>(userCountKey));
                var unique = CacheUtil.Get<HashSet<string>>(uniqueKey);
                Assert.NotNull(unique);
                Assert.Contains(userId, unique);
                var companies = CacheUtil.Get<HashSet<string>>(companyKey);
                Assert.NotNull(companies);
                Assert.Contains(companyId, companies);
            }
            finally
            {
                BaseSystemInfo.LogonStatistics = oldLogonStatistics;
            }
        }

        [Fact]
        public void Validation_NullInputs_ReturnFalseInsteadOfThrowing()
        {
#if NETFRAMEWORK
            // Utils 的字符串校验方法仅在 net4x 目标中编译
            Assert.False(Utils.IsValidEmail(null));
            Assert.False(Utils.IsValidDoEmail(null));
            Assert.False(Utils.IsUrl(null));
            Assert.False(Utils.IsBase64String(null));
            Assert.False(Utils.IsSafeSqlString(null));
            Assert.False(Utils.IsSafeUserInfoString(null));
            Assert.False(Utils.IsTime(null));
            Assert.False(Utils.IsIp(null));
            Assert.False(Utils.IsIpSect(null));
            Assert.False(Utils.IsDateString(null));
            Assert.False(Utils.IsInt(null));
            Assert.False(Utils.IsImgFilename(null));
            Assert.False(Utils.IsCompriseStr(null, "a,b", ","));
            Assert.Equal(string.Empty, Utils.GetEmailHostName(null));
#endif
            Assert.False(ValidateUtil.CheckFolderName(null));
            Assert.False(ValidateUtil.CheckFileName(null));
            Assert.False(Validation.CheckFolderName(null));
            Assert.False(Validation.CheckFileName(null));
        }

        [Fact]
        public void DateFormatting_UsesInvariantCulture_UnderThaiCulture()
        {
            var oldCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("th-TH");
#if NETFRAMEWORK
                Assert.Equal("2026-12-26 21:30:00", Utils.GetStandardDateTime("2026-12-26 21:30:00", "yyyy-MM-dd HH:mm:ss"));
#endif
                Assert.Equal("2026-12-26 21:30", DateUtil.ToString(new DateTime(2026, 12, 26, 21, 30, 0), "yyyy-MM-dd HH:mm"));
#if NETFRAMEWORK
                Assert.Equal("2026-12-26", Utils.GetDate("2026-12-26 21:30:00", ""));
#endif
            }
            finally
            {
                CultureInfo.CurrentCulture = oldCulture;
            }
        }

        [Fact]
        public void FileUtil_Formatting_UsesInvariantCulture()
        {
            var oldCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                Assert.Equal("1.0M", FileUtil.GetFriendlyFileSize(1024 * 1024));

                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
                Assert.Equal("image/png", FileUtil.GetMimeType(".PNG"));
                Assert.Equal("application/pdf", FileUtil.GetMimeType(".PDF"));
                Assert.Equal(string.Empty, FileUtil.GetMimeType(null));
            }
            finally
            {
                CultureInfo.CurrentCulture = oldCulture;
            }
        }

#if NETFRAMEWORK
        [Fact]
        public void Utils_IsCompriseStr_UsesOrdinalIgnoreCase_UnderTurkishCulture()
        {
            var oldCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
                // 原实现 ToLower() 在 tr-TR 下把 "FILE" 变成 "fıle"，与 "file" 不匹配
                Assert.True(Utils.IsCompriseStr("FILE", "file,txt", ","));
                Assert.Equal(1, Utils.GetInArrayId("FILE", new[] { "x", "file" }, true));
            }
            finally
            {
                CultureInfo.CurrentCulture = oldCulture;
            }
        }
#endif

        [Fact]
        public void DateUtil_GetLocalTime_RoundTripsWithGetTimeStamp()
        {
            var timestamp = DateUtil.GetTimeStamp();
            var local = DateUtil.GetLocalTime(timestamp);
            Assert.True(Math.Abs((DateTime.Now - local).TotalSeconds) < 5, "GetLocalTime 与 GetTimeStamp 不对称：" + local);
        }

        [Fact]
        public void SecretUtil_VerifyData_InvalidBase64_ReturnsFalse()
        {
            Assert.False(SecretUtil.VerifyData("data", "not-base64!!", "also-not-base64!!"));
            Assert.False(SecretUtil.VerifyData("data", null, null));
            Assert.Null(SecretUtil.SqlSafe(null));
            Assert.Equal("a''b", SecretUtil.SqlSafe("a'b"));
        }

        [Fact]
        public void ExcelUtil_Npoi_FormulaCell_UsesCachedValue()
        {
            var path = CreateXlsx((sheet, wb) =>
            {
                var header = sheet.CreateRow(0);
                header.CreateCell(0).SetCellValue("Value");
                var row = sheet.CreateRow(1);
                row.CreateCell(0).SetCellFormula("1+2");
            });
            try
            {
                var dt = ExcelUtil.ExcelToDataTable(path);
                Assert.NotNull(dt);
                Assert.Single(dt.Rows);
                // NPOI 不会计算公式，新写出的公式单元格缓存值为 0；
                // 修复后返回缓存结果而不是原来的原始公式 "=1+2"
                Assert.Equal("0", dt.Rows[0][0].ToString());
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
