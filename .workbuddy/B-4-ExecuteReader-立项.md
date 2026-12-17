# B-4 立项：`DbHelper.ExecuteReader` 返回已释放 command 的 reader

> 状态：**已立项，未动工**。本文件是独立工作项的方案与验收标准，不属于已完成批次。
> 立项时间：2026-12-16。用户决定「B4 单独开项目」，故从本轮性能/Bug 修复批次中拆出。

---

## 1. 问题描述

`src/DotNet.Util.Db/DbHelper.Method.cs:71-166`

```csharp
public virtual IDataReader ExecuteReader(string commandText, IDbDataParameter[] dbParameters,
    CommandType commandType, int commandTimeout = 30)
{
    ...
    using (DbCommand = DbConnection.CreateCommand())   // :92  —— using 块开始
    {
        try
        {
            ...
            dbDataReader = DbCommand.ExecuteReader(CommandBehavior.CloseConnection);   // :138
        }
        catch (Exception e) { LogUtil.WriteException(...); throw; }
        finally
        {
            DbCommand?.Parameters.Clear();             // :153  —— 在 reader 已创建后清空参数
        }
        ...  // 慢查询日志
    }                                                   // :163  —— using 块结束，DbCommand.Dispose()

    return dbDataReader;                                // :165  —— 返回的 reader 依赖一个已 Dispose 的 command
}
```

三个叠加问题：

1. **command 在 reader 消费之前就被 Dispose**（`:163` 的 using 块结束）。
2. **`finally` 里 `Parameters.Clear()`**（`:153`）在 `ExecuteReader` 成功之后执行，等于在 reader 已经在服务端执行时清空参数集合。
3. **连接归属完全交给调用方**：`CommandBehavior.CloseConnection` 意味着只有调用方显式 `reader.Close()` / `Dispose()` 才会归还连接；`ExecuteReader` 自身不做任何兜底。

目前之所以没炸，靠的是三件事叠在一起：

- `CommandBehavior.CloseConnection` 让 reader 自己持有连接；
- 各 ADO.NET provider 对「command 已 Dispose、reader 仍存活」有一定容忍度（reader 内部持有 command 引用）；
- 仓内 52 个调用点都在 `using` 里消费 reader 并及时关闭。

**这是隐患而非当前故障**：任何一次 provider 升级、任何一个新的 provider、或任何一处忘记 `using` 的调用点，都会把它变成真实故障。

---

## 2. 证据

| 项 | 事实 |
|---|---|
| 缺陷位置 | `DbHelper.Method.cs:92`（using 起点）→ `:138`（ExecuteReader）→ `:153`（finally 清参数）→ `:163`（using 终点）→ `:165`（return） |
| 是否有 provider 覆写 | **无**。`MySqlHelper` / `OracleHelper` / `PostgreSqlHelper` / `SqLiteHelper` / `OleDbHelper` 只覆写 `GetInstance` / `CurrentDbType` / `GetDbNow` / `MakeParameter(s)` / `GetParameter` / `PlusSign` / `SqlSafe`。生命周期逻辑 100% 集中在 `DbHelper` 一处 |
| 公开接口 | `IDbHelper.cs:206 / :215 / :225` 三个 `ExecuteReader` 重载 |
| 仓内调用点 | **52 处**，分布在 15 个文件（`BaseManager.GetExecuteReader.cs`、`BaseManager.GetList.cs`、`DbUtil.ExecuteReader.cs`、`DbUtil.ExecuteReaderByPage.cs`、`DbUtil.GetProperties.cs`、`DbUtil.Method.cs`，以及 7 个 Business Manager） |
| 是否已实测复现 | **否**。本地无 SQL Server / Oracle / MySQL 实例，未能构造真实故障；结论来自代码结构与 provider 行为推断 |

---

## 3. 候选方案

### 方案 A：把 command 的生命周期绑到 reader 上（推荐）

新增一个 `IDataReader` 包装器，在 `Close()` / `Dispose()` 时先关 reader、再 Dispose command。

