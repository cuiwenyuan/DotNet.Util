# DotNet.Util 项目长期笔记

## 一、沙箱构建/测试环境
- Bash 首行：`export PATH="/usr/bin:/bin:$PATH:/c/Users/Troy/.workbuddy/binaries/PortableGit/versions/1.2.0/usr/bin:/c/Program Files/dotnet"`，并 export 6 个 env：`NUGET_PACKAGES='C:/Users/Troy/.nuget/packages'`、`APPDATA`/`LOCALAPPDATA`→`C:/Users/Troy/AppData/...`、`USERPROFILE`/`HOME`=`C:/Users/Troy`、`PROGRAMDATA`=`C:/ProgramData`（缺了 restore 崩 `NuGet.targets(782)`）。stderr 的 `dirname: command not found` 无害。
- 构建必须加 `-p:GenerateAssemblyInfo=false -p:GenerateTargetFrameworkAttribute=false`。临时目录放工程树外（防 CS0579）。
- global.json 要 SDK 10.0.400+rollForward，本机 10.0.405 可直跑，勿改 global.json。
- git fetch/pull 用 `git -c http.proxy=http://127.0.0.1:7897`（沙箱自带代理访问 github 常 502；勿改全局配置）。
- Edit 禁并行改同文件（后写覆盖前写仍 success）→ 串行 + grep 复核。
- 命令被安全策略拦截但输出已返回时**不要重试**。PowerShell `Add-Type` 加载 .NET 程序集被沙箱拦截。

## 二、测试基线与坑
- **2026-12-27 第 19 轮基线**：net8.0 非集成全量 **1386/1386**（Round17 后 1367→R18 12→R19 7）；net48 `Round19FixTests` 9/9。
- **2026-12-27 第 20 轮基线**（net4x 兼容专题）：net8.0 非集成全量 **1390/1390**（1386 + Round20 4）；net48 Round18|19|20 定向 26/26。坑：`RequestUtil` 曾在 net6/8/10 整类缺失（`#elif NETSTANDARD2_0_OR_GREATER` 在 net5+ 不成立），已补 `ParseUrl`/`GetResponse` 跨平台分支；扫条件编译要用"逐行 grep 排除法"防漏。
- 集成测试（SQL Server/Redis/QQwry）无外部依赖必 FAIL 属预期；本机 1433 是 SQL 2008 R2，SQL 2012 真机在 VMware `192.168.135.131,1433`（库 `DotNetUtilTest`，`DUP_TEST_SQLSERVER` 指向）。
- flaky：`HttpUtilTests`（临时端口 410）、`CacheUtilTests.RemoveByRegex`（静态缓存）；失败点轮换=并行竞争，重跑恢复。
- net48 勿一次跑整个 Db 命名空间（217 例）→ SIGTERM，拆 filter。
- ⚠️ 缓存默认 TTL 仅 1ms：`BaseSystemInfo.MemoryCacheMillisecond=1`，`CacheUtil.Set/Cache` 默认 cacheTime 立即过期 → 测试必须显式传 `TimeSpan.FromMinutes(5)`，误删验证要对保留键断言 `Assert.True(Contains)`，并标 `[Collection(CompatibilitySwitchTestCollection.Name)]`。
- ⚠️ `Utils` 的 `IsValidEmail`/`CutString`/`FormatBytesStr` 等只在 `#if NET462_OR_GREATER` 编译，net8.0 测试引用须 `#if NETFRAMEWORK` 包裹。
- ⚠️ .NET Core 按名取 ANSI 代码页抛 **`ArgumentException`**（非 `NotSupportedException`）；一律走 `EncodingUtil.GetEncoding(string)`（自动注册 CodePages 重试），勿裸调 `Encoding.GetEncoding("gb2312")`。
- `BaseEntity.IsValid` 的 `[StringLength]` 依赖 gb2312 → 须走 `EncodingUtil.GetEncoding`。
- `ValidateUtil.CheckPasswordStrength`（≥8 位+数字字母+不含 123）与 `Validation.CheckPasswordStrength`（6 位）规则不同属既有差异。
- 切 `Msg.CurrentLanguage` 的测试标 `[Collection(MsgTestCollection.Name)]`。
- NPOI：`XWPFDocument.Write(stream)` 会关闭传入流（断言用 `ToArray().Length`）；`ExcelToEntityList` 按 `cellHeader.Keys` 顺序对 `row.GetCell(i)`（非表头名查找）、遇空行 break 属既有契约；NPOI 不计算公式，新写缓存值为 0。
- `Fill`/`DbHelper` catch 的 `LogUtil.WriteException` 走异步队列，测试宿主秒退看不到日志 → 反射调私有方法拿异常。
- 🟡 net48 测试宿主调 NewLife.Core `ToDecimal`/`ToDouble` 会崩（生产不受影响）；net48 `AggregateDecimal` `#if NET48 Skip`。
- 兼容开关（默认 false 保旧行为，收归 `BaseSystemInfo`）：`EnableSqlServerOffsetFetch`、`UseInvariantCultureForConvertToString`；配置经 `BaseConfiguration.GetSetting()`（key 存在则覆盖代码值）；`UserConfig` XML 需 AppSettings 配 `ConfigurationFrom=UserConfig`。相关测试标 CompatibilitySwitchTestCollection。

## 三、CI 发版（publish-nuget.yml）
- 触发 `tags: v*` + 手动；认证 Trusted Publishing（`NuGet/login@v1` + id-token，短期 key 经 `steps.login.outputs.NUGET_API_KEY`，push 必须带 `--api-key`）。
- 流程：restore `src/DotNet.Util.Publish.slnf` → build → `pack --no-build`（必须先 build）；版本 `VersionPrefix=1.2`+日期 suffix；PostgreSql 停 1.1。
- `dotnet nuget push` 通配符用 `./artifacts/**/*.nupkg`；net4x 参考程序集在 Directory.Build.props（PrivateAssets=all）。
- 包内 README 依赖段须与 csproj 同步；NuGet icon 不显示先查镜像网络（勿改 csproj）。

## 四、Msg 多语言
- 默认 zh-CN、内置 en、400 词条；回退 `en-US→en→zh-CN→键名`，绝不抛；`Register`/`LoadJsonOverride` 可覆盖。
- 248 个 `Msg####` 编号键已改语义键（见 `Msg-Key-Rename-Map.md`）；强类型层 `Msg.Typed.cs`。
- ⚠️ `DotNet.Web.UI.BasePage` 包内有同名 `Msg`（WebForm 弹窗）→ CS0436/二义，根治须改名 WebMsg（破坏性，待大版本）。

## 五、用户约定
- 禁自动 commit/push/tag；改动本机完成，汇报等确认；代码/文档 commit 拆开。
- 修复后逐项目/TFM 构建验证 0 错误；重视 net4x 兼容。
- 审查先给 Bug 清单+严重度（🔴/🟠/🟡）；严格增量、最小爆炸半径。
- **发版计划**：B1（版本号是否统一升 1.3）与 B3（打 tag 发版）绑定 2027-01 月初一起做。
- 升级 NuGet 先核许可证（NPOI 上限 Apache-2.0 的 2.7.6，2.8.0 商业 EULA 不可用）。
