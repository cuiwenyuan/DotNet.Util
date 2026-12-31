# CHANGELOG

All notable changes to this project will be documented in this file.

The format is based on "Keep a Changelog" and follows Semantic Versioning.

## [Unreleased]

### Changed
- **`BaseUtil.ConvertToDouble` / `ConvertToFloat` / `ConvertToNullableDouble` / `ConvertToNullableFloat` 的行为变更（B-16）**：
  当入参本身就是 `double` / `float` 时，快路径直接原样返回，不再经 `Convert.ToString` + `Double.TryParse(NumberStyles.Number)` 往返。
  - 修复：绝对值极大/极小的有限值（如 `double.MaxValue`、`double.Epsilon`、`1e308`）在原实现下因指数形式不被 `NumberStyles.Number` 解析而**静默返回 0**，现保留原值。
  - 行为变更：`NaN` / `+∞` / `-∞` 在原实现下同样解析失败返回 `0`，现原样返回 `NaN` / `±Infinity`。若下游用 `== 0` 判断"转换失败"，需改用 `Double.IsNaN` / `Double.IsInfinity` 显式判断。
  - 非 `double` / `float` 入参（string / decimal / int / null / DBNull 等）行为完全不变。
- **`MemoryUtil.GetAllKeys` / `SearchByRegex` / `RemoveByRegex` 的失败行为变更（B-12）**：
  新增对 `Microsoft.Extensions.Caching.Memory` 8.x / 10.x 内部结构（`CoherentState._stringEntries` + `_nonStringEntries`）的反射适配，
  修复了这些版本上 `RemoveByRegex` **静默不删任何缓存**的问题（用户角色缓存、消息队列缓存此前从未被清理）。
  当所有反射路径均失败时，由原实现的静默返回空改为显式抛 `InvalidOperationException`（含程序集版本信息）。
  调用方若依赖"匹配不到就静默跳过"，需留意未来 MemoryCache 内部结构再次变更时会抛出异常。
- **`BaseUtil.ConvertToString` 区域性格式开关（默认保持原行为）**：默认仍走 `Convert.ToString(value)`（跟随 `CurrentCulture`），升级后日期/小数格式完全不变。
  - 开关统一由 `BaseSystemInfo.UseInvariantCultureForConvertToString`（位于 `BaseSystemInfo.cs`）持有并控制（代码赋值或配置文件变更，不提供 `BaseUtil` 上的重复属性）：设为 `true` 后，非 `string` 入参改用 `Convert.ToString(value, CultureInfo.InvariantCulture)`：数值小数点固定 `.`，日期变为固定美式格式（如 `zh-CN` 下 `DateTime` 输出 `12/25/2026 14:30:00` 而非 `2026/12/25 14:30:00`），适合跨系统日志/协议拼接场景。
  - 支持通过 `BaseConfiguration.GetSetting()` 读取配置键 `UseInvariantCultureForConvertToString`（`AppSettings` 的 `<add key="UseInvariantCultureForConvertToString" value="true"/>` 或 `UserConfig` XML 同名 `<add>` 节点）变更：配置 key 存在时覆盖代码值，不存在时保留代码值；`UserConfigUtil.SaveConfig` 保存时若 XML 缺少该节点会自动补建。若放在 `UserConfig` XML 中，可在 `AppSettings` 配 `ConfigurationFrom=UserConfig`（`GetSetting()` 入口会先预读该键切源，首次即加载 XML）或代码先设 `BaseSystemInfo.ConfigurationFrom = ConfigurationCategory.UserConfig` 再调 `BaseConfiguration.GetSetting()`。
  - `string` 原样返回、`null` 返回 `string.Empty`、`DBNull.Value` 返回 `null` 在两种模式下均不变。
  - 影响面提示：库内 `DataRowReadExtensions` / `DRDataReader` 内部经 `ConvertToString` 把非字符串列转成字符串的映射路径同样遵循该开关（开启 `true` 后，`DateTime`/`decimal` 列映射到 `string` 属性时也会采用固定格式）。
- **`DbHelper.Open(string connectionString)` 事务保护**：在 `InTransaction == true` 时改为抛 `InvalidOperationException`（原实现会静默 Close + Dispose 事务所在连接，破坏未结束的事务）。请先提交或回滚事务再切换连接串。
- **`DbHelper.ExecuteReader` 命令生命周期与返回类型调整**：
  - 返回包装器 `OwnedDataReader`（继承 `DbDataReader`、实现 `IDataReader`），不再直接返回具体 provider 的 reader。方法签名仍是 `IDataReader`，正常调用无感；但外部强转具体类型（如 `(SqlDataReader)...`）会抛 `InvalidCastException`，请统一按 `IDataReader` / `DbDataReader` 使用。
  - `DbCommand` 生命周期跟随 reader 关闭时释放（修复原先返回前 `using` 提前释放命令的问题）；因此返回前不再清空 `DbCommand.Parameters`。reader 关闭后命令被释放并同步清掉 `DbHelper` 内部的 `DbCommand` 引用；在 reader 未关闭前调用 `DbHelper.Close()` / `Dispose()` 也不会提前释放仍由 reader 持有的活命令（连接本身的关闭行为不变）。
- **`Fill` 填充方式调整**：`Fill(DataTable)` 与 `Fill(DataSet, ...)` 均先填充临时表/临时 DataSet，成功后按列名追加导入调用方对象（`RowState` 为 `Unchanged`），填充失败返回 `null` 且不污染调用方已有数据。
  - 导入为追加语义、不按主键合并覆盖已有行；与 `DataAdapter.Fill` 一样，若与已有主键/非空约束冲突会在导入阶段失败并回滚本次导入的行与列。
  - 目标表预先定义了计算列（`Expression`）时，计算列值由目标表自行计算，不从查询结果写入。
- **SQL Server 分页策略开关与参数校验**：
  - 开关统一由 `BaseSystemInfo.EnableSqlServerOffsetFetch`（位于 `BaseSystemInfo.Database.cs`）持有并控制（代码赋值或配置文件变更，不提供 `DbUtil` 上的重复属性），默认 `false`：分页方法**继续使用原有 `ROW_NUMBER` 分页**，升级后所有 SQL Server 版本的分页 SQL 文本与执行计划缓存均不变，也不会额外做版本探测。
  - 设为 `BaseSystemInfo.EnableSqlServerOffsetFetch = true` 后，`CurrentDbType == SqlServer` 且检测到 `ServerVersion` 主版本 ≥ 11（SQL Server 2012+）时使用 `ORDER BY ... OFFSET ... ROWS FETCH NEXT ... ROWS ONLY`；2008/2008 R2 或版本探测失败时仍回退 `ROW_NUMBER`（版本号按连接串缓存）。
  - 支持通过 `BaseConfiguration.GetSetting()` 读取配置键 `EnableSqlServerOffsetFetch`（`AppSettings` 的 `<add key="EnableSqlServerOffsetFetch" value="true"/>` 或 `UserConfig` XML 同名 `<add>` 节点）变更：配置 key 存在时覆盖代码值，不存在时保留代码值；`UserConfigUtil.SaveConfig` 保存时若 XML 缺少该节点会自动补建。
  - 配置加载注意：显式传连接串调用 `Open(connectionString)` 时需在程序启动时主动调用一次 `BaseConfiguration.GetSetting()`。若开关放在 `UserConfig` XML 中（默认读取 `StartupPath` 下 `{LogonTo}.xml`，`LogonTo` 默认 `Config`），可直接在 `<appSettings>` 配 `<add key="ConfigurationFrom" value="UserConfig"/>`（`GetSetting()` 入口会先预读该键切换来源，首次调用即加载 XML），也可代码先执行 `BaseSystemInfo.ConfigurationFrom = ConfigurationCategory.UserConfig` 再调 `GetSetting()`。
  - 两种模式下 `pageNo` 导致偏移量为负（如 `pageNo <= 0`）或 `pageSize < 0`、分页偏移超出 `long` 时均抛 `ArgumentOutOfRangeException`（原先生成非法偏移的 SQL）。
