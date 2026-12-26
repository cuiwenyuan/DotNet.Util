using System;
using DotNet.Business;
using DotNet.Util;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    [Collection(CompatibilitySwitchTestCollection.Name)]
    public class Round13FixTests
    {
        [Theory]
        [InlineData("{\"a\":null}")]
        [InlineData("{\"a\":  null}")]
        [InlineData("{\"a\":null }")]
        [InlineData("{\"a\":null , \"b\":1}")]
        [InlineData("{\"longKey\":null}")]
        public void JsonSplit_NullLiteral_MapsToEmptyString(string json)
        {
            var dic = JsonUtil.Split(json);
            Assert.NotNull(dic);
            Assert.True(dic.ContainsKey("a") || dic.ContainsKey("longKey"));
            foreach (var pair in dic)
            {
                if (pair.Key == "b")
                {
                    Assert.Equal("1", pair.Value);
                }
                else
                {
                    Assert.Equal(string.Empty, pair.Value);
                }
            }
        }

        [Fact]
        public void JsonSplit_QuotedNullString_IsPreserved()
        {
            var dic = JsonUtil.Split("{\"a\":\"null\",\"b\":null}");
            Assert.NotNull(dic);
            Assert.Equal("null", dic["a"]);
            Assert.Equal(string.Empty, dic["b"]);
        }

        [Fact]
        public void RemoveCache_IntZero_DoesNotDeleteUnrelatedEntityKeys()
        {
            var manager = new BaseManager { CurrentTableName = "Round13User" };
            const string entityKey = "Round13User.Entity.123";
            const string lookalikeKey = "Round13User.EntityX123";
            const string otherKey = "Round13Other.Entity.123";
            var ttl = TimeSpan.FromMinutes(5);
            CacheUtil.Set(entityKey, "v", ttl);
            CacheUtil.Set(lookalikeKey, "v", ttl);
            CacheUtil.Set(otherKey, "v", ttl);

            manager.RemoveCache(0);

            Assert.False(CacheUtil.Contains(entityKey));
            Assert.True(CacheUtil.Contains(lookalikeKey));
            Assert.True(CacheUtil.Contains(otherKey));

            CacheUtil.Remove(lookalikeKey);
            CacheUtil.Remove(otherKey);
        }

        [Fact]
        public void RemoveCache_StringNull_DoesNotDeleteOtherEntityKeys()
        {
            var manager = new BaseManager { CurrentTableName = "Round13User" };
            const string entityKey = "Round13User.Entity.Code1";
            const string otherKey = "Round13User.Entity.Detail.Code1";
            var ttl = TimeSpan.FromMinutes(5);
            CacheUtil.Set(entityKey, "v", ttl);
            CacheUtil.Set(otherKey, "v", ttl);

            manager.RemoveCache((string)null);

            Assert.False(CacheUtil.Contains(entityKey));
            Assert.True(CacheUtil.Contains(otherKey));

            CacheUtil.Remove(otherKey);
        }

        [Fact]
        public void RemoveCache_TableNameWithDot_EscapesRegexMetachar()
        {
            var manager = new BaseManager { CurrentTableName = "Round13.User" };
            const string entityKey = "Round13.User.Entity.42";
            const string lookalikeKey = "Round13XUser.Entity.42";
            var ttl = TimeSpan.FromMinutes(5);
            CacheUtil.Set(entityKey, "v", ttl);
            CacheUtil.Set(lookalikeKey, "v", ttl);

            manager.RemoveCache(0);

            Assert.False(CacheUtil.Contains(entityKey));
            Assert.True(CacheUtil.Contains(lookalikeKey));

            CacheUtil.Remove(lookalikeKey);
        }
    }
}
