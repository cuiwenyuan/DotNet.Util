using System;
using System.Collections.Specialized;
using DotNet.Util;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    /// <summary>
    /// 第 20 轮复查修复回归测试（net4x 老平台兼容专题）。
    /// RequestUtil 原用 #elif NETSTANDARD2_0_OR_GREATER 提供非 net4x 分支，net6/8/10 下整个类型不存在；
    /// 修复后非 net4x 平台提供 ParseUrl / GetResponse，以下用例在 net8.0 与 net48 双端验证行为一致。
    /// </summary>
    public class Round20FixTests
    {
        [Fact]
        public void RequestUtil_ParseUrl_ParsesQueryParameters()
        {
            RequestUtil.ParseUrl("http://a/b?X=1&y=2", out var baseUrl, out var nvc);
            Assert.Equal("http://a/b", baseUrl);
            Assert.Equal(2, nvc.Count);
            Assert.Equal("1", nvc["x"]); // 键统一转小写
            Assert.Equal("2", nvc["y"]);
        }

        [Fact]
        public void RequestUtil_ParseUrl_NoQuery_ReturnsBaseUrl()
        {
            RequestUtil.ParseUrl("http://a/b", out var baseUrl, out var nvc);
            Assert.Equal("http://a/b", baseUrl);
            Assert.Equal(0, nvc.Count);
        }

        [Fact]
        public void RequestUtil_ParseUrl_Null_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => RequestUtil.ParseUrl(null, out _, out _));
        }

        [Fact]
        public void RequestUtil_GetResponse_InvalidUrl_ReturnsNull()
        {
            // 非法协议头：WebRequest.Create 抛异常被 catch，返回 null（与 net4x 既有行为一致）
            Assert.Null(RequestUtil.GetResponse("ht!tp://invalid.example"));
        }
    }
}