- **序列名校验与数据库支持范围**：`GetOracleSequence` / `GetOracleStoreCounter` / `GetDb2Sequence` 的序列名仅允许字母、数字、下划线以及可选单层 `schema.` 前缀（如 `SCHEMA.SEQ`），其他字符或三段及以上名称抛 `ArgumentException`（原实现直接拼接 SQL 不过滤）。`Increment` / `Decrement` / `Increment(count)` 新增 PostgreSQL、SQLite 走表序列分支。
- **JSON 工具实现替换为 `JToken`（`GetJosnValue` / `JsonToDataTable`）与 `JsonSplit` 异常策略**：
  - `GetJosnValue`：字符串值返回不带引号的原文，嵌套对象/数组返回完整紧凑 JSON，非法 JSON 或键不存在返回空串（原字符串截取方式对嵌套对象可能截断，且对未加引号的非标准键更宽松）。
  - `JsonToDataTable`：不再篡改值内的中文逗号/冒号或剥离所有引号；列取所有行字段的并集、类型为 `string`；支持根节点为裸 `JArray`。空数组（无有效列）或非法 JSON 返回 `null`（与旧约定一致，不抛 `JsonReaderException`）。
  - `JsonUtil.Split` / `SplitArray` / `ToXml` 底层 `JsonSplit.Split` 捕获到内部异常时改为记录日志后重新抛出（原静默吞掉异常返回已解析的部分结果）。
- **`Fill` 失败返回值透传**：原忽略 `Fill(DataTable)` 返回值的 11 处内部调用点（`DbUtil.Fill(connectionString, ...)`、`GetFromProcedure` 两个重载、`SQLBuilder`、父子节点查询系列 5 处、`BaseExceptionManager`、`GetPreviousNextId`）现统一接收 `Fill` 返回值。查询/存储过程/导入失败时这些 API 返回 `null`（`GetPreviousNextId` 同时将上下条主键置为 `string.Empty`），不再返回误导性的空表掩盖数据库错误。

### Fixed
- **SQL Server 2012+ `OFFSET/FETCH` 分页派生表别名错误**：修复 `GetDataTableByPage` 自定义 SQL 重载经 `ToTableName()` 包裹成 `(SELECT ...)` 后未补表别名，导致生成 `SELECT * FROM (SELECT ...) ORDER BY ...` 在 SQL Server 报 `Incorrect syntax near the keyword 'ORDER'` 的问题；同时避免对已带 `) T` 别名的子查询再外包括号造成 `((...) T) T` 语法错误（统一由 `GetOffsetFetchSource` 规范化）。
- **`Fill(DataSet)` 覆盖已有行与导入非原子问题**：`Fill(DataSet, ...)` 原先用 `dataSet.Merge(stagingSet)`，目标表有主键时会静默用数据库值覆盖已有行；现改为按 Fill 语义的追加导入（`ImportFilledDataSet`），`ImportFilledRows` 在中途异常时回滚已追加的行和列，兑现“失败时调用方对象保持不变”的约定。
- **`DrDataReader` 跨结果集缓存串数据风险**：列类型不再用 `Type[]` 缓存，改为每次取 provider 实时 `GetFieldType`（不装箱的索引查询），避免结果集切换后拿旧类型调 `GetInt32`/`GetString` 抛 `InvalidCastException`；新增 `DrDataReader.NextResult()`（自动清空序号缓存并切结果集）与 `DrDataReader.ClearCache()`，供跨结果集复用包装器时安全清理序号映射。
- **`JsonSplit` 畸形 JSON 死循环与对象池泄漏**：修复嵌套子值未闭合导致 `GetValueLength` 返回 0、外层 `i = i + length - 1` 原地不动形成死循环（100% CPU）的问题；`finally` 中池化 `StringBuilder` 现正常归还对象池而非仅置空引用。
- **`FileLogUtil` 裸文件名漏扩展名**：`FileLogUtil.WriteLog` 传入无下划线且不含扩展名的文件名时，现自动补齐 `extension` 后缀（同时避免旧实现退化成 `*.log` 匹配同目录其他日志文件）。
- **SQL Server 分页 `tableName` 重载子查询别名（含默认 `ROW_NUMBER` 分支）**：`GetDataTableByPage` / `ExecuteReaderByPage` 的 `tableName` 重载在传入裸 `SELECT` 或 `(SELECT ...)` 子查询时，`OFFSET/FETCH` 与 `ROW_NUMBER` 两个分支统一经 `GetOffsetFetchSource` 补齐派生表别名 `T`（原 `ROW_NUMBER` 分支在默认模式下直接拼入 `(SELECT ...)`，SQL Server 2012 真机报 `Incorrect syntax near ')'` / `'WHERE'`）。普通表名原样保留。
- **事务中 `ExecuteReader` 误关连接**：`DbHelper.ExecuteReader` 在事务未结束时改用 `CommandBehavior.Default`（非事务仍为 `CommandBehavior.CloseConnection`），修复关闭 reader 时连带关闭底层连接导致未提交事务被回滚的问题。
- **Oracle 序列 `schema.` 前缀被 `Cut(30)` 截断**：`GetOracleSequence` / `GetOracleStoreCounter` 的 30 位长度上限改为只截断 `.` 后的序列名本身（`NormalizeOracleSequenceName`），不再因 schema 前缀挤占长度而截坏合法序列名。
- **`FieldToArray` 数组顺序保持原语义**：保持原 `dt.Select()`（默认视图/主键索引顺序）输出行顺序，不因遍历 `dt.Rows` 物理插入顺序而在有主键/视图排序时改变返回顺序。
- **`DotNet.Util.Db` nuspec `net10.0` 组补声明 `System.Data.SqlClient`**：csproj 中 `System.Data.SqlClient 4.9.1` 的 ItemGroup 条件补上独立的 `net10.0` 组（不强加 `System.ValueTuple`），消除原先仅靠 `Microsoft.Windows.Compatibility` 传递依赖间接拉入 `SqlClient` 的脆弱性。
- **`DotNet.Util.Db.SQLite` 精简冗余托管依赖**：在 `net47/net48/net6.0/net8.0/net10.0/netstandard2.0/netstandard2.1` 下用纯原生包 `SQLitePCLRaw.lib.e_sqlite3 2.1.13`（Apache-2.0）替代 `Microsoft.Data.Sqlite 10.0.14`。`System.Data.SQLite 2.0.4` 本身 P/Invoke `e_sqlite3` 且不依赖 `Microsoft.Data.Sqlite` 托管 API，替换后原生引擎版本与 SQLite 运行时行为不变，消费方输出目录不再多出 `Microsoft.Data.Sqlite.dll`、`SQLitePCLRaw.core.dll` 等未使用的托管程序集。
- **包内 README 与依赖明细文档同步**：修正 `DotNet.Util` 包 README 中不存在的方法示例（改为 `BaseConfiguration.GetSetting()`）及过期的依赖版本号；同步 `DotNet.Util.Db`（ValueTuple/SqlClient TFM 范围、分页开关与 `ExecuteReader` 包装器说明）、`DotNet.Util.Db.SQLite`（依赖矩阵）README 与 `src/NuGet.md`。
- **`ToTableName` 误判名称含 `select` 的普通表名**：原按子串 `IndexOf("SELECT") >= 0` 判断是否为查询，导致 `UserSelectList`、`SelectLog` 等普通表名被包成 `(UserSelectList)` 而在 SQL Server 报 `Msg 102` 语法错误。现仅在字符串以独立关键字 `SELECT`（忽略前导空白与大小写，后跟空白/`(` / 注释）或 `WITH` 开头时才包括号；普通表名、已带括号子查询行为不变。
- **`ConfigurationFrom` 配置键首次加载顺序**：`BaseConfiguration.GetSetting()` 入口现先预读 `AppSettings` 的 `ConfigurationFrom` 键再按来源分发（键不存在时保持当前来源不变），修复了原先仅靠 `<appSettings>` 配置 `ConfigurationFrom=UserConfig` 时首次 `GetSetting()` 仍按默认源读取、末尾才切源而不加载 `UserConfig` XML 的问题。
- **条件编译符号修复（net6/8/10 静默功能缺失）**：`RegistryUtil`、`MachineInfo`、`AssemblyUtil`、`HttpContextUtil`、`DrawingUtil`、`DotNet.Util.Plus/PathProvider`、`HttpUtil.HttpPostAsync` 等原用 `#if NETSTANDARD2_0_OR_GREATER` 表达「非 .NET Framework」，但该符号在 net5+ 不定义，导致 net6/8/10 下注册表读写、机器硬件信息获取静默失效，以及 `AssemblyUtil`/`HttpContextUtil`/`DrawingUtil`/`PathProvider`/`HttpPostAsync` 等 API 根本未编译进程序集。现统一补 `|| NET5_0_OR_GREATER`（行为变更：net6/8/10 会真正使用 csproj 已声明的 `System.Management`、`System.Drawing.Common`、`Microsoft.AspNetCore.Http` 等依赖）。`RegistryUtil.SetValue` 同时对 HKLM 写权限异常做捕获并记录日志，避免非管理员进程启动崩溃。
- **区域性统一为 `InvariantCulture`（行为变更）**：`BaseUtil.ChangeType`（原 `Convert.ChangeType` 未传区域性，de-DE 下 `"1234.56"`→`123456`）、`BaseUtil.IsKeywords`、`StringUtil.ConvertToPascal`/`ConvertToCamel`（原 `ToUpper()`/`ToLower()` 在 tr-TR 下 `"id"`→`"İd"`）、`Utils.GetDate`/`GetDateTime`/`GetDateTimeF` 等日期格式化、`JsonUtil.DataTableToJson` 日期输出（原 th-TH 下输出佛历年份）。非 InvariantCulture 环境下相关返回值会变化，跨系统协议/日志更稳定。
- **`MemoryUtil` 跨 TFM 行为对齐**：`Remove` 在 netstandard/net5+ 分支原恒返回 `true`，现与 net462 一致（键不存在返回 `false`）；net462 的 `Set(..., CacheDependency, ...)` 不再丢弃 `dependencies` 参数，且由 `Cache.Add` 改为 `Cache.Insert`（同名 key 可覆盖）。
- **跨平台路径拼接**：`UserConfigUtil.ConfigFileName`、`HttpUtil.DownloadPicture`、`IpUtil` 默认 IP 库路径改用 `PathHelper.CombinePath`（按运行时操作系统规范分隔符）取代硬编码 `"\\"`。
- **热点路径性能改进**：`JsonUtil.ObjectToJson` 移除无意义的 UTF-8 字节往返；`JsonUtil.DataTableToJson` 预计算列名并按列序取值；`MemoryUtil.SearchByRegex` 缓存已编译正则（上限 64 条）；`DataReaderExtension.ToAnyList`/`ToAnyEntity` 按 `(Type, 列名序列)` 缓存 `PropertyInfo[]` 并消除重复索引器读取；`DbHelper.ImportFilledRows` 预先计算列映射并按列序取值（保持 staging、表达式列、追加与回滚语义不变，5000×10 实测约 2.2x）；`FileLogUtil.GetLogPath` 调用线程命中缓存时不再同步做 `Directory.Exists`/`File.Exists`/`FileInfo.Length`，改为后台写线程写前检查轮转并在写失败时失效重解析（1000 次实测 68~93ms → 2~6ms，外部删除日志文件与 `LogFileMaxSize` 轮转语义保持）。
- **第 11 轮复查修复**：
  - `HttpContextUtil.GetCurrentHttpContext` 兼容 `AsyncLocal<HttpContext>`（Microsoft.AspNetCore.Http 2.x）与 `AsyncLocal<HttpContextHolder>`（ASP.NET Core 8+）两种内部实现，修复 net6/8/10 下启用该类型后必抛 `ArgumentException` 的问题；内部字段缺失时返回 `null` 而不抛。
  - `ReflectionUtil.ChangeType2` 显式传 `InvariantCulture`；`SmsUtil.Aliyun` 的阿里云短信 `Timestamp` 补 `InvariantCulture`（避免 th-TH 输出佛历年份）；`BaseSequenceManager` 与 `DbUtil.Exists` 的 Oracle/DB2 标识符转大写改 `ToUpperInvariant`；`DotNet.Business` 缓存键/检索键的 `.ToLower()` 统一改 `ToLowerInvariant`。
  - `FileLogUtil` 后台写线程对单条日志处理加兜底 catch，避免路径解析/目录创建异常永久终止写线程；写盘失败的错误日志带标记，防止持续失败时自喂循环无限入队。
  - `VerifyCodeImage.CreateImageOnPage` 补齐 netstandard/net5+ 分支（写入 `Response.Body` 并规范 `using` 释放）；`Utils.GetMapPath` 与 `LogUtil` 去掉硬编码 `"\\"`，用 `PathHelper.CombinePath` 跨平台拼接并把 `~` 解析为应用根目录；`PathProvider.MapPath` 去除前导分隔符防止绝对路径覆盖 `WebRootPath`。
  - `RegistryUtil` 与 `MachineInfo` 及时 Dispose `RegistryKey` / WMI 对象与集合句柄。
