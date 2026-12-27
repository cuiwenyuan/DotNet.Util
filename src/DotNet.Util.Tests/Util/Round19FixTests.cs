using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using DotNet.Util;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using NPOI.XWPF.UserModel;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    /// <summary>
    /// 第 19 轮复查修复回归测试。
    /// </summary>
    [Collection(MsgTestCollection.Name)]
    public class Round19FixTests
    {
        private static string CreateExcelFile(bool xlsx, Action<ISheet> fill)
        {
            var path = Path.Combine(Path.GetTempPath(), "r19_" + Guid.NewGuid().ToString("N") + (xlsx ? ".xlsx" : ".xls"));
            using (var fs = File.Create(path))
            {
                IWorkbook wb = xlsx ? (IWorkbook)new XSSFWorkbook() : new HSSFWorkbook();
                var sheet = wb.CreateSheet("S");
                fill(sheet);
                wb.Write(fs);
            }
            return path;
        }

        #region R19 ExcelToEntityList 类型支持与子对象实例化

        public class R19TypeEntity
        {
            public long LongValue { get; set; }
            public double DoubleValue { get; set; }
            public bool BoolValue { get; set; }
            public int? NullableInt { get; set; }
            public double? NullableDouble { get; set; }
            public long? NullableLong { get; set; }
        }

        [Fact]
        public void ExcelUtil_ExcelToEntityList_PopulatesLongDoubleBoolAndNullable()
        {
            var path = CreateExcelFile(true, sheet =>
            {
                var header = sheet.CreateRow(0);
                for (var c = 0; c < 6; c++) header.CreateCell(c).SetCellValue("C" + c);
                var row = sheet.CreateRow(1);
                row.CreateCell(0).SetCellValue(123456789012d);
                row.CreateCell(1).SetCellValue(123.45);
                row.CreateCell(2).SetCellValue(true);
                row.CreateCell(3).SetCellValue(42);
                row.CreateCell(4).SetCellValue(6.5);
                row.CreateCell(5).SetCellValue(9876543210d);
            });
            try
            {
                var cellHeader = new Dictionary<string, string>
                {
                    { "LongValue", "C0" },
                    { "DoubleValue", "C1" },
                    { "BoolValue", "C2" },
                    { "NullableInt", "C3" },
                    { "NullableDouble", "C4" },
                    { "NullableLong", "C5" }
                };
                var list = ExcelUtil.ExcelToEntityList<R19TypeEntity>(cellHeader, path, out _);
                Assert.Single(list);
                Assert.Equal(123456789012L, list[0].LongValue);
                Assert.Equal(123.45, list[0].DoubleValue, 6);
                Assert.True(list[0].BoolValue);
                Assert.Equal(42, list[0].NullableInt);
                Assert.Equal(6.5, list[0].NullableDouble);
                Assert.Equal(9876543210L, list[0].NullableLong);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        public class R19SubEntity
        {
            public string Name { get; set; }
        }

        public class R19ParentEntity
        {
            public R19SubEntity Sub { get; set; }
            public string TopName { get; set; }
        }

        [Fact]
        public void ExcelUtil_ExcelToEntityList_NullSubObject_IsInstantiated()
        {
            var path = CreateExcelFile(true, sheet =>
            {
                var header = sheet.CreateRow(0);
                header.CreateCell(0).SetCellValue("姓名");
                header.CreateCell(1).SetCellValue("顶层");
                var row = sheet.CreateRow(1);
                row.CreateCell(0).SetCellValue("Tom");
                row.CreateCell(1).SetCellValue("Root");
            });
            try
            {
                var cellHeader = new Dictionary<string, string>
                {
                    { "Sub.Name", "姓名" },
                    { "TopName", "顶层" }
                };
                var list = ExcelUtil.ExcelToEntityList<R19ParentEntity>(cellHeader, path, out var errorMsg);
                Assert.Single(list);
                Assert.NotNull(list[0].Sub);
                Assert.Equal("Tom", list[0].Sub.Name);
                Assert.Equal("Root", list[0].TopName);
                Assert.True(string.IsNullOrEmpty(errorMsg.ToString()));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        #endregion

        #region R19 WordUtil 模板复制与递归

        [Fact]
        public void WordUtil_CopyRow_TrailingEmptyParagraph_DoesNotDuplicateCellText()
        {
            var doc = new XWPFDocument();
            var table = doc.CreateTable(1, 1);
            var cell = table.GetRow(0).GetCell(0);
            cell.Paragraphs[0].CreateRun().SetText("A{ColA}B");
            cell.AddParagraph(); // 尾部空段落（0 个 Run）

            var copy = WordUtil.CopyRow(table.GetRow(0), table, 1);

            Assert.NotNull(copy);
            Assert.Equal(2, copy.GetCell(0).Paragraphs.Count);
            Assert.Equal("A{ColA}B", copy.GetCell(0).Paragraphs[0].Text);
            Assert.True(string.IsNullOrEmpty(copy.GetCell(0).Paragraphs[1].Text.Trim()));
        }

        [Fact]
        public void WordUtil_ReplaceInParagraph_SharedPictureStream_NotDisposedAndReusable()
        {
            // 1x1 PNG
            var pngBytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");
            using (var ms = new MemoryStream(pngBytes))
            {
                var picture = new WordUtil.Picture { PictureData = ms, FileName = "a.png", PictureType = WordUtil.PictureTypeEnum.PNG };
                var repl = new List<WordUtil.ReplacementBasic>
                {
                    new WordUtil.ReplacementBasic { Placeholder = "{P}", Pictures = new List<WordUtil.Picture> { picture }, Type = WordUtil.PlaceholderTypeEnum.Picture }
                };
                var doc = new XWPFDocument();
                var p1 = doc.CreateParagraph();
                p1.CreateRun().SetText("{P}");
                var p2 = doc.CreateParagraph();
                p2.CreateRun().SetText("{P}");

                WordUtil.ReplaceInParagraph(p1, repl);
                WordUtil.ReplaceInParagraph(p2, repl);

                Assert.True(ms.CanRead); // 调用方的流未被关闭
                using (var outStream = new MemoryStream())
                {
                    doc.Write(outStream); // NPOI Write 会关闭传入流，用 ToArray() 检查内容
                    Assert.True(outStream.ToArray().Length > 0);
                }
            }
        }

        [Fact]
        public void WordUtil_ReplaceInParagraph_SelfReferencingText_DoesNotRecurseInfinitely()
        {
            var doc = new XWPFDocument();
            var paragraph = doc.CreateParagraph();
            paragraph.CreateRun().SetText("{X}");
            var replacements = new List<WordUtil.ReplacementBasic>
            {
                new WordUtil.ReplacementBasic { Placeholder = "{X}", Text = "A{X}", Type = WordUtil.PlaceholderTypeEnum.Text }
            };

            WordUtil.ReplaceInParagraph(paragraph, replacements);

            Assert.Contains("A", paragraph.Text);
        }

        #endregion

        #region R19 Msg 空 culture 回退与 RandomUtil 上界

        [Fact]
        public void Msg_Get_NullOrEmptyCulture_FallsBackToChinese()
        {
            Msg.Clear();
            try
            {
                Assert.Equal("发生未知错误。", Msg.Get("Common.UnknownError", (string)null));
                Assert.Equal("发生未知错误。", Msg.Get("Common.UnknownError", ""));
                Assert.Equal("发生未知错误。", Msg.GetOrDefault("Common.UnknownError", (string)null, "fallback"));
                Assert.Equal("fallback", Msg.GetOrDefault("Missing.Key.Xyz", (string)null, "fallback"));
            }
            finally
            {
                Msg.Clear();
            }
        }

        [Fact]
        public void RandomUtil_GetRandom_MaxIntUpperBound_DoesNotThrow()
        {
            for (var i = 0; i < 200; i++)
            {
                var v = RandomUtil.GetRandom(0, int.MaxValue);
                Assert.InRange(v, 0, int.MaxValue);
            }
            var neg = RandomUtil.GetRandom(int.MinValue, int.MaxValue);
            Assert.InRange(neg, int.MinValue, int.MaxValue);
            Assert.Equal(int.MaxValue, RandomUtil.GetRandom(int.MaxValue, int.MaxValue));
        }

        #endregion

#if NETFRAMEWORK
        #region R19 ImportExcel（仅 net4x）

        [Fact]
        public void ImportExcel_DataRowMissingFirstCell_DoesNotShiftColumns()
        {
            var path = CreateExcelFile(false, sheet =>
            {
                var header = sheet.CreateRow(0);
                header.CreateCell(0).SetCellValue("A");
                header.CreateCell(1).SetCellValue("B");
                header.CreateCell(2).SetCellValue("C");
                var row = sheet.CreateRow(1);
                // 故意不创建第 0 列单元格，使 row.FirstCellNum = 1
                row.CreateCell(1).SetCellValue("b1");
                row.CreateCell(2).SetCellValue("c1");
            });
            try
            {
                var dt = ExcelUtil.ImportExcel(path);
                Assert.Single(dt.Rows);
                Assert.Equal("", dt.Rows[0][0].ToString());
                Assert.Equal("b1", dt.Rows[0][1].ToString());
                Assert.Equal("c1", dt.Rows[0][2].ToString());
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void ImportExcel_DuplicateHeaders_AreUniquified()
        {
            var path = CreateExcelFile(false, sheet =>
            {
                var header = sheet.CreateRow(0);
                header.CreateCell(0).SetCellValue("Code");
                header.CreateCell(1).SetCellValue("Code");
                var row = sheet.CreateRow(1);
                row.CreateCell(0).SetCellValue("v1");
                row.CreateCell(1).SetCellValue("v2");
            });
            try
            {
                var dt = ExcelUtil.ImportExcel(path);
                Assert.Equal(2, dt.Columns.Count);
                Assert.Equal("Code", dt.Columns[0].ColumnName);
                Assert.NotEqual("Code", dt.Columns[1].ColumnName);
                Assert.Equal("v1", dt.Rows[0][0].ToString());
                Assert.Equal("v2", dt.Rows[0][1].ToString());
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        #endregion
#endif
    }
}
