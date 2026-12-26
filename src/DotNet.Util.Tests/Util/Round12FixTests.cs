using System;
using System.Data;
using System.Threading.Tasks;
using DotNet.Util;
using Newtonsoft.Json.Linq;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    public class Round12FixTests
    {
        [Fact]
        public void DownloadPicture_RejectsParentTraversalFolder()
        {
            Assert.Throws<ArgumentException>(() =>
                HttpUtil.DownloadPicture("http://127.0.0.1:1/a.png", out _, folder: "../escape"));
        }

        [Fact]
        public void DownloadPicture_RejectsRootedFolder()
        {
            Assert.Throws<ArgumentException>(() =>
                HttpUtil.DownloadPicture("http://127.0.0.1:1/a.png", out _, folder: "/etc"));
        }

        [Fact]
        public void DataTableToJson_WithDateTime_ProducesValidJson()
        {
            var dt = new DataTable("Events");
            dt.Columns.Add("Name", typeof(string));
            dt.Columns.Add("Time", typeof(DateTime));
            dt.Rows.Add("demo", new DateTime(2026, 12, 26, 10, 20, 30));

            var json = JsonUtil.DataTableToJson(dt);
            var array = JArray.Parse(json);
            Assert.Single(array);
            Assert.Equal("demo", (string)array[0]["Name"]);
        }

#if !NETFRAMEWORK
        [Fact]
        public async Task HttpGetAsync_InvalidUri_ThrowsInsteadOfReturningMessage()
        {
            await Assert.ThrowsAnyAsync<Exception>(() => HttpUtil.HttpGetAsync("not-a-valid-uri"));
        }

        [Fact]
        public async Task HttpPostAsync_InvalidUri_ThrowsInsteadOfReturningMessage()
        {
            await Assert.ThrowsAnyAsync<Exception>(() => HttpUtil.HttpPostAsync("not-a-valid-uri", "{}"));
        }

        [Fact]
        public void Utils_GetMapPath_RejectsParentTraversal()
        {
            Assert.Throws<ArgumentException>(() => Utils.GetMapPath("~/../../outside"));
        }
#endif
    }
}
