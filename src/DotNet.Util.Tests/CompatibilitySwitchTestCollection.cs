using Xunit;

namespace DotNet.Util.Tests
{
    /// <summary>
    /// 全局兼容开关测试集合。
    /// 覆盖会修改进程级静态开关或全局区域设置的测试（SQL Server OFFSET 开关、ConvertToString 区域开关、CurrentCulture），
    /// DisableParallelization = true 保证它们只在所有并行测试结束后串行执行，不与其它测试集并发污染静态开关。
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public class CompatibilitySwitchTestCollection
    {
        /// <summary>
        /// 集合名称
        /// </summary>
        public const string Name = "CompatibilitySwitchTestCollection";
    }
}