- **第 12 轮复查修复**：
  - **行为变更**：`HttpUtil.HttpGetAsync` / `HttpPostAsync` 不再捕获异常并把 `ex.Message` 当作响应正文返回，改为与同步 `Get`/`Post` 一致直接抛给调用方（原 netstandard2.0/2.1 及本轮启用的 net6/8/10 均受影响；调用方需用 try/catch 处理网络/URI 异常）。
  - `BaseSystemInfo.GetNewOpenId` 改为后台线程并捕获异常记录日志，避免网络异常终止进程或前台线程阻塞退出；`BaseSystemInfo.AppIco` 改用 `PathHelper.CombinePath` 取代硬编码 `"\\"`。
  - `HttpUtil.DownloadPicture` 与 `Utils.GetMapPath` 拒绝绝对路径及 `..` 段越出应用根目录。
  - `JsonUtil.DataTableToJson` 的 `\/Date(ms)\/` 正则替换改用 `JsonConvert.ToString` 输出带引号且转义的合法 JSON 字符串。
- **第 13 轮复查修复**：
  - `JsonSplit.Split` 对未加引号的 JSON `null` 字面量判定不再依赖 `json[i - 5] == ':'` 的位置猜测，改为记录当前值是否以引号开始；修复 `{"a":  null}`、`{"a":null }` 等带空白场景下解析成 `"null"` / `"null "` 的问题，带引号的 `"null"` 仍保留为字符串。
  - `BaseManager.RemoveCache(int/long/string)` 与 `BaseUserRoleManager.RemoveCache(int)`、`BaseMessageQueueManager.RemoveCache` 的缓存失效正则改用 `Regex.Escape` 转义表名/前缀并去掉误加在 `.` 后的 `+`（原 `.+\d+` / `.+\w+` 会匹配任意字符并误删相邻实体缓存）；消息队列前缀正则同步改为正确的后缀通配。
  - `Utils.TransHtml` 与 `WebUtil.UpLoadFile` 用 `PathHelper.CombinePath` 取代硬编码 `"\\"`，并给 `TransHtml` 的 `StringWriter` / `FileStream` 补 `using` 确保异常时释放句柄（保留原有路径消毒与防穿越语义）。
