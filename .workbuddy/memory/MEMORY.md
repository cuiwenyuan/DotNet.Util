# DotNet.Util 项目长期笔记

## 一、沙箱构建/测试环境
- 每条 Bash 命令开头加：`export PATH="/usr/bin:/bin:$PATH:/c/Users/Troy/.workbuddy/binaries/PortableGit/versions/1.2.0/usr/bin:/c/Program Files/dotnet"`，dotnet 在 `/c/Program Files/dotnet`。
- env 清空会令 restore/build 崩（`NuGet.targets(782) Path.Combine(null)`）→ 先 `export` 这 6 个：`NUGET_PACKAGES='C:/Users/Troy/.nuget/packages'`、`APPDATA`/`LOCALAPPDATA`→`C:/Users/Troy/AppData/...`、`USERPROFILE`/`HOME`=`C:/Users/Troy`、`PROGRAMDATA`=`C:/ProgramData`。stderr 的 `dirname: command not found`/`cd: null directory` 无害。
- 必须同时加 `-p:GenerateAssemblyInfo=false -p:GenerateTargetFrameworkAttribute=false`（IDE 持 obj 锁 → MSB3491；单加 `-p:TargetFrameworks` 触发 CS0579）。`dotnet build-server shutdown` 对锁无效。
- CS0579：勿把 `OutputPath`/`IntermediateOutputPath` 指到工程树内（glob 进 `*.AssemblyAttributes.cs` → 多工程批量爆）。临时目录放工程树外。
- 沙箱 `C:/` 根写被拒 → 重定向失败致 exit=1 误判；log/输出放工作区内。
- Edit 工具禁并行改同文件（后写覆盖前写仍 success）→ 同文件多处编辑串行 + grep 复核。
- **global.json**：仓库根要求 SDK `10.0.400` + `rollForward: latestFeature`。✅ 本机已装 **10.0.405**（2026-12-17 实测），仓库根可直接 `dotnet build/test`，无需绕行、勿改仓库 global.json。若以后 SDK 被卸载再报 not found，才临时 `cd .workbuddy/tmp_pooltest`（内含 `10.0.202`+`latestMajor`）用绝对路径指定 csproj。
- **沙箱 git fetch/pull 网络坑（2026-12-25 实测）**：沙箱注入 `HTTP_PROXY/HTTPS_PROXY=127.0.0.1:62725`，访问 `github.com` 常 502 / schannel 中断（api.github.com 却 200）；清空代理直连又超时。**解法：临时走用户本机代理** `git -c http.proxy=http://127.0.0.1:7897 fetch/pull`（Clash 类，监听中，勿改全局 git config）。
- ✅ `DotNet.Util.Tests` 编译错误已清（2026-12-16）：
  ① 删掉 `Util/BaseUtilTests.cs` 的 `#region GetPermissionScope`（2 个 `[Fact]`）——`BaseUtil.GetPermissionScope` 与 `PermissionOrganizationScope` 全仓都不存在，只剩历史注释。
  ② `Db/FakeDbProvider.cs` 的 4 处 `[AllowNull]` 用 `#if !NETFRAMEWORK` 包起来（含 `using System.Diagnostics.CodeAnalysis;`）。
  **根因**：net4x 没有 BCL 的 `AllowNullAttribute`，而 net462 资产里 `Microsoft.TestPlatform.CoreUtilities` / `PlatformAbstractions` / `Newtonsoft.Json`(net45) 各声明了一份 **internal** 副本（`IsPublic=False`）→ `[AllowNull]` 绑定到不可访问副本报 CS0122。
  裸删 `[AllowNull]` 会让 net8.0 新增 4 条 CS8765；`#if !NETFRAMEWORK` 两边都干净。
- ⚠️ 独立验证工程 `.workbuddy/tmp_pooltest/`（引用 Release 编译产物做新旧对照）：必须显式加 `PackageReference System.Text.Encoding.CodePages 10.0.0` + `Microsoft.Extensions.Caching.Abstractions 10.0.0`，否则 `Utils..cctor`（`Utils.GbkEncoding`）与反射 `MemoryUtil.MyCallback` 会抛 `FileNotFoundException`（net8.0 引用程序集默认只给 8.0.0）。

