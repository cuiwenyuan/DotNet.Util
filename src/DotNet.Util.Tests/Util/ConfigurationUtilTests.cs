using DotNet.Util;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    /// <summary>
    /// ConfigurationUtil 测试（无配置文件冒烟）
    ///
    /// 说明：net8 下 ConfigurationManager.AppSettings 为只读（KeyValueInternalCollection），
    /// 测试进程无法注入配置值；而 Get*Config 各方法均为 null 判断（无配置时跳过赋值，不抛异常）。
    /// 因此这里验证：无配置环境下 AppSettings 空 key 返回空串、GetConfig 及各子方法可安全调用。
    /// </summary>
    [Collection(CompatibilitySwitchTestCollection.Name)]
    public class ConfigurationUtilTests
    {
        [Fact]
        public void AppSettings_MissingKey_ReturnsEmpty()
        {
            // 使用一个几乎不可能存在的 key
            var value = ConfigurationUtil.AppSettings("___no_such_key___", false);

            Assert.Equal(string.Empty, value);
        }

        [Fact]
        public void AppSettings_MissingKey_Encrypt_ReturnsEmpty()
        {
            // 无值时即使 encrypt=true 也不进入解密分支
            var value = ConfigurationUtil.AppSettings("___no_such_key___", true);

            Assert.Equal(string.Empty, value);
        }

        [Fact]
        public void GetConfig_NoConfig_DoesNotThrow()
        {
            var ex = Record.Exception(() => ConfigurationUtil.GetConfig());
            Assert.Null(ex);
        }

        [Fact]
        public void GetDatabaseConfig_NoConfig_DoesNotThrow()
        {
            var ex = Record.Exception(() => ConfigurationUtil.GetDatabaseConfig());
            Assert.Null(ex);
        }

        [Fact]
        public void GetConfig_WhenSwitchKeysAbsent_DoesNotOverwriteCodeAssignedValues()
        {
            var prevOffset = BaseSystemInfo.EnableSqlServerOffsetFetch;
            var prevInvariant = BaseSystemInfo.UseInvariantCultureForConvertToString;
            try
            {
                // 测试宿主 AppSettings 未配置这两个 key：GetConfig / GetDatabaseConfig 不应覆盖代码赋值
                BaseSystemInfo.EnableSqlServerOffsetFetch = true;
                BaseSystemInfo.UseInvariantCultureForConvertToString = true;

                ConfigurationUtil.GetDatabaseConfig();
                ConfigurationUtil.GetConfig();

                Assert.True(BaseSystemInfo.EnableSqlServerOffsetFetch);
                Assert.True(BaseSystemInfo.UseInvariantCultureForConvertToString);

                BaseSystemInfo.EnableSqlServerOffsetFetch = false;
                BaseSystemInfo.UseInvariantCultureForConvertToString = false;

                ConfigurationUtil.GetDatabaseConfig();
                ConfigurationUtil.GetConfig();

                Assert.False(BaseSystemInfo.EnableSqlServerOffsetFetch);
                Assert.False(BaseSystemInfo.UseInvariantCultureForConvertToString);
            }
            finally
            {
                BaseSystemInfo.EnableSqlServerOffsetFetch = prevOffset;
                BaseSystemInfo.UseInvariantCultureForConvertToString = prevInvariant;
            }
        }

        [Fact]
        public void UserConfig_SaveConfig_CreatesMissingSwitchNodes_AndUpdatesWithoutDuplicates()
        {
            var prevOffset = BaseSystemInfo.EnableSqlServerOffsetFetch;
            var prevInvariant = BaseSystemInfo.UseInvariantCultureForConvertToString;
            var fileName = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "DotNetUtilTest_" + System.Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                // 模拟老用户的既有 XML：只有空 appSettings，原本没有这两个新节点
                System.IO.File.WriteAllText(fileName, "<configuration><appSettings /></configuration>", System.Text.Encoding.UTF8);

                BaseSystemInfo.EnableSqlServerOffsetFetch = true;
                BaseSystemInfo.UseInvariantCultureForConvertToString = true;
                UserConfigUtil.SaveConfig(fileName);

                Assert.Equal("True", UserConfigUtil.GetValue(fileName, "EnableSqlServerOffsetFetch"));
                Assert.Equal("True", UserConfigUtil.GetValue(fileName, "UseInvariantCultureForConvertToString"));

                // 已存在节点时二次保存只更新值，不追加重复节点
                BaseSystemInfo.EnableSqlServerOffsetFetch = false;
                BaseSystemInfo.UseInvariantCultureForConvertToString = false;
                UserConfigUtil.SaveConfig(fileName);

                Assert.Equal("False", UserConfigUtil.GetValue(fileName, "EnableSqlServerOffsetFetch"));
                Assert.Equal("False", UserConfigUtil.GetValue(fileName, "UseInvariantCultureForConvertToString"));

                var doc = new System.Xml.XmlDocument();
                doc.Load(fileName);
                Assert.Equal(1, doc.SelectNodes("//add[@key='EnableSqlServerOffsetFetch']").Count);
                Assert.Equal(1, doc.SelectNodes("//add[@key='UseInvariantCultureForConvertToString']").Count);
            }
            finally
            {
                BaseSystemInfo.EnableSqlServerOffsetFetch = prevOffset;
                BaseSystemInfo.UseInvariantCultureForConvertToString = prevInvariant;
                if (System.IO.File.Exists(fileName)) System.IO.File.Delete(fileName);
            }
        }

        [Fact]
        public void PreloadConfigurationFrom_AppliesAppSettingsValue_AndKeepsCurrentWhenNull()
        {
            var prev = BaseSystemInfo.ConfigurationFrom;
            var method = typeof(BaseConfiguration).GetMethod("PreloadConfigurationFrom", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.NotNull(method);
            try
            {
                BaseSystemInfo.ConfigurationFrom = ConfigurationCategory.Configuration;
                method.Invoke(null, new object[] { "UserConfig" });
                Assert.Equal(ConfigurationCategory.UserConfig, BaseSystemInfo.ConfigurationFrom);

                // null 表示 AppSettings 未配置该键：保持代码已设或默认的来源不变
                method.Invoke(null, new object[] { null });
                Assert.Equal(ConfigurationCategory.UserConfig, BaseSystemInfo.ConfigurationFrom);

                method.Invoke(null, new object[] { "Configuration" });
                Assert.Equal(ConfigurationCategory.Configuration, BaseSystemInfo.ConfigurationFrom);
            }
            finally
            {
                BaseSystemInfo.ConfigurationFrom = prev;
            }
        }

        [Fact]
        public void GetMailConfig_NoConfig_DoesNotThrow()
        {
            var ex = Record.Exception(() => ConfigurationUtil.GetMailConfig());
            Assert.Null(ex);
        }

        [Fact]
        public void GetWebAppConfig_NoConfig_DoesNotThrow()
        {
            var ex = Record.Exception(() => ConfigurationUtil.GetWebAppConfig());
            Assert.Null(ex);
        }

        [Fact]
        public void GetRedisConfig_NoConfig_DoesNotThrow()
        {
            var ex = Record.Exception(() => ConfigurationUtil.GetRedisConfig());
            Assert.Null(ex);
        }

        [Fact]
        public void GetFtpConfig_NoConfig_DoesNotThrow()
        {
            var ex = Record.Exception(() => ConfigurationUtil.GetFtpConfig());
            Assert.Null(ex);
        }

        [Fact]
        public void GetUserConfig_NoConfig_DoesNotThrow()
        {
            var ex = Record.Exception(() => ConfigurationUtil.GetUserConfig());
            Assert.Null(ex);
        }

        [Fact]
        public void GetCookieConfig_NoConfig_DoesNotThrow()
        {
            var ex = Record.Exception(() => ConfigurationUtil.GetCookieConfig());
            Assert.Null(ex);
        }

        [Fact]
        public void GetMqttConfig_NoConfig_DoesNotThrow()
        {
            var ex = Record.Exception(() => ConfigurationUtil.GetMqttConfig());
            Assert.Null(ex);
        }

        [Fact]
        public void GetWebApiConfig_NoConfig_DoesNotThrow()
        {
            var ex = Record.Exception(() => ConfigurationUtil.GetWebApiConfig());
            Assert.Null(ex);
        }
    }
}