- **第 14 轮复查修复**：
  - `SqlBuilder.SetWhere(string)` 剥离前导 `AND` 时增加单词边界判断，修复 `"ANDROID = 1"` 被截成 `"ROID = 1"` 生成错误 SQL 的问题；前导空白处理同步规范化。
  - `DbHelper.OpenAsync(string connectionString)` 补齐事务保护（与同步 `Open(string)` 一致，事务中抛 `InvalidOperationException`，不再静默销毁事务所属连接）。
  - `Utils.ReplaceString`（net4x）用 `MatchEvaluator` 按字面量返回替换串并加 1 秒超时，修复替换串含 `$1`/`$9` 时被当作正则捕获组破坏结果或抛异常的问题。
  - `XmlUtil` 统一路径解析：Windows 下 `/`、`~/` 仍按站点虚拟路径映射，Linux/macOS 下 `/...` 按真实绝对路径处理；`CreateXmlFile` 裸文件名不再因 `Directory.CreateDirectory("")` 抛 `ArgumentException`。
  - `StringUtil.ReplaceFirst` 改为字面量查找替换，修复 `"."` 等正则元字符把首字符误替换的问题；`UserConfigUtil.SetValue` 对缺 `key`/`value` 属性的 `<add>` 节点不再抛 NRE，键名比较改 `OrdinalIgnoreCase`。
  - `BaseLogonLogManager` / `BaseUserLogonManager` 的 3 处 `Task.Run` 补异常兜底并记录日志；`BaseUserManager.Manual.Logon` 密码比较改 `StringComparison.OrdinalIgnoreCase`。
  - `ZipUtil` 分段解析跳过目录时兼容 `/` 分隔符；`MemoryUtil.SearchByRegex` 正则加 1 秒超时；`SmsUtil.Aliyun.MySign` 与 `ExcelUtil` 的 `throw ex;` 改 `throw;` 并补 `using` 释放文件流。
  - `TraceabilityUtil.UnMixup` 空串/`null` 改抛 `ArgumentException`；`ListUtil.ListToDataTable` 跳过索引器属性；`CalculateExpression.Calculate` 限制递归深度避免 `StackOverflowException`；`CsvUtil.ExportCsv` 不再修改调用方传入的 `fieldList` 字典。
- **第 15 轮复查修复**：
  - `PostgreSqlHelper.GetInstance()` 改为直接返回 `NpgsqlFactory.Instance`。.NET Core/5+ 下 Npgsql 不再自动注册 `DbProviderFactories`，原 `DbProviderFactories.GetFactory("Npgsql")` 必抛 `ArgumentException`。
  - `OleDbHelper.PlusSign(params string[])` 修复 Access/SqlServer 分支结果恒为 `" + "` 且丢弃所有入参的问题，按入参顺序用 `" + "` 连接。
  - `SqlHelper.GetDbDateTime()` 补 `try/finally { Close(); }`，避免异常时连接未关闭。
  - `BaseUserManager` 登录统计：`LogonStatistics` 的缓存写入显式传 1 年 TTL（原默认 1ms 立即过期）、唯一用户集合空引用与 `HashSet.Add` 返回值误写缓存问题修复（新增 `IncreaseLogonCount` / `AddLogonUniqueUser`，并对 `userInfo == null` 提前返回）；`GetActiveUsers` 缓存读取类型由 `List<int>` 改为与写入端一致的 `HashSet<string>` 并 `int.TryParse`。
  - NPOI 数值单元格误判为日期：`ImportUtil.GetCellStringValue` 与 `ExcelUtil.Import.GetCellStringValue` 的数值/公式分支先调用 `DateUtil.IsCellDateFormatted`，普通数字按 `InvariantCulture` 返回数值（原实现 `DateCellValue` 对任意数字都返回日期，`123` 会变成 `1900/5/2`）。
  - `ExcelUtil.Npoi`：`ExcelToDataTable` 对空表（表头行为 `null`）返回空表、跳过中间空行不再抛 NRE；`GetValueType` 公式单元格读取缓存结果（`CachedFormulaResultType`）；`GetExcelCellToProperty` 修复文本单元格转数值类型（原访问 `NumericCellValue` 抛 `InvalidOperationException`）、公式单元格取缓存值、`GUID` 用 `Guid.TryParse`（原 `Convert.ChangeType` 不支持 `Guid`）、`DateTime` 日期格式单元格直接取 `DateCellValue` 并支持文本日期按 `InvariantCulture` 解析。
  - `ImageUtil`：`GetExif` 修复 `0x9003`/`0x0132` 判断写错字段导致 `UpdateTime` 永远取拍照时间的问题；新增 `ParseExifDateTime` 支持 EXIF 冒号日期格式 `yyyy:MM:dd HH:mm:ss`；`CompressImage` 全部 GDI 对象 `using` 释放、递归透传 `isAutoRotate`/`keepExif`，仅在压缩成功后按 `deleteOrignalImage` 删除原图。
  - 百度 OCR / 微信小程序 token 缓存：`Access_ExpirationTime` 写入格式由不可解析的 `HH:mm:ss:ffff` 改为 `HH:mm:ss.fff`，读取改用 `DateTime.TryParse(..., InvariantCulture)`，修复 token 每次都判过期或抛异常的问题；`BaiduOcrUtil`/`WeChatMiniProgramUtil`/`HttpRequestUtil` 的请求流、响应流、`StreamReader`、`FileStream` 补齐 `using`，小程序下载路径改用 `PathHelper.CombinePath`。
  - `MailUtil.Send`：仅在 net4x 且 SSL 465 时走 `System.Web.Mail`；非 net4x 不再落入空分支伪装发送成功；`SmtpClient`/`MailMessage` 用 `using` 释放；`SendByThread` 对 `title`/`body` 为 `null` 做保护。
  - `BaseUserManager.ChangePassword`：目标用户统一为 `userId`（缺省回退 `UserInfo.UserId`），原实现用当前登录人校验原密码却更新 `userId` 对应账号；`BaseUserLogonManager` 返回 `null` 时返回 `UserNotFound` 而非 NRE；密码比较改 `OrdinalIgnoreCase`；`UserInfo == null` 保护。
  - `ThumbnailUtil`/`WatermarkUtil`：修复多处 `throw e;` 丢失堆栈、提前返回分支不释放 `Image`/`Graphics`/`Bitmap`/`Font`/`Brush`/`EncoderParameters`、`GetRemoteImage` 未释放 `HttpWebResponse` 连接的问题。
  - `Utils`：`IsCompriseStr`/`GetInArrayId`/`IsImgFilename`/`GetEmailHostName` 等补 `null` 保护并改用 `OrdinalIgnoreCase`/`ToLowerInvariant`；`IsValidEmail` 等全部校验方法对 `null` 返回 `false` 并给正则加 1 秒超时；`GetDate`/`GetStandardDateTime` 改为先按 `InvariantCulture` 解析（修复 th-TH 下 `"2026-12-26"` 被解析成佛历 `1483` 年），格式化固定 `InvariantCulture`；`SplitString` 对分隔符 `Regex.Escape`；`GetRamCode` 时间戳固定区域性；`BackupFile`/`RestoreFile` 改 `throw;`。
  - 其余区域性/空引用修复：`DateUtil.ToDate`（改用 Invariant 优先）、`BaseLogManager`/`BaseModuleManager`/`BaseOrganizationManager` 日期解析、`DateUtil.ToString`、`FileUtil.GetFriendlyFileSize`/`BytesToReadableSize`/`GetMimeType`、`ValidateUtil`/`Validation`（含 `IsNullOrWhiteSpace` 与正则超时）、`RequestUtil`、`BaseUserInfo.GetUrl`、`WebUpload`（`fileExt == null` 不再 NRE）、`SecretUtil`（`SqlSafe(null)` 与 `VerifyData` 非法 Base64 返回 `false`）、`SmsUtil.Aliyun`、`DomainUtil`（`Split` 越界与 WMI 属性 `[0]` 越界）、`WebUtil.JWT`（`payload == null` 与误导性日志）；新增 `Round15FixTests`（net8.0 12 例 / net48 13 例）。
