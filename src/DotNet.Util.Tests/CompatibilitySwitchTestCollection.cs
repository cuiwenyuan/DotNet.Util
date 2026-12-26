using Xunit;

namespace DotNet.Util.Tests
{
    /// <summary>
    /// 全局兼容开关测试集合。
    /// 覆盖会修改进程级静态开关或区域设置的测试（SQL Server OFFSET 开关、ConvertToString 区域开关、CurrentCulture）。
    /// 注意：xUnit v2 的 DisableParallelization=true 语义是将所有标记该属性的集合合并为一个串行组、集合之间逐个执行；
    /// 该串行组仍可能与普通并行测试集合并发运行，因此任何需要读写这两个全局开关的测试类都必须加入本集合，
    /// 未加入本集合的测试类请勿直接修改 BaseSystemInfo.EnableSqlServerOffsetFetch / UseInvariantCultureForConvertToString。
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