## 二、测试基线与 flaky
- 基线 1204 例（排除集成），全量 net8.0 ≈25~38s；MsgTests 40 例。
- **2026-12-26 第 18 轮基线**：net8.0 非集成全量 **1379/1379**（Round17 后 1367 + Round18 12）；net48 `Round18FixTests` 13/13（`Utils.CutString` 仅 net4x 编译）。`DotNet.Util.Tests` 不引用 SQLite/PostgreSQL/MySQL 驱动工程，`PlusSign` 类修复仅能靠构建验证。
- **2026-12-27 第 19 轮基线**：net8.0 非集成全量 **1386/1386**（1379 + Round19 7）；net48 `Round19FixTests` 9/9（多 2 例 `ImportExcel`）。坑：NPOI `XWPFDocument.Write(stream)` 会关闭输出流，读长度用 `stream.ToArray().Length`。`ExcelToEntityList` 既有契约：按 `cellHeader.Keys` 顺序对 `row.GetCell(i)`（非表头名查找）、遇空行 `break`（故意设计）。
- 实体 `BaseEntity.IsValid` 的 `[StringLength]` 校验依赖 `gb2312` 编码，须走 `EncodingUtil.GetEncoding`（.NET Core 未注册 CodePages 时 `Encoding.GetEncoding` 抛 `ArgumentException`）；`ValidateUtil.CheckPasswordStrength` 规则是“≥8 位 + 含数字字母 + 不含 123”，与 `Validation.CheckPasswordStrength`（6 位）不同，属既有差异。
- **2026-12-16 实测基线**：`dotnet test -f net8.0` → **1225 通过 / 111 失败 / 1 跳过 / 共 1337**，约 4~5 s。
  111 个失败**全部**是 IntegrationTests（`DbUtilMethod`/`DbUtilQuery`/`DbUtilWrite`/`DbUtilAdvanced`/`DbHelper`/`SqlServerTestFixture`/`RedisUtil`/`QqwryUtil`），无外部依赖必 FAIL（预期）。
  偶发 112 失败（多 1 个非集成用例）= flaky，**重跑即恢复**；改动只是编译期标注时别误判成回归。
- **2026-12-26 第 16 轮基线**：net8.0 非集成全量 **1358/1358**（5 s）；`DbUtil.IsSelectStatement` 已公开，分页子查询判定统一走它。
- **2026-12-26 第 17 轮基线**：net8.0 非集成全量 **1367/1367**（6 s）；新增 `EncodingUtil.GetEncoding(string)`（见下）。
- `IntegrationTests`（SQL Server/Redis/QQWry）无外部依赖必 FAIL（预期）。SQL Server 集成可用（本机 1433 实测为 10.50.6000 = SQL Server 2008 R2，不支持 OFFSET/FETCH；Windows 集成免密）：`export DUP_TEST_SQLSERVER='Server=127.0.0.1,1433;Database=master;Trusted_Connection=True;TrustServerCertificate=True;'`
- flaky 判据：失败点轮换=并行竞争。`HttpUtilTests`（临时端口，`WebException:(410)Gone`，单跑 8/8）、`CacheUtilTests.RemoveByRegex`（共享静态缓存，单跑 3/3）。
- net48 勿一次跑整个 Db 命名空间（217 例）→ SIGTERM + stdout 空 + 退出码 1；net48 验证拆 filter（net8.0 无限制）。
- 切 `Msg.CurrentLanguage` 的断言类标 `[Collection(MsgTestCollection.Name)]`（DisableParallelization=true）。
- ⚠️ **测试编译坑（2026-12-26）**：`Utils` 的字符串校验/日期方法（`IsValidEmail`/`IsCompriseStr`/`GetInArrayId`/`GetDate`/`GetStandardDateTime` 等）只包在 `Utils.cs` 的 `#if NET462_OR_GREATER` 里，net8.0 下不存在，测试引用必须 `#if NETFRAMEWORK` 包裹。`ExcelUtil.ExcelToDataTable` 读公式单元格走 NPOI 缓存结果，NPOI 不计算公式，新写出的缓存值为 0（旧实现返回 `"=1+2"`），断言别期望 3。
- ⚠️ **缓存测试默认 TTL 仅 1ms（2026-12-26 实测踩坑）**：`BaseSystemInfo.MemoryCacheMillisecond = 1`（`BaseSystemInfo.Cache.cs:27`）、`BaseSystemInfo.RedisCacheMillisecond = 1`（`BaseSystemInfo.Redis.cs:61`）。`CacheUtil.Set<T>(..., cacheTime = default)` 与 `CacheUtil.Cache<T>(..., cacheTime = default)` 未传 `cacheTime` 时都会套用 `TimeSpan.FromMilliseconds(1)`（`CacheUtil.cs:34/43/67/76`），键几乎立刻过期。写缓存测试**必须显式传较长 TTL**（如 `TimeSpan.FromMinutes(5)`），否则 `Assert.True(CacheUtil.Contains(...))` 会随机失败，而 `Assert.False(CacheUtil.Contains(...))` 会成假阳性（如 `CacheUtilTests.RemoveByRegex_RemovesMatchingKeys` 用默认 TTL 只断言 False，即使正则没删也通过；`Set_Get_Contains_Remove_Memory` 的 `Assert.True(Contains)` 有 1ms 竞态）。验证"误删/不误删"的用例应在删除前后都对保留键断言 `Assert.True(Contains(...))`，并标 `[Collection(CompatibilitySwitchTestCollection.Name)]` 避免共享静态缓存并行干扰。
- ⚠️ **.NET Core 按名取 ANSI 代码页抛 `ArgumentException`（2026-12-26 第 17 轮实测）**：`Encoding.GetEncoding("gb2312")`/`"GBK"` 在 .NET Core/5+ 未注册 `CodePagesEncodingProvider` 时抛的是 **`ArgumentException`**（`'gb2312' is not a supported encoding name`），**不是** `NotSupportedException`，只 catch 后者会漏。已封装公共 `EncodingUtil.GetEncoding(string)`（在本库 `NewLife/EncodingUtil.cs`，catch `ArgumentException|NotSupportedException` 后在 `NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER` 下注册 provider 重试）；新增代码勿裸调 `Encoding.GetEncoding("gb2312")`。另：`Utils.FormatBytesStr` 等只在 `#if NET462_OR_GREATER` 内编译，net8.0 测试用不了。