- **第 16 轮复查修复**：
  - 分页 SQL 子查询判定统一改用 `DbUtil.IsSelectStatement`（按独立关键字判断，`IsSelectStatement` 改为 public）：`BaseManager.GetDataTableByPage` / `GetExecuteReaderByPage` 原用 `IndexOf("SELECT")`（表名 `UserSelectList`、`SelectLog` 被误判为子查询包成 `(UserSelectList)` 生成非法 SQL）；`DbUtil.GetDataTableByPage` / `ExecuteReaderByPage` 的 Access/MySQL/SQLite/PostgreSQL 分支同样误判；SQL Server/Oracle 分支原 `StartsWith("SELECT") && !EndsWith(")T")` 会把以 `)T` 结尾的合法查询漏包，生成 `* FROM SELECT ...` 非法 SQL。
  - `QqwryUtil`：先用 `IPAddress.TryParse` 校验 IP 再打开文件（非法 IP 时不再泄漏 `FileStream`）；静态 `_fs`/`_loc`/索引加锁避免并发查询互相移动流位置；每次查询重置结果避免查不到时返回上一个 IP 的残留位置；`ReadString` 读取到流尾/超长时终止，修复截断数据无限循环内存耗尽；`Dispose` 空安全。
  - `XmlConfigUtil`：`GetValue` 存在读锁升级写锁路径，`finally` 补释放写锁（异常时不再永久死锁）；默认路径 `XmlConfig\Config.config` 在 Linux/macOS 上统一为平台分隔符；应用目录前缀校验补分隔符边界（`C:\app` 不再误放行 `C:\app2\...`）。
  - `WordUtil.SaveXWPFDocument`：`FileStream` 创建失败时 `finally` 的 `fs.Close()` 抛 `NullReferenceException` 掩盖真实异常，改 `fs?.Close()`；相对路径无目录时 `Directory.CreateDirectory(null)` 抛 `ArgumentNullException`，改为先判空。
  - `ThumbnailUtil`：`SetImage` 重复调用先释放旧图；`SaveImage` 无需缩放时也释放源图（不再锁文件至 GC）；裁剪重载的 `MemoryStream` 用 `using`；`MakeRemoteSquareImage`/`MakeRemoteThumbnailImage` 解析图片失败时也关闭响应流。
  - GDI 资源释放：`DrawingUtil.DrawVerifyCode` 的 `Pen`/`SolidBrush`/`Font`/`MemoryStream` 全部释放，`DrawVerifyCodeBase64String` 在字节为 null 时返回空串而非 `ArgumentNullException`；`VerifyCodeImage.CreateImage` 的 `Graphics`/噪点 `Pen`/边框 `Pen`/每字符 `Font`+`Brush`/`TwistImage` 返回后的旧 `Bitmap` 以及 `TwistImage` 的白色 `SolidBrush` 全部释放。
  - 区域性（`InvariantCulture`/`Invariant` API）：`BaseUtil.ConvertToDateToString`、`BaseUtil.GetDateTime`、`BaseLogonLogManager.Report.GetDailyLogin` 的 SQL 日期字面量（th-TH 下原输出佛历年份）、`FileUtil.GetFileSize`（de-DE 下原输出 `1,5 GB`）、`LogUtil` 日志文件名（原 th-TH 下生成 2569 年文件名）、`FileLogUtil`/`BaseUtil`/`DbHelper`/`MemoryUtil`/`BaseSequenceManager`/`BaseUserLogonManager` 日志时间戳、`BaseUserManager.Manual.Mail` 登录通知时间、`SmsUtil.Aliyun` 的 `SpecialUrlEncode`/`MySign`、`BaseUserManager.EncryptUserPassword`、`ValidateUtil.IsVIN`、`Utils`（`CleanInput`/`FindNoUtf8File`/`ValidateStr` 规则类型/`GetFileExtName`）、`WebUtil.LogOn` 的 `Charset` 比较（并补 null 保护）、`DotNet.Web.UI.BasePage.BasePage` 的 `url.ToLower()`。
  - 正则超时/健壮性：`Validator`（`IsNumeric`/`IsDouble`）、`EncodingUtil.Utf8DetectionRegex`（5 秒）、`IpUtil.Ipv4Regex`、`SQLBuilder.RegSeq`、`DbHelper.Method` 的 SQL 参数替换 `Regex.Replace` 均补 1~5 秒超时；`Utils.CleanInput` 补 null 保护；`SmsUtil.Aliyun.MySign` 的 `HMACSHA1` 用 `using` 释放。
  - 新增 `Round16FixTests`（net8.0 17 例 / net48 17 例）及 `DbUtilExtensionTests` 分页 SQL 回归 3 例。
- **第 17 轮复查修复**：
  - `EncodingUtil.DetectSuspiciousUTF8SequenceLength` 差一越界：条件 `buf.Length >= pos + 2` 在 `pos == Length - 2` 时成立但随后读取 `buf[pos + 2]` 越界；数据倒数第二字节为 `0xE2` 且 ANSI 代码页为多字节（如 zh-CN=936）时 `EncodingUtil.Detect`（`CsvUtil.ToDataTable` 等调用方）会抛 `IndexOutOfRangeException`。改为严格大于，并补回归用例。
  - 新增 `EncodingUtil.GetEncoding(string)`：按名称获取编码，.NET Core/5+ 下首次遇到 `GBK`/`gb2312` 等 ANSI 代码页（未注册 `CodePagesEncodingProvider` 时抛 `ArgumentException`“is not a supported encoding name”）自动注册后重试；替换 `LocationUtil.GetLocation`（原 `Encoding.GetEncoding("GBK")` 在 .NET Core 上抛异常被 catch 吞掉，导致百度兜底查询永远返回空）、`WebUtil.LogOn.SaveCookie`（`gb2312`）、`MailUtil.Send`（正文/主题编码 3 处）与 `SecretUtil.EncodeBase64`/`DecodeBase64` 的直接调用。
  - `MailUtil.Send` 收件人/密送解析：原实现只按 `,` 或 `;` 其中一种切分且不 Trim，`"a@x.com, b@x.com"` 会把带前导空格的地址交给 `MailAddress` 抛 `FormatException` 导致发送失败，同时含 `,` 与 `;` 时后半段整段漏拆；现统一按中英文逗号/分号切分并去除空白与空项。
  - `HttpUtil` 响应/请求流泄漏：`Get(string, Encoding, Hashtable)` 原先缺少 `finally` 未释放 `WebResponse`（成功路径连接不归还连接池）；`Delete` 的 `finally` 未与 `Post`/`Put` 对齐释放 `StreamWriter`。
  - `Validation` 空值健壮性：`IsDateTime`/`IsEmail`/`IsMobile`/`IsPassword`/`IsLoginName`/`IsQq` 传入 `null` 时原抛 `NullReferenceException`/`ArgumentNullException`，现统一返回 `false`。
  - `CsvUtil`：`ExportCsv(DataSet)` / `GetResponseCsv(DataSet)` 拼接多张表时未补换行，上一张表末行与下一张表表头粘在同一行导致 CSV 损坏；表头写分隔符改用显式首列标记（原用 `sb.Length > 0`，首列列名为空时会漏分隔符）；`GetResponseCsv(DataSet)` 补传被忽略的 `fieldList`；DataSet 导出改为 `Return()` 归还池化 `StringBuilder`。
  - `Paging.SortDirection` 赋 `null` 原抛 `NullReferenceException`，改为 `string.Equals` 回退 `"DESC"`。
  - `Utils.GetTrueForumPath`：`Substring(IndexOf, LastIndexOf + 1)` 第二参为长度而非结束下标，路径不以 `/` 开头时可能越界，改为 `last - first + 1`；`Utils.FormatBytesStr`、`SQLBuilder`/`DbHelper.Method` 的 `Trace.WriteLine` 时间戳补 `InvariantCulture`。
  - `Db/Expression/ReflectionUtil.ReplaceDataTableColumnType<OldType, NewType>` 新列类型原硬编码 `typeof(byte[])`（与 `NewType` 不符，传 `string` 等类型写入时抛 `ArgumentException`），改为按 `NewType` 推导（可空类型取底层类型）。
  - `StringUtil` 空值健壮性：`ConvertToCamel`（原对 `null` 调 `.Length` 抛 NRE）、`StringToUnicode`、`BytesToHexString`、`SplitMobile`、`IsAllEnglishLetterUpperCase`/`LowerCase` 补空值返回。
  - 新增 `Round17FixTests`（9 例，net8.0 9/9、net48 9/9；含 `EncodingUtil.Detect` 触发越界的数据、`MailUtil.SplitMailAddresses` 反射用例、`gb2312`/`GBK` 编码获取与 Base64 往返、`CsvUtil` 多表导出等）。