```csharp
// 新增文件 src/DotNet.Util.Db/DbHelper.OwnedDataReader.cs
internal sealed class OwnedDataReader : IDataReader
{
    private IDataReader _inner;
    private IDbCommand _command;

    public OwnedDataReader(IDataReader inner, IDbCommand command) { _inner = inner; _command = command; }

    public void Close()
    {
        _inner?.Close();
        _command?.Dispose();     // reader 关掉之后再释放 command
        _command = null;
    }

    public void Dispose() { Close(); GC.SuppressFinalize(this); }

    // 其余 IDataReader 成员全部转发给 _inner
}
```

`ExecuteReader` 改为：

```csharp
var command = DbConnection.CreateCommand();
try
{
    ... // 填 CommandText / Parameters / Transaction
    var reader = command.ExecuteReader(CommandBehavior.CloseConnection);
    return new OwnedDataReader(reader, command);   // command 的所有权交给包装器
}
catch
{
    command.Dispose();
    throw;
}
// 注意：不再有 using，不再有 finally 里的 Parameters.Clear()
```

**优点**

- 语义正确：command 与 reader 同生共死。
- **对调用方零破坏**：包装器实现 `IDataReader`，52 个调用点一行都不用改。
- `IDbHelper` 接口签名不变，`DbUtil` 的 5 个扩展方法与 2 个静态方法不用动。
- 不需要动 5 个 provider 包（它们没有覆写 `ExecuteReader`）。

**代价**

- 新增一个转发包装器（约 30 个 `IDataReader` 成员），每个 reader 多一层间接调用。
- 包装器必须正确转发**全部** `IDataReader` 成员，包括 `GetSchemaTable()`、`NextResult()`、`Read()`、索引器、`IsDBNull`、`GetValues`、所有 `GetXxx`。
- 需要处理「调用方拿到的是 `DbDataReader` 而非 `IDataReader`」的 downcast 场景 —— 仓内 `DbUtil.GetProperties.cs` 等处若做了 `(DbDataReader)` 强转，包装器会破坏它。**必须先 grep 确认没有 downcast。**
- `MustCloseConnection` / 慢查询日志的时机要重新安排（当前慢查询日志在 using 块内、reader 返回之前）。

### 方案 B：干脆不 Dispose command，交给 `Dispose()` 兜底

把 `using` 去掉，command 存进 `DbCommand` 实例字段，由 `DbHelper.Dispose()`（`DbHelper.cs:405-412`）统一释放。

**优点**：改动最小（删掉 `using` 与 `finally` 里的 `Parameters.Clear()`）。

**缺点**

- command 会一直活到 `DbHelper` 被 Dispose —— 单个 `DbHelper` 实例若执行多次查询，会**累积多个未释放的 command**（因为每次 `DbConnection.CreateCommand()` 都覆盖 `DbCommand` 字段，前一个 command 就泄漏了）。
- 与 B-9（实例非线程安全）叠加风险更高。
- **不推荐**。

### 方案 C：只在文档里写清契约，不改代码

在 `ExecuteReader` 上补 XML 注释，说明「返回的 reader 必须在 using 中消费并关闭，否则连接不归还；不要在 reader 存活期间 Dispose helper」。

**优点**：零风险。
**缺点**：不解决根因，只是把隐患写下来。

---

## 4. 推荐

**方案 A + 方案 C 的注释部分**。

理由：方案 A 是唯一能在不破坏 52 个调用点的前提下真正修掉根因的做法；注释无论选哪个方案都该补。

**开工前必须先确认的 3 件事**（任一不成立就要改方案）：

1. ~~`grep -rn "(DbDataReader)" src/`~~ —— **已确认：无 downcast**。生产代码（排除 `DotNet.Util.Tests` / `DotNet.Util.Db.Tests`）里没有任何把返回值强转成 `DbDataReader` 的地方，包装器方案成立。
2. 确认没有调用点依赖 `ExecuteReader` 返回值是 `DbCommand` 的直接产物（例如通过反射取内部 command）。**待开工时确认。**
3. 确认 `MustCloseConnection` 在 `ExecuteReader` 路径上的语义不被改变（当前 `:76` 置 false，`:116` 事务中再置 false）。**待开工时确认。**