## 三、已知缺陷
- `Fill`/`DbHelper` catch 内 `LogUtil.WriteException` 走 `FileLogUtil` 异步队列落盘，测试宿主秒退时常来不及写日志文件（看不到失败异常栈）→ 测试私有导入/回滚逻辑直接反射调私有方法拿未吞异常。
- `DbHelper.Fill` 吞异常语义未改但调用点已收口（2026-12-25 已修）：`Fill(DataTable dt,...)` catch 后仍只返回 null、不往外抛异常；此前内部 12 处旧写法（`SQLBuilder`、`DbUtil.Common` 2 处 `GetFromProcedure`、`DbUtil.Method` 的 `DbUtil.Fill`、`ParentChildrens` 5 处、`BaseExceptionManager`、`PreviousNext`、`LockNoWait`）**现全部接收 `dt = Fill(dt,...)` 返回值**，失败时向上返回 null 而非误导性空表（`PreviousNext` 加了 null 判空防 `dt.DefaultView` NRE）。`Fill` 本身 catch 语义彻底改抛异常仍属行为变更，未做。
- 🟡 net48 测试宿主禁用 NewLife.Core `ToDecimal`/`ToDouble`（用例通过后宿主崩，返回值正确；`ToInt`/`Convert.ToDecimal` 正常；net8.0 正常）。升 11.18→11.19.2026.901 仍崩，升级健康（10 TFM+14 项目 0 错误）。`DefaultConvert.ToDecimal` 直调也崩 → 嫌疑 `stackalloc`+`Span<Char>`+Range 切片（net4x 靠 System.Memory 垫片）。注意 `Convert.ToDecimal(DBNull.Value)` 抛，不能裸换。仅供测试宿主，生产/net4x 用户不受影响。