- **第 18 轮复查修复**：
  - `BaseEntity.GetLength(string, string)`（`IsValid` 的 `[StringLength]` 校验路径）原直接用 `Encoding.GetEncoding("gb2312")`：.NET Core/5+ 未注册 `CodePagesEncodingProvider` 时抛 `ArgumentException`（“is not a supported encoding name”），导致带 `[StringLength]` 的实体在 net6/8/10 下每次 `IsValid` 都崩溃；现改为 `EncodingUtil.GetEncoding`（按需注册后重试），net4x 行为不变。
  - `BaseUserInfo.GetUrl` 原只判断 `"http://"`，`https://` 开头的绝对地址会被误拼上 `BaseSystemInfo.WebHost`；现同时识别 `http://` / `https://` / 协议相对 `//`。`GetUserParameter` 判断“URL 是否已带 code 参数”原用 `url.IndexOf("code")` 全串子串匹配，路径中含 `code`（如 `/decode`、`/barcode`）时授权码被静默丢弃，现只认 `{code}` 占位符或 `code=` 查询参数（`?code=` / `&code=` / 开头 `code=`），已有 `code=` 参数不重复追加。
  - 数据库 `PlusSign`：`SqLiteHelper` 原返回 SQLite 并不支持的 `CONCAT(...)`，现改为 `||` 拼接；`SqLiteHelper` / `PostgreSqlHelper` / `MySqlHelper` 的 `PlusSign(params string[])` 传 `null` 或空数组时原先得到 `" CONCAT)"` 非法 SQL 或抛 `NullReferenceException`，现回退基类 `PlusSign()`（SQLite/PostgreSQL 为 `" || "`，MySQL 为 `" + "`）。
  - `Utils.CutString`（仅 net4x 编译）传 `null` 原抛 `NullReferenceException`，改为返回 `string.Empty`。
  - `ValidateUtil.IsTelephone`：`null`/空串/纯 `-` 原返回 `true`，现要求非空、仅含数字与 `-` 且至少一位数字；`ValidateUtil.CheckPasswordStrength` 空密码（`null`/`""`）原返回 `true`，现返回 `false`（其余规则“至少 8 位、含数字与字母、不含 123”保持不变）。
  - `JsonUtil` 的 `JsonSplit.Split` 原在识别到 `\` 转义符时直接 `return true` 把反斜杠丢弃，导致 `"\n"` 被解析成 `"n"`、`"\u4e2d\u6587"` 变成 `u4e2d\u6587`、`"\"` 等所有 JSON 转义全部损坏；现保留反斜杠并对键与带引号值统一按 JSON 规范反转义（`\" \\ \/ \b \f \n \r \t \uXXXX`，未知转义保留 `\x` 原样）。
  - `UserConfigUtil.SetValue(..., checkExists: true)` 在节点缺失时新建 `<add>` 节点后仍返回 `false`，现仅真正新增成功才返回 `true`。
  - `ExcelUtil`：`ExcelToDataTable` 表头为空改用 `Columns{i}`，表头重名时自动追加递增序号（`金额`、`金额1`…）不再抛 `DuplicateNameException`；`ExcelRowToEntity` 键形如 `"Sub."`（拆分后不足两段）原抛 `IndexOutOfRangeException`，现跳过该键；`ExcelToXlsxByNpoi` 带 `fieldList` 分支中异常 `continue` 导致列号不前进、后续列整体错位覆盖，现无论成败均推进列号。
  - 新增 `Round18FixTests`（13 例，net8.0 12/12、net48 13/13；`Utils.CutString` 用例仅 net4x 编译）。
