using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using DotNet.Business;
using DotNet.Util;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    [Collection(CompatibilitySwitchTestCollection.Name)]
    public class Round11FixTests
    {
        [Fact]
        public void ReflectionUtil_ChangeType2_UsesInvariantCulture()
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                var value = ReflectionUtil.ChangeType2("1234.56", typeof(double));
                Assert.Equal(1234.56, (double)value);
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Fact]
        public void BaseSequenceManager_NormalizeOracleSequenceName_UsesInvariantCulture()
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
                var method = typeof(BaseSequenceManager).GetMethod("NormalizeOracleSequenceName",
                    BindingFlags.NonPublic | BindingFlags.Static);
                Assert.NotNull(method);
                var result = method.Invoke(null, new object[] { "item_seq" });
                Assert.Equal("ITEM_SEQ", result);
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

#if !NETFRAMEWORK
        [Fact]
        public void HttpContextUtil_GetCurrentHttpContext_ReturnsCurrentContext()
        {
            var accessor = new Microsoft.AspNetCore.Http.HttpContextAccessor();
            var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();
            try
            {
                accessor.HttpContext = context;
                Assert.Same(context, HttpContextUtil.GetCurrentHttpContext());
            }
            finally
            {
                accessor.HttpContext = null;
            }
        }

        [Fact]
        public void HttpContextUtil_GetCurrentHttpContext_WithoutContext_ReturnsNull()
        {
            var accessor = new Microsoft.AspNetCore.Http.HttpContextAccessor();
            accessor.HttpContext = null;
            Assert.Null(HttpContextUtil.GetCurrentHttpContext());
        }

        [Fact]
        public void VerifyCodeImage_CreateImageOnPage_WritesJpegToResponseBody()
        {
            if (!System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Windows))
            {
                return;
            }

            var httpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext();
            var body = new MemoryStream();
            httpContext.Response.Body = body;

            new VerifyCodeImage().CreateImageOnPage("1234", 1.0, httpContext);

            Assert.Equal("image/Jpeg", httpContext.Response.ContentType);
            Assert.True(body.Length > 0);
        }

        [Fact]
        public void Utils_GetMapPath_MapsTildeToApplicationBaseDirectory()
        {
            var expected = Path.GetFullPath(PathHelper.CombinePath(AppDomain.CurrentDomain.BaseDirectory, "Views", "Emails"));
            Assert.Equal(expected, Utils.GetMapPath("~/Views/Emails"));
        }

        [Fact]
        public void PathProvider_MapPath_IgnoresLeadingSeparator()
        {
            var root = Path.Combine(Path.GetTempPath(), "PathProviderTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var environment = new TestHostingEnvironment { WebRootPath = root };
                var provider = new PathProvider(environment);
                var expected = Path.GetFullPath(PathHelper.CombinePath(root, "css", "site.css"));
                Assert.Equal(expected, provider.MapPath("/css/site.css"));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }
        private sealed class TestHostingEnvironment : Microsoft.AspNetCore.Hosting.IHostingEnvironment
        {
            public string ApplicationName { get; set; }
            public string EnvironmentName { get; set; }
            public string WebRootPath { get; set; }
            public Microsoft.Extensions.FileProviders.IFileProvider WebRootFileProvider { get; set; }
            public string ContentRootPath { get; set; }
            public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; }
        }
#endif
    }
}