## 四、CI 发版（publish-nuget.yml）
- 触发 `push: tags: v*` + `workflow_dispatch`（用户手动、不打 tag）。
- ✅ 认证已改 **Trusted Publishing**（2026-12-02）：`permissions.id-token: write` + `NuGet/login@v1`（`id: login`，`user: troy.cui`）→ 短期 key 经 `steps.login.outputs.NUGET_API_KEY` 映射到 step env → push 用 `--api-key $env:NUGET_API_KEY`。**不再用 Secret `NUGET_API_KEY`**；login@v1 只输出 key、不自动配凭据，漏 `--api-key` 必 401/403（Copilot PR review 曾抓出，已修并发版验证通过）。概念：Trusted Publishing 消灭的是"手工保管长期密钥"，push 协议仍走 API key 认证，只是 key 由 OIDC 现换、约 1 小时有效。需在 nuget.org 配策略（owner/repo/workflow 名）。✅ 2026-12-02 修复后发版成功。
- 版本 `VersionPrefix=1.2`+`VersionSuffix=$([DateTime]::Now.ToString('yyyy.MMdd'))`；PostgreSql 1.1（待统一）。同版本号不可覆盖重推。
- 流程：`restore src/DotNet.Util.Publish.slnf`→`build -c Release --no-restore`→`pack --no-build -o ./artifacts`→列产物→push。**必须先 build 再 pack --no-build**（直接 pack 会在 net10.0 等编不出 DLL 只报 `not found on disk` 藏错误）。✅ 2026-09-18 首发 13 包成功。
- 用 `.slnf`（仅 13 库工程，排除 `DotNet.Test`(net6.0)/`DotNet.Test.46` 硬引用未入 Git 的 Aspose/Spire）。
- net4x 参考程序集：`Directory.Build.props` 给 net46/47/48 加 `Microsoft.NETFramework.ReferenceAssemblies` 1.0.3 + **`PrivateAssets="all"`**（否则泄漏 nuspec）。改后须重 restore。
- ⚠️ `dotnet nuget push` 通配符仅无目录部分时展开 → `"./artifacts/*.nupkg"` 不展开报 `File does not exist`（与"包没生成"同文案）。用 `"./artifacts/**/*.nupkg"` 或 pwsh 枚举 + `--skip-duplicate`。
- ⚠️ NuGet icon 不显示先查网络：`api.nuget.org` 被 302 到 `nuget.azure.cn` 镜像返回 `application/octet-stream`+`nosniff` 拒渲染 → 包侧无问题勿改 csproj；验证 `wsrv.nl/?url=api.nuget.org/v3-flatcontainer/<id>/<ver>/icon`。
- 包内 README 在 nuget.org 渲染，依赖段须与 csproj 同步（曾落后一年已修 11 个）。
- 发版前置：`DotNet.Test` 加 `IsPackable=false`；`DotNet.Test.46.csproj` 加空 `<Target Name="Pack" />`；CHANGELOG 收口。`pack` 须抓退出码。

## 五、多语言层 Msg
- `Msg.cs`+`Resources/MsgPack*.cs`；默认 zh-CN、内置 en、词条 400。回退 `en-US→en→zh-CN→键名`，绝不抛。
- 248 个 `Msg####` 编号键已改语义键（字段名≠键，`Msg.Get("Msg0001")` 失效静默返回键名；查语义见 `Msg-Key-Rename-Map.md`）。`AppMessage.Msg####`/`Service.*` 静态字段保持不动（二进制兼容），只改调用点。
- 枚举本地化改读取端 `EnumUtil.ToDescription`/`GetEnumDescriptions`（未登记回退特性原文）。
- 2026-09-18 强类型层 `Msg.Typed.cs`（400 成员，21 分组）。不提供 culture 重载；成员只持键，`Register`/`LoadJsonOverride` 自动生效。
- ⚠️ `DotNet.Util.Msg` 同名冲突（2026-09-15，未修）：`DotNet.Web.UI.BasePage` 包内另有同名 `Msg`（WebForm 弹窗）→ 本包 CS0436 警告，消费端两包同引时 `Msg` 二义。根治改名 `WebMsg`（破坏性，待大版本）。
- 键区分大小写；扫描遗留中文须大小写不敏感。`src/doc/*.md` 已转 UTF-8 无 BOM（全仓非 UTF-8=0）；Edit 保持原编码，改非 UTF-8 后须解码验证。勿加 `.gitattributes eol=crlf`（CRLF/LF 并存）。