---

## 5. 改动清单（预估）

| 文件 | 改动 |
|---|---|
| `src/DotNet.Util.Db/DbHelper.OwnedDataReader.cs` | **新增**，约 120 行（含 30 个转发成员） |
| `src/DotNet.Util.Db/DbHelper.Method.cs:71-166` | 去掉 `using` / `finally` 的 `Parameters.Clear()`；改为 try/catch + 包装器返回 |
| `src/DotNet.Util.Db/DbHelper.Method.cs:34-59` | 两个简化重载同步检查（它们委托给主重载，可能不用改） |
| `src/DotNet.Util.Db/DbHelper.cs` | 类注释补「reader 必须在 using 中消费」契约 |
| `src/DotNet.Util.Db/IDbHelper.cs:206/215/225` | 三个重载补 XML 契约注释，**签名不变** |

**不改**：5 个 provider 包、`DbUtil.*` 全部扩展方法、52 个调用点、`DotNet.Business` 全部 Manager。

---

## 6. 验收标准

1. **全 13 工程 × 8 TFM 构建 0 错误**。
2. **单元测试**：`dotnet test src/DotNet.Util.Tests -f net8.0` 与改动前结果一致（当前基线：1223 通过 / 113 失败 / 1 跳过，113 个失败全部是需要 `DUP_TEST_SQLSERVER` / Redis 环境变量的集成测试）。
3. **新增单测**（不依赖真实数据库，用 `FakeDbProvider`）：
   - `ExecuteReader` 返回的 reader 实现 `IDataReader`；
   - `reader.Close()` 之后 command 被 Dispose（用 `FakeDbCommand` 记录 Dispose 次数）；
   - `reader.Dispose()` 与 `Close()` 等价；
   - `ExecuteReader` 抛异常时 command 被 Dispose 且不泄漏；
   - `using (var reader = dbHelper.ExecuteReader(...))` 正常消费完整结果集。
4. **集成测试**（需要 `DUP_TEST_SQLSERVER`）：至少在 SQL Server 上跑通 `DbUtilMethodIntegrationTests` 与 `DbUtilQueryIntegrationTests` 全部用例。
5. **provider 冒烟**：MySQL / Oracle / PostgreSQL / SQLite / OleDb 各跑一次真实 `ExecuteReader` + 完整消费 + `using` 退出，确认连接归还到池（连接计数不增长）。
6. **无 downcast 破坏**：`grep` 确认的结果与验收清单一致。

---

## 7. 风险与回滚

| 风险 | 概率 | 缓解 |
|---|---|---|
| 包装器破坏 `DbDataReader` downcast | 中 | 开工前 grep 确认；若有，改用方案 C 或给包装器加显式转换 |
| 转发成员漏一个导致运行时 `NotImplementedException` | 中 | 单元测试覆盖全部 `IDataReader` 成员；用编译器强制（`sealed class : IDataReader` 不实现全成员直接编译失败） |
| 慢查询日志时机变化影响现有日志格式 | 低 | 保留原有日志调用顺序，改完对照日志输出 |
| 连接归还时机变化导致连接池行为差异 | 低 | 集成测试 + provider 冒烟覆盖 |
| provider 内部对「command 未 Dispose」有隐式依赖 | 低 | 方案 A 下 command 仍然会被 Dispose，只是时机推后到 reader 关闭 |

**回滚**：改动集中在 1 个新文件 + 1 个方法，`git checkout -- src/DotNet.Util.Db/DbHelper.Method.cs && rm src/DotNet.Util.Db/DbHelper.OwnedDataReader.cs` 即可完全回退。

---

## 8. 与其他工作项的关系

- **不依赖**本轮已完成的 10 批改动（26 → 28 个文件）。可以独立开工。
- **与 B-9 相关但不同**：B-9 是「DbHelper 实例非线程安全」，已在第 10 批用注释约束；B-4 是「command/reader 生命周期错配」。两者不要混在一个 PR 里。
- **与 B-7 相关但不同**：B-7 是 `Open()` 不检查 `InTransaction`，第 10 批已补注释。