- **第 19 轮复查修复**：
  - `ExcelUtil.ExcelToEntityList` 类型转换（`GetExcelCellToProperty`）原漏掉 `long`/`Int64`、`double`/`Double`、`bool`/`Boolean` 分支，且未处理 `Nullable<T>`（`Type.Name` 为 ``Nullable`1`` 匹配不到任何 case），导致这些属性导入后静默为 `0` / `false` / `null`；现补齐上述类型分支并先取 `Nullable.GetUnderlyingType` 底层类型做转换（`bool` 兼容布尔单元格与数字 0/1）。注意：升级后原本静默落默认值的列会真正写入 Excel 中的值。
  - `ExcelRowToEntity`（`Sub.Name` 嵌套属性映射）：子对象属性未初始化（`null`）且可写、可实例化时自动创建并回填父对象，不再对 `null` 目标 `SetValue` 抛异常后吞掉，导致子属性整列导入失败。
  - `ImportExcel`（仅 net4x 编译）：数据行原按 `row.FirstCellNum` 起顺序写入 `dr[0..]`，某行首单元格缺失时整行向左错位；现统一按表头列号映射到 `dr[j - headerFirst]`。表头重名时自动追加唯一后缀（原抛 `DuplicateNameException`），空表头回退 `Columns{i}`；日期单元格输出固定 `BaseSystemInfo.DateTimeFormat`（InvariantCulture，避免 th-TH 佛历等区域性差异）。
  - `EntityListToExcel2003`（仅 net4x 编译）：工作表名补过滤 Excel 禁用的 `[` `]` 等字符并截断至 31 字符（原 `CreateSheet` 抛 `ArgumentException`）；子属性键形如 `"Sub."` 时跳过（原越界）；子对象为 `null` 时跳过该列而非让整份导出失败；`DateTime.MinValue` 直接按 `DateTime` 类型比较置空（原先比对固定中文字符串 `"0001/1/1 0:00:00"`，非中文区域下失效）。
  - `WordUtil` 模板导出：
    - `CopyRow` 对无 Run 的段落（如模板单元格尾部空段落）不再调用 `targetCell.SetText(sourceCell.GetText())`——原实现会把整格全部文本重复写进新单元格，导致带空段落的模板每行数据内容翻倍；现按源段落 1:1 生成段落与 Run。
    - `ReplaceTextInRun` 去掉末尾无条件自递归：当替换文本自身包含占位符（如 `"{X}"` → `"A{X}"`）时原实现无限递归直至 `StackOverflow`（直接崩进程、无法 catch）；现改为有上限的非递归循环，自引用替换只执行一轮，其余以“文本未再变化”为收敛条件。
    - `ReplacePictureInRun` 不再 `Dispose` 调用方传入的 `PictureData` 流（仅释放本方法 `File.OpenRead` 打开的流），并在使用前复位可寻址流位置，修复同一图片跨段落/跨行复用时第二次读取失败或流已关闭的问题。
    - `ReplaceInTable` 跳过 `GetTableCells()` 为空的行，避免直接取 `cells[0]` 越界。
  - `RandomUtil.GetRandom(minimum, maximal)` 与 `GetRandom()`：当 `maximal` / `Maximal` 为 `int.MaxValue` 时 `maximal + 1` 溢出为负导致必抛 `ArgumentOutOfRangeException`；`NextInt` 改用 `long` 区间与 64 位随机数拒绝采样，覆盖 `[int.MinValue, int.MaxValue]` 全区间（跨度 `2^32` 也不会截断除零）且无取模偏差。
  - `Msg.Get(key, culture)` / `Msg.GetOrDefault(key, culture, defaultValue)`：`culture` 为 `null` 或空串时原跳过中文默认语言回退直接返回键名/`defaultValue`（与“回退规则同 Get(key)”文档不符），现先回退 `zh-CN` 再回退；`Register`/`LoadJsonOverride` 写入语言包时跳过 `null` 键词条，避免 `ConcurrentDictionary` 抛 `ArgumentNullException`。
  - 新增 `Round19FixTests`（net8.0 7 例 7/7、net48 9 例 9/9，net48 多出 2 例 `ImportExcel` 用例）。
- **第 20 轮复查修复（.NET Framework 老平台兼容专题）**：
  - `RequestUtil` 整个类在 net6/8/10 下根本不存在：原文件用 `#elif NETSTANDARD2_0_OR_GREATER` 提供非 net4x 分支，而该符号在 net5+ 不定义，netstandard2.0/2.1 分支还是空类，导致 net4x 老程序迁移到 .NET 6/8/10 后引用 `RequestUtil` 直接编译失败。现非 net4x 平台补齐不依赖 `System.Web` 的跨平台方法 `ParseUrl` / `GetResponse`（行为与 net4x 一致；`HttpContext` 相关方法仍仅 net4x 提供）。新增 `Round20FixTests`（4 例，net8.0/net48 双端验证行为一致）。
  - `DotNet.Web.UI.BasePage` 包 `MessageBox`（net4x WebForm 弹窗）全部方法直接字符串拼接 `<script>` 未做 JS 转义，消息含单引号时 JS 语法错误甚至被注入（同程序集 `Msg` 类已有 `JsEncode` 却未复用）；`ShowAlert(message, layerAlert)` 把 `layerAlert` 误传给 `Msg.LayerAlert` 的 `fail` 参数，默认调用弹出红色错误图标；`Redirect(url)` 为空时把纯文本注册为启动脚本（输出 `<script>跳转地址不能为空。</script>` 触发 JS 语法错误）。现统一复用 `Msg.JsEncode`（改 internal）转义、修正参数、空地址改为弹窗提示。
  - `BasePage.GetCurrentDbHelper(systemCode)`：`CWMS`/`ZBWMS`/`SPWMS`/`Budget`/`CardTicket`/`ITAMS` 六个子系统有对应 DbHelper 属性却缺 case，传这些 systemCode 时静默回落默认业务库（错库）；补齐。
  - `BasePage.IsUrlAuthorized` / `IsModuleAuthorized`：未判 `UserInfo == null`（`IsAuthorized` 有），未登录调用直接 `NullReferenceException`；补判空。
  - `WebUtil.LogonByLdap`：`userName` 未转义直接拼进 LDAP filter（`samAccountName={0}`），含 `( ) * \` 等字符时可构造过滤器注入匹配任意用户；这些字符在合法域账号中不出现，现直接拒绝登录。
  - `BasePage.ListServerCache`：原在循环内对每条缓存都执行 `GC.Collect()` + `GC.WaitForFullGCComplete()`，大缓存应用上诊断页每次打开触发成百上千次全代 GC（秒级卡顿）；改为统计前收集一次。
  - 核实为既有行为不改：`BasePage.GetParameterOpenId` 的 `Response.Write(userName)`（SSO 调试遗留，输出语义未动）、`BasePage.UserInfo` getter 不回写 Session、`GetOrganizationTree` 共享静态缓存键（组织树全用户一致）。

- **第 21 轮复查修复（缓存性能与缓存一致性专题）**：
  - `CacheUtil.Cache<T>` 缓存命中重复读取：内存分支先 `MemoryUtil.Get` 判空再 `MemoryUtil.Get` 取值，Redis 分支先 `RedisUtil.Get<T>` 判空再 `Get<T>` 取值（缓存命中每次多走一次 Redis 网络往返）；且缓存被写成其它类型时每次命中都抛 `InvalidCastException` 被 catch 后重新执行 `proc()` 并刷异常日志、从不修正脏缓存。现均改为单次读取 + 类型判断，脏类型条目自动删除后按未命中重算。
  - `BasePermissionManager.GetUserPermissionList`（每次页面权限校验的热路径）：① 命中路径也先抢全局 `static` 锁 `_permissionLock`，全站权限校验被串行化；② 声明了 `cacheTime`（1 天）却未传给 `CacheUtil.Cache`，实际落默认 1ms TTL，权限列表几乎每次都要重建；③ 回调里用 `userInfo.Id`/`userInfo.CompanyId` 而忽略传入的 `userId`（缓存键是 userId、数据却按 UserInfo.Id 查，且 `userInfo == null` 时 NRE）。现改为命中无锁、未命中加锁二次检查，显式传 1 天 TTL，按 `userId` 查询并使用 `userInfo?.CompanyId`。为配合 1 天 TTL，`GrantUser`/`RevokeUser`/`RevokeUserAll`/`CopyRolePermission`/`GrantRole`/`RevokeRole`/`RevokeRoleAll` 写后清理对应 `P.<sys>.<userId>`、`Permission:<sys>:User|Role:` 缓存，`BaseUserRoleManager.RemoveCache` 一并清理 `P.<sys>.*` 与 `Array<sys>*RoleIds`。
  - `BasePermissionManager.IsAuthorizedByCache`：缓存键只用了 `systemCode:permissionCode`，计算出的 `hashId` 未使用 → 不同用户共用同一授权缓存键（先查用户的结果污染其他用户）；同时调用 `IsAuthorized(systemCode, userId, permissionCode)` 与形参顺序 `(permissionCode, userId, systemCode)` 相反。现键并入 userId，并按正确顺序传参。
  - `BasePermissionManager.GetPermissionIdsByCache(systemCode, roleIds)`：`roleId` 变量声明后从未赋值，缓存键恒为 `Permission:<systemCode>:Role:` → 任意角色组合共用一份权限集，且 `ResetPermissionByCache` 按具体角色键删除时删不到；现对角色编号去重排序后并入键，`permissionIds` 为空跳过。
  - `MemoryUtil`：① `GetAllKeys`/`SearchByRegex`/`RemoveByRegex` 每次调用重新反射查找 `_stringEntries`/`_nonStringEntries`，并把两个字典合并复制进临时 `Dictionary`；现首次解析后缓存反射成员，直接遍历内部条目集合不再复制。② net462 分支 `Get(null)`/`Remove(null)` 抛 `ArgumentNullException`，而 netstandard/net5+ 返回 `null`/`false`；现统一空键返回 `null`/`false`。
  - `BaseOrganizationManager`：① `GetCacheByKey` 调用 `CacheUtil.Get` 后丢弃返回值，恒返回 `null`；② `SetCache` 向 `OBC:<Code>`/`OBN:<Name>` 写入 `string` 主键，而读取方 `GetEntityByCodeByCache`/`GetEntityByNameByCache` 期望 `BaseOrganizationEntity`（命中即抛 `InvalidCastException` 被吞，随后每次回查数据库并写异常日志）；现统一写实体；③ `RemoveCache` 补调 `base.RemoveCache()` 清理按公司缓存的表数据。
  - `BaseModuleManager`/`BaseRoleManager`/`BaseParameterManager`/`BaseUserRoleManager` 的 `RemoveCache()` override 均未调用基类，`GetDataTable` 按公司缓存的 `Dt.<表名>.<companyId>.<0|1>` 在写操作后不失效；且 `BaseModuleManager` 从未清理实际模块列表键 `List.<sys>.<模块表名>` 与模块树键 `Dt.<模块表名>Tree.<isMenu>`，`BaseRoleManager` 清理的是不存在的 `List.Base.Role` / `List.<BaseSystemInfo.SystemCode>.Role`（实际为 `List.<sys>.<角色表名>`），这些缓存 TTL 为 1 天会导致写后长时间读旧数据；现补齐基类清理并按实际键/前缀清理（`BaseParameterManager` 另清 `Parameter:<表名>:` 前缀）。
  - `BaseUserContactManager.GetEntityByCache`：调用方、`SetCache` 与缓存键 `UserContact:<UserId>` 均按 UserId，唯独未命中时按主键 `GetEntity(id)` 查询（`Id != UserId` 时取错/取空）；改为 `GetEntityByUserId(id)`。`BaseUserLogonManager.GetEntityByCache`：未命中回调 `GetCacheByKey(key)` 又读同一个缓存键，永远返回 `null`、缓存永不被回源填充；改为按 `GetEntityByUserId(id)` 查库。
  - `BasePage.ClearPermissionCache`：原先用 `GetIds()` 扫全表用户再逐个删旧键 `M<userId>`/`P<userId>`，而现行权限缓存键已改为 `P.<systemCode>.<userId>`、`Permission:<systemCode>:...`，旧键不存在 → 全表扫描白做且真实缓存未清；改为按前缀正则清理。
  - 缓存热路径清理：`BaseUserManager.SetCache` 每次写用户缓存都 `Console.WriteLine`；`CachePreheatingSpelling` 三段死循环对每个前缀 `Substring`+`ToLowerInvariant` 分配字符串（对应 Redis 写入全部被注释，对缓存无任何效果）并 `Console.WriteLine`；`BaseOrganizationManager.CachePreheatingSpelling04` 同有 `Console.WriteLine`；`RedisUtil.RemoveByRegex` 对每个 key 重新调用带超时的静态 `Regex.IsMatch`，改为循环外编译一次。
  - 新增 `Round21FixTests`（11 例，net8.0 / net48 双端验证）。注：`BaseSystemInfo.MemoryCacheMillisecond`/`RedisCacheMillisecond` 默认值仍为 1（未改默认语义），部分未显式传 `cacheTime` 的 `CacheUtil.Cache/Set` 调用仍走该默认值，建议应用启动时统一配置并在业务调用显式传 TTL。

## [1.2.2026.918] - 2026-09-18

### Added
- New features.
- **多语言（输出消息本地化）**：新增 `Msg` 消息层（`src/DotNet.Util/Message/Msg.cs`）与内嵌语言包
  `MsgPack.zh-CN.cs` / `MsgPack.en.cs`，**默认中文（zh-CN）**，内置第一语言包**英文（en）**，共 400 条词条。
  - **强类型调用层（`src/DotNet.Util/Message/Msg.Typed.cs`）**：为全部 400 条词条生成 `Msg.<分组>.<成员>` 入口
    （21 个分组、342 个属性 + 58 个含 `{n}` 占位符的方法），与语言包键**一一对应、零遗漏**。
    推荐写法 `Msg.Common.UnknownError`、`Msg.Common.ParameterRequired("用户名")`、`Msg.Enum.Status.Ok`；
    字符串键 `Msg.Get` / `Msg.Format` 保留用于键在编译期未知或需显式指定语言的场景。
  - 支持 `Msg.Get` / `Msg.GetOrDefault` / `Msg.GetEnumDescription` / `Msg.Format`（占位符）/
    `Msg.Register`（代码注册）/ `Msg.LoadJsonOverride(culture, path)`（外部 JSON 覆盖）/ `Msg.GetKeys` / `Msg.Clear`。
  - 回退链 `en-US → en → zh-CN → 键名本身`，任何情况不抛异常；`GetOrDefault` 可指定默认值。
  - 覆盖：异常消息、业务状态消息、日志、控制台输出、`AppMessage` 消息（248 条，键已语义化）、
    `AppMessage.Service`（33 键）、枚举描述（70 条）。
  - 新增 `Localization.md` 使用文档，README（根 + 主包，中英）增加多语言说明。
  - **键命名语义化**：原 248 个 `Msg####` 编号键（`Msg0001` / `Msg9999` / `Msgs965` 等）全部按中文语义
    重命名为 12 个业务前缀（`Common` / `Logon` / `Validation` / `Confirm` / `Result` / `Ip` / `System` /
    `Org` / `Workflow` / `Sequence` / `Sign` / `File`），其中 6 个与已有语义键同值的编号键合并删除
    （406 → 400）。完整映射见 `Msg-Key-Rename-Map.md`。字段名 `AppMessage.Msg####` 与字段数（248）不变。
  - ⚠️ **已知冲突（待后续大版本修复）**：`DotNet.Web.UI.BasePage` 包内另有同名类型 `DotNet.Util.Msg`
    （WebForm 的 JS 弹窗辅助类），与多语言层不同类型；两包同时引用时 `Msg` 会二义
    （`DotNet.Web.UI.BasePage/MessageBox.cs` 产生 `CS0436` 警告），需用命名空间别名区分。