## 六、Db 测试
- P1~P5 完成（119 连库用例）；net8.0 Db 288/288、net48 集成 105+1。
- `GetRecordByPage` sp 需手工建；`DupTestUserList`/`DupTestUserGetById` 由 fixture `EnsureProcedures()` 幂等建（`CREATE PROCEDURE` 须批首语句 → `EXEC('')` 包裹）。调 sp 分页重载须显式传 sortExpression（否则 `EXECUTE(NULL)` 报错）。
- 护栏：连接串 Database 非白名单 `DotNetUtilTest`→Assert.Fail；串行集合 `SqlServerTestCollection`。
- 坑：`Delete(table,null)` 重载二义→显式强转；`SqlBuilder.SetWhere(List)` 传 null→NRE；`BatchDelete` 无返回值（靠 `AggregateInt(MIN(Id))` 递归）；`Truncate` 重置 IDENTITY；`ExecuteReader` 用 `CloseConnection`→reader 须 Dispose。
- `DbUtil` 无 connectionString 重载读 static `DbUtil.ConnectionString`/`CurrentDbType` → 测试用 `_fixture.UseStaticConnection()` 包裹还原。net48 `AggregateDecimal` `#if NET48 Skip`。
- **兼容开关（默认均 false 保持旧行为，2026-12-26 已按用户要求统一收归 `BaseSystemInfo`，旧属性未发版直接删除）**：`BaseSystemInfo.EnableSqlServerOffsetFetch=false`（位于 `BaseSystemInfo.Database.cs`，默认全版本 SQL Server 走 ROW_NUMBER，true 且版本≥11 才走 OFFSET/FETCH，版本探测也随之跳过）；`BaseSystemInfo.UseInvariantCultureForConvertToString=false`（位于 `BaseSystemInfo.cs`，默认 CurrentCulture，true 走 InvariantCulture）。**支持配置变更**：已接入 `ConfigurationUtil.GetDatabaseConfig()`/`GetConfig()`（AppSettings 同名 key）和 `UserConfigUtil` 读取+`SaveConfig` 写入（同名 XML 节点），未改 `RegistryUtil`（现有 EncryptDbConnection 也不走注册表）。规则：调 `BaseConfiguration.GetSetting()` 时配置 key 存在则覆盖代码值、不存在保留代码值；显式传连接串 `Open(cs)` 不会自动触发 `GetSetting()`，需启动时主动调一次。若用 `UserConfig` XML（默认读 `StartupPath/{LogonTo}.xml`，`LogonTo` 默认 `Config`），可直接在 AppSettings 配 `ConfigurationFrom=UserConfig`（`GetSetting()` 入口已先调 `PreloadConfigurationFrom` 预切来源，首次即加载 XML，2026-12-26 修复）或代码先设 `ConfigurationFrom`。⚠️ `UserConfigUtil.SetValue` 只有传 `checkExists: true` 才会在节点缺失时新建 `<add>`（默认 false 只改已有节点），本轮两个开关在 `SaveConfig` 已传 `true`；其它老键在旧 XML 缺节点时 `SaveConfig` 不会补建。开关/CurrentCulture 测试一律标 `[Collection(CompatibilitySwitchTestCollection.Name)]`（DisableParallelization=true）。`FieldToArray` 已还原 `dt.Select()` 原实现（遍历 Rows/DefaultView 均会改变有主键或 Sort 时的顺序）。`DbHelper.Dispose` 不会提前释放 `OwnedDataReader` 的活命令（`_readerOwnedCommand` 跟踪）。
- **SQL Server 2012 真机已就绪并验证通过**（2026-12-25）：装在 VMware VM `C:\VM\Windows 10 x64.en.22H2.TEST\Windows 10 x64.en.22H2.vmx`（宿主 Win11 26100 不支持 SQL 2012），SQL 2012 Express SP4 `11.0.7001.0` 默认实例，IP `192.168.135.131,1433`，库 `DotNetUtilTest`（含 `GetRecordByPage` SP），VM 已禁休眠（密码问用户，勿写入文件）。跑集成测试设 `DUP_TEST_SQLSERVER` 指向它。真机抓出并修复 `tableName` 传子查询时默认 `ROW_NUMBER` 分支漏走 `GetOffsetFetchSource(tableName)` 导致派生表无别名 `T` 报 `Msg 102` 的 Bug。验证：集成 106/106、非集成 1263/1263、9 个分页重载开关 false/true 98 组结果一致。

## 七、用户约定
- 禁自动 commit/push/tag：改动本机完成，汇报等确认；Git 命令只给文本。发版/提交拆独立 commit。
- 修复/升级后必逐项目/TFM 构建验证 0 错误；重视 net4x 兼容。
- 代码检查先给 Bug 清单+严重度（🔴/🟠/🟡），确认后再改；严格增量、不擅自扩范围。
- **发版计划（2026-12-26 用户定）**：B1（版本号策略：当前 `[Unreleased]` 含多项行为/破坏性变更却仍 `VersionPrefix=1.2`，且 `PostgreSql` 停在 `1.1`，需决定是否统一升 `1.3`）与 B3（打 `v*` tag / 手动触发 `publish-nuget.yml` 发版）**绑定在下个月月初（2027-01 月初）一起做**，此前不提前升版本号或打 tag。
- 升级 NuGet 先核实许可证（NPOI 2.8.0 商业 EULA 回退，Apache-2.0 2.7.6 安全上限）与 TFM 兼容。
