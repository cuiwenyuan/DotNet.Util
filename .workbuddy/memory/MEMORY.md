# DotNet.Util 项目长期笔记

## 构建/测试环境
- Bash 首行 `export PATH="/usr/bin:/bin:$PATH:/c/Users/Troy/.workbuddy/binaries/PortableGit/versions/1.2.0/usr/bin:/c/Program Files/dotnet"`；并 export NUGET_PACKAGES=`C:/Users/Troy/.nuget/packages`、APPDATA/LOCALAPPDATA、USERPROFILE/HOME=`C:/Users/Troy`、PROGRAMDATA=`C:/ProgramData`，否则 restore 崩。
- 构建加 `-p:GenerateAssemblyInfo=false -p:GenerateTargetFrameworkAttribute=false`；临时目录放工程树外（CS0579）；SDK 10.0.405 满足 global.json 勿改。
- git 远程操作加 `-c http.proxy=http://127.0.0.1:7897`。
- Edit 禁并行改同文件（串行+grep）；命令被拦截但已有输出时勿重试；PowerShell Add-Type 被禁。

## 基线（2026-12-31 第 21 轮）
- net8.0 非集成全量 1401/1401（R20 1390、R19 1386、R18 1379）；net48 `Round21|Cache|Round13` 35/35；Cache/Business/BasePage 全 TFM 构建 0 错。
- 集成测试无外部依赖必 FAIL 属预期；本机 1433 为 SQL 2008 R2，SQL 2012 在 `192.168.135.131,1433`。
- flaky：HttpUtilTests、CacheUtilTests.RemoveByRegex；net48 勿一次跑整个 Db 命名空间（拆 filter）。
- ⚠️ `MemoryCacheMillisecond`/`RedisCacheMillisecond` 默认 1ms → 测试显式传 TTL，标 `[Collection(CompatibilitySwitchTestCollection.Name)]`。
- 缓存约定（R21）：`CacheUtil.Cache<T>` 单次读取+类型不匹配自愈；权限列表键 `P.<sys>.<userId>` 1 天 TTL；Manager `RemoveCache()` override 必须调 `base.RemoveCache()`；列表 `List.<sys>.<表>`、模块树 `Dt.<表>Tree.<isMenu>`、参数 `Parameter:<表>:...`。
- ⚠️ `Utils.IsValidEmail/CutString/FormatBytesStr` 等仅 `#if NET462_OR_GREATER`，net8 测试引用须 `#if NETFRAMEWORK`。
- ⚠️ .NET Core 按名取 gb2312 抛 ArgumentException → 走 `EncodingUtil.GetEncoding(string)`。
- NPOI：`XWPFDocument.Write` 会关流（用 `ToArray().Length`）；`ExcelToEntityList` 按 cellHeader 顺序 `GetCell(i)`、遇空行 break 属契约。
- net48 测试宿主调 NewLife.Core `ToDecimal/ToDouble` 会崩（生产不受影响）。
- 兼容开关（默认 false，收归 BaseSystemInfo）：`EnableSqlServerOffsetFetch`、`UseInvariantCultureForConvertToString`。
- 切 Msg.CurrentLanguage 的测试标 `[Collection(MsgTestCollection.Name)]`。

## CI 发版
- `tags: v*` + 手动；Trusted Publishing（`NuGet/login@v1`，push 带 `--api-key $env:NUGET_API_KEY`）。
- restore `src/DotNet.Util.Publish.slnf` → build → `pack --no-build`；版本 1.2+日期 suffix，PostgreSql 1.1；push `./artifacts/**/*.nupkg`。
- net4x 参考程序集在 Directory.Build.props（PrivateAssets=all）；README 依赖段与 csproj 同步；icon 不显示先查镜像。

## Msg 多语言
- 默认 zh-CN、内置 en、400 词条，回退 en-US→en→zh-CN→键名；`Msg.Typed.cs`；248 个 Msg#### 已改语义键（见 Msg-Key-Rename-Map.md）。
- ⚠️ BasePage 包内另有同名 `Msg`（WebForm 弹窗）→ CS0436/二义，根治须改名 WebMsg（待大版本）。

## 约定与计划
- 禁自动 commit/push/tag；等确认；代码/文档分两个 commit；修复后各 TFM 构建 0 错；审查先给 🔴/🟠/🟡 清单、最小改动。
- 发版计划：B1（版本号是否统一升 1.3）+ B3（打 tag）绑定 2027-01 月初。
- NPOI 上限 Apache-2.0 的 2.7.6（2.8.0 为商业 EULA）。