### Changed
- Changes in existing functionality.
- **`AppMessage.Msg####` / `AppMessage.Service.*` 静态字段保留不动**（保持二进制兼容），
  字段值仍为中文默认值；多语言场景请改用 `Msg.Get("<语义键>")`（字段名不再等于语言包键）。
- **`EnumUtil.ToDescription` / `GetEnumDescriptions` 改为本地化读取**：先取 `[EnumDescription]` 特性文本作默认值，
  再查语言包键 `Enum.<类型>.<成员>`；未登记词条回退特性原文。`Status.cs` / `AuditStatus.cs` 定义文件零改动。
- 异常/状态/日志/控制台消息调用点改为走 `Msg` 层（共 190 余处），对外行为在默认语言下不变。
- **依赖升级：`NewLife.Core` 11.18.2026.801 → 11.19.2026.901**（MIT，声明支持 .NET Framework 4.5 ~ .NET 10）。
  - 验证：`DotNet.Util` 10 个 TFM（net46/47/48、net6.0~net10.0、netstandard2.0/2.1）逐档构建 **0 错误**；
    其余 13 个项目同档构建 **0 错误**；net8.0 全量回归 **1225 全绿**、Db 集成 **288 全绿**、net48 集成 **105 通过 + 1 跳过**。
  - ⚠️ 该版本**未修复** net48 测试宿主下 `object.ToDecimal()` / `object.ToDouble()` 导致的宿主崩溃
    （见 Fixed 之后说明与 `Db-Test-Coverage-Plan.md` 缺陷 2）。

### Deprecated
- Soon-to-be removed features.

### Removed
- Deprecated features removed in this release.

### Fixed
- Bug fixes.
- **修复 `DbUtil.LockNoWait` 静默吞异常、恒返回 0**：`DbHelper.Fill` 内部捕获异常后会把
  它自己的局部变量置 `null` 并返回（`DbHelper.Method.cs`），而 `LockNoWait` 丢弃了 `Fill` 的返回值、
  继续使用自己 `new` 出来的空表，导致异常被吞掉、`catch` 分支的 `-1` 永远不可达。
  现改为接收 `Fill` 返回值，`null` 即视为执行失败并返回 `-1`（Oracle 锁冲突场景语义正确）。
  修复后 SQL Server（不支持 `FOR UPDATE NOWAIT`）上由"恒返回 0"变为"返回 -1"。

### Security
- Vulnerability fixes.

---

## [Unreleased]

### Added
- 

### Changed
- 

### Deprecated
- 

### Removed
- 

### Fixed
- 

### Security
- 

Release guidelines
- Update the `Unreleased` section during development with categorized entries.
- When preparing a release, move entries from `Unreleased` to a new version section and set the release date.
- Use semantic versioning: MAJOR.MINOR.PATCH.
- Reference PR numbers and contributors where appropriate, e.g., `(#123) �� @contributor`.

Automation (optional)
- Consider adding a release workflow on CI to validate build and tests before publishing a release and updating the changelog.

