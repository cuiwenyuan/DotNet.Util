using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using DotNet.Util;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    /// <summary>
    /// 第 10 轮审查（兼容性 + 性能）回归测试。
    /// 切换 CurrentCulture 的用例归入 CompatibilitySwitchTestCollection 串行执行，避免并行干扰。
    /// </summary>
    [Collection(CompatibilitySwitchTestCollection.Name)]
    public class Round10FixTests
    {
        [Fact]
        public void BaseUtil_ChangeType_UsesInvariantCulture()
        {
            var saved = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                Assert.Equal(1234.56d, BaseUtil.ChangeType("1234.56", typeof(double)));
                Assert.Equal("1234.56", BaseUtil.ChangeType(1234.56d, typeof(string)));
            }
            finally
            {
                CultureInfo.CurrentCulture = saved;
            }
        }

        [Fact]
        public void KeywordAndCodeStyle_UseInvariantCulture()
        {
            var saved = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
                Assert.True(BaseUtil.IsKeywords("id"));
                Assert.Equal("Id", StringUtil.ConvertToPascal("id", "_"));
                Assert.Equal("id", StringUtil.ConvertToCamel("id", "_"));
            }
            finally
            {
                CultureInfo.CurrentCulture = saved;
            }
        }

        [Fact]
        public void DataTableToJson_DateTime_UsesInvariantCulture()
        {
            var saved = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("th-TH");
                var dt = new DataTable();
                dt.Columns.Add("Time", typeof(DateTime));
                dt.Rows.Add(new DateTime(2026, 12, 26, 10, 20, 30));
                var json = JsonUtil.DataTableToJson(dt);
                // Newtonsoft 13 默认输出 ISO 日期；无论 ISO 还是 MicrosoftDateFormat 分支，均不应出现佛历年份
                Assert.Contains("2026-12-26", json);
                Assert.DoesNotContain("2569", json);
            }
            finally
            {
                CultureInfo.CurrentCulture = saved;
            }
        }

        [Fact]
        public void ObjectToJson_ProducesValidJson()
        {
            var json = JsonUtil.ObjectToJson(new Dictionary<string, object> { ["中文"] = "值\" escapes", ["Num"] = 1.5 });
            Assert.Contains("\"Num\":1.5", json);
            Assert.Contains("中文", json);
        }

        private class SimpleRow
        {
            public int Id { get; set; }
        }

        [Fact]
        public void ToAnyList_CachesUnknownColumnWithoutThrowing()
        {
            var dt = new DataTable();
            dt.Columns.Add("Id", typeof(int));
            dt.Columns.Add("UnknownColumn", typeof(string));
            dt.Rows.Add(1, "x");
            dt.Rows.Add(2, "y");
            using var dr = dt.CreateDataReader();
            var list = dr.ToAnyList<SimpleRow>();
            Assert.Equal(2, list.Count);
            Assert.Equal(1, list[0].Id);
            Assert.Equal(2, list[1].Id);
        }

#if NET8_0_OR_GREATER
        [Fact]
        public void Net8_CompilerSymbolFix_ExposesPreviouslyMissingTypes()
        {
            var asm = typeof(BaseUtil).Assembly;
            Assert.NotNull(asm.GetType("DotNet.Util.AssemblyUtil"));
            Assert.NotNull(asm.GetType("DotNet.Util.HttpContextUtil"));
            Assert.NotNull(asm.GetType("DotNet.Util.DrawingUtil"));

            // RegistryUtil 在 net8.0 已编译 Windows 注册表读取分支（只读检查，不写注册表）
            Assert.True(RegistryUtil.Exists("Software", "Microsoft"));
            RegistryUtil.GetValue("CurrentVersion");
        }

        [Fact]
        public void MemoryUtil_Remove_NonExistentKey_ReturnsFalse()
        {
            var key = "__round10_missing__" + Guid.NewGuid().ToString("N");
            Assert.False(MemoryUtil.Remove(key));
            MemoryUtil.Set(key, "v");
            Assert.True(MemoryUtil.Remove(key));
            Assert.False(MemoryUtil.Remove(key));
        }

        [Fact]
        public void MemoryUtil_SearchByRegex_ReusesCachedRegex()
        {
            var key = "__round10_regex__" + Guid.NewGuid().ToString("N");
            MemoryUtil.Set(key, "v");
            var pattern = "^" + key + "$";
            Assert.Contains(key, MemoryUtil.SearchByRegex(pattern));
            Assert.Contains(key, MemoryUtil.SearchByRegex(pattern));
            MemoryUtil.Remove(key);
        }
#endif
    }
}
