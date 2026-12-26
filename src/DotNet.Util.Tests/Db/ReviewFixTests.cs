using System;
using System.Data;
using System.Data.Common;
using DotNet.Business;
using DotNet.Util;
using DotNet.Util.Tests.Db;
using Xunit;

namespace DotNet.Util.Tests.Db
{
    [Collection(CompatibilitySwitchTestCollection.Name)]
    public class ReviewFixTests
    {
        [Theory]
        [InlineData("UserSelectList", "UserSelectList")]
        [InlineData("dbo.UserSelectList", "dbo.UserSelectList")]
        [InlineData("SelectLog", "SelectLog")]
        [InlineData("select_orders", "select_orders")]
        [InlineData("[UserSelect]", "[UserSelect]")]
        [InlineData("sys.objects", "sys.objects")]
        [InlineData("(SELECT Id FROM Users)", "(SELECT Id FROM Users)")]
        [InlineData("(SELECT Id FROM Users) T", "(SELECT Id FROM Users) T")]
        [InlineData("SELECT * FROM UserSelectList", "(SELECT * FROM UserSelectList)")]
        [InlineData("  select Id from Users", "(  select Id from Users)")]
        [InlineData("SELECT(Id) FROM Users", "(SELECT(Id) FROM Users)")]
        [InlineData("WITH Cte AS (SELECT 1 AS Id) SELECT Id FROM Cte", "(WITH Cte AS (SELECT 1 AS Id) SELECT Id FROM Cte)")]
        public void ToTableName_OnlyWrapsRealSelectStatements_NotTableNamesContainingSelect(string input, string expected)
        {
            Assert.Equal(expected, input.ToTableName());
        }

        [Fact]
        public void ToTableName_NullOrEmpty_ReturnsUnchanged()
        {
            Assert.Null(((string)null).ToTableName());
            Assert.Equal(string.Empty, string.Empty.ToTableName());
        }

        [Fact]
        public void Fill_Failure_LeavesCallerTableUnchanged()
        {
            var helper = new ThrowingFillHelper();
            var table = new DataTable();
            table.Columns.Add("Id", typeof(int));
            table.Rows.Add(1);

            var result = helper.Fill(table, "select 1");

            Assert.Null(result);
            Assert.Equal(1, table.Rows.Count);
            Assert.Equal(1, table.Columns.Count);
            Assert.Equal(1, table.Rows[0]["Id"]);
        }

        [Fact]
        public void Fill_Success_AppendsWithoutClearingExistingRows()
        {
            var helper = new SuccessFillHelper();
            var table = new DataTable();
            table.Columns.Add("Id", typeof(int));
            table.Rows.Add(1);

            var result = helper.Fill(table, "select 1");

            Assert.Same(table, result);
            Assert.Equal(2, table.Rows.Count);
            Assert.Equal(1, table.Rows[0]["Id"]);
            Assert.Equal(2, table.Rows[1]["Id"]);
            Assert.Equal("new", table.Rows[1]["Added"].ToString());
        }

        [Fact]
        public void ExecuteReader_KeepsCommandAliveUntilReaderCloses()
        {
            var helper = new TestDbHelper();
            var connection = new TrackingConnection();
            helper.DbConnection = connection;

            var reader = helper.ExecuteReader("select 1");

            Assert.False(connection.Command.Disposed);
            Assert.True(reader.Read());
            Assert.Equal(1, reader.GetInt32(0));
            reader.Dispose();
            Assert.True(connection.Command.Disposed);
        }

        [Fact]
        public void Open_InTransaction_DoesNotReplaceConnection()
        {
            var helper = new TestDbHelper();
            var connection = helper.DbConnection;
            helper.InTransaction = true;

            Assert.Throws<InvalidOperationException>(() => helper.Open("Server=other"));
            Assert.Same(connection, helper.DbConnection);
        }

        [Fact]
        public void GetPageOffset_RejectsIntOverflow()
        {
            Assert.Equal(4999950000L, DbUtil.GetPageOffset(100000, 50000));
            Assert.Throws<ArgumentOutOfRangeException>(() => DbUtil.GetPageOffset(0, 10));
        }

        [Fact]
        public void SqlServerOffsetFetch_RequiresOptInAndMajorVersion11()
        {
            var previous = BaseSystemInfo.EnableSqlServerOffsetFetch;
            try
            {
                Assert.False(BaseSystemInfo.EnableSqlServerOffsetFetch);
                BaseSystemInfo.EnableSqlServerOffsetFetch = false;
                Assert.False(DbUtil.SupportsSqlServerOffsetFetch(new TestDbHelper { ServerVersion = "11.0.2100.60" }));

                BaseSystemInfo.EnableSqlServerOffsetFetch = true;
                Assert.False(DbUtil.SupportsSqlServerOffsetFetch(null));
                Assert.Equal(0, DbUtil.GetSqlServerMajorVersion(null));
                Assert.Equal(0, DbUtil.GetSqlServerMajorVersion("not-a-version"));
                Assert.Equal(10, DbUtil.GetSqlServerMajorVersion("10.50.1600.1"));
                Assert.Equal(11, DbUtil.GetSqlServerMajorVersion("11.0.2100.60"));
                Assert.False(DbUtil.SupportsSqlServerOffsetFetch(new TestDbHelper { ServerVersion = "10.0.1600.22" }));
                Assert.True(DbUtil.SupportsSqlServerOffsetFetch(new TestDbHelper { ServerVersion = "11.0.2100.60" }));
            }
            finally
            {
                BaseSystemInfo.EnableSqlServerOffsetFetch = previous;
            }
        }

        [Fact]
        public void OracleSequenceName_RejectsStatementSeparator()
        {
            var manager = new BaseSequenceManager(new TestDbHelper(), false);

            Assert.Throws<ArgumentException>(() => manager.GetOracleSequence("A;DROP"));
            Assert.Throws<ArgumentException>(() => manager.GetDb2Sequence("NEXTVAL FOR X"));
        }

        [Fact]
        public void GetDataTableByPage_SqlServer2012_TableNameOverload_EmitsAliasForSubquery()
        {
            var previous = BaseSystemInfo.EnableSqlServerOffsetFetch;
            try
            {
                BaseSystemInfo.EnableSqlServerOffsetFetch = true;
                var helper = new CapturingFillHelper { ServerVersion = "15.0.2000.5" };

                helper.GetDataTableByPage("SELECT * FROM UserInfo", "Id", 2, 10, "Id > 0", null, "Id ASC");
                Assert.Equal("SELECT Id FROM (SELECT * FROM UserInfo) T WHERE Id > 0 ORDER BY Id ASC OFFSET 10 ROWS FETCH NEXT 10 ROWS ONLY", helper.LastSql);

                helper.GetDataTableByPage("UserInfo", "Id", 2, 10, "Id > 0", null, "Id ASC");
                Assert.Equal("SELECT Id FROM UserInfo WHERE Id > 0 ORDER BY Id ASC OFFSET 10 ROWS FETCH NEXT 10 ROWS ONLY", helper.LastSql);
            }
            finally
            {
                BaseSystemInfo.EnableSqlServerOffsetFetch = previous;
            }
        }

        [Fact]
        public void ExecuteReaderByPage_SqlServer2012_TableNameOverload_EmitsAliasForSubquery()
        {
            var previous = BaseSystemInfo.EnableSqlServerOffsetFetch;
            try
            {
                BaseSystemInfo.EnableSqlServerOffsetFetch = true;
                var helper = new CapturingReaderHelper { ServerVersion = "15.0.2000.5" };

                using var reader = helper.ExecuteReaderByPage("SELECT * FROM UserInfo", "*", 2, 10, "Id > 0", (IDbDataParameter[])null, "Id ASC");
                Assert.Equal("SELECT * FROM (SELECT * FROM UserInfo) T WHERE Id > 0 ORDER BY Id ASC OFFSET 10 ROWS FETCH NEXT 10 ROWS ONLY", helper.LastSql);
            }
            finally
            {
                BaseSystemInfo.EnableSqlServerOffsetFetch = previous;
            }
        }

        [Fact]
        public void FillCallers_ReturnNullWhenFillFails_InsteadOfEmptyTable()
        {
            var helper = new NullFillHelper();

            Assert.Null(helper.GetFromProcedure("P_TEST", "Users"));
            Assert.Null(helper.GetFromProcedure("P_TEST", "Users", "1"));
            Assert.Null(helper.GetChildrensByCode("Users", "Code", "01", null));
            Assert.Null(helper.GetChildrens("Users", "Id", "1", "ParentId"));
        }

        [Fact]
        public void OracleSequenceSchemaPrefix_NotTruncatedBy30CharLimit()
        {
            var method = typeof(BaseSequenceManager).GetMethod("NormalizeOracleSequenceName", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

            // schema 11 字符 + 点 = 12 字符，序列名本身 24 字符（总长 36），旧的整串 Cut(30) 会截掉序列名末尾 6 个字符
            var qualified = "MYSCHEMA01.SEQ_ABCDEFGHIJKLMNOP1234";
            Assert.Equal(qualified, method.Invoke(null, new object[] { qualified.ToLowerInvariant() }));

            // 无 schema 前缀的长名称仍按原 Oracle 30 位上限截断
            var longBare = new string('A', 35);
            Assert.Equal(new string('A', 30), method.Invoke(null, new object[] { longBare }));
        }

        [Fact]
        public void ExecuteReader_InTransaction_UsesDefaultBehaviorAndKeepsConnectionOpen()
        {
            var connection = new BehaviorRecordingConnection();
            var helper = new TestDbHelper { DbConnection = connection };

            // 非事务：保持原有 CloseConnection 行为
            using (var r1 = helper.ExecuteReader("select 1"))
            {
                Assert.Equal(CommandBehavior.CloseConnection, connection.LastRecordedBehavior);
            }

            // 事务中：改用 Default，关闭 reader 不关闭底层连接，不影响未结束事务
            helper.BeginTransaction();
            using (var r2 = helper.ExecuteReader("select 1"))
            {
                Assert.Equal(CommandBehavior.Default, connection.LastRecordedBehavior);
            }

            Assert.Equal(ConnectionState.Open, connection.State);
            Assert.True(helper.InTransaction);
            helper.CommitTransaction();
            Assert.False(helper.InTransaction);
        }

        [Fact]
        public void GetDataTableByPage_SqlServer2012_CustomSqlOverload_EmitsDerivedTableAlias()
        {
            var previous = BaseSystemInfo.EnableSqlServerOffsetFetch;
            try
            {
                BaseSystemInfo.EnableSqlServerOffsetFetch = true;
                var helper = new CapturingFillHelper { ServerVersion = "15.0.2000.5" };

                // 第 212 行重载内部会经 ToTableName() 把 SELECT 包成无别名 (SELECT ...)
                helper.GetDataTableByPage(100, 2, 10, "SELECT * FROM UserInfo", (IDbDataParameter[])null, "Id", "ASC");
                Assert.Equal("SELECT * FROM (SELECT * FROM UserInfo) T ORDER BY Id ASC OFFSET 10 ROWS FETCH NEXT 10 ROWS ONLY", helper.LastSql);

                // 调用方直接传带括号但没写别名的 (SELECT ...)，且 condition 为空
                helper.GetDataTableByPage(100, 2, 10, "(SELECT * FROM UserInfo)", null, (IDbDataParameter[])null, "Id", "ASC");
                Assert.Equal("SELECT * FROM (SELECT * FROM UserInfo) T ORDER BY Id ASC OFFSET 10 ROWS FETCH NEXT 10 ROWS ONLY", helper.LastSql);

                // 已带别名 ) U 的子查询不再外包括号，避免 ((...) U) T 语法错误
                helper.GetDataTableByPage(100, 2, 10, "(SELECT * FROM UserInfo) U", null, (IDbDataParameter[])null, "Id", "ASC");
                Assert.Equal("SELECT * FROM (SELECT * FROM UserInfo) U ORDER BY Id ASC OFFSET 10 ROWS FETCH NEXT 10 ROWS ONLY", helper.LastSql);
            }
            finally
            {
                BaseSystemInfo.EnableSqlServerOffsetFetch = previous;
            }
        }

        [Fact]
        public void TableNameSubquery_RowNumberBranch_AlsoEmitsDerivedTableAlias()
        {
            var previous = BaseSystemInfo.EnableSqlServerOffsetFetch;
            try
            {
                BaseSystemInfo.EnableSqlServerOffsetFetch = false; // 默认 ROW_NUMBER 分支
                var dtHelper = new CapturingFillHelper { ServerVersion = "15.0.2000.5" };
                dtHelper.GetDataTableByPage("SELECT Id FROM UserInfo", "Id", 2, 10, "", (IDbDataParameter[])null, "Id ASC");
                Assert.Equal("SELECT * FROM (SELECT ROW_NUMBER() OVER(ORDER BY Id ASC) AS RowIndex, Id FROM (SELECT Id FROM UserInfo) T ) AS PageTable WHERE RowIndex <=20 AND RowIndex >10 ", dtHelper.LastSql);

                dtHelper.GetDataTableByPage("(SELECT Id FROM UserInfo)", "Id", 1, 10, "Id > 0", (IDbDataParameter[])null, "Id ASC");
                Assert.Equal("SELECT * FROM (SELECT ROW_NUMBER() OVER(ORDER BY Id ASC) AS RowIndex, Id FROM (SELECT Id FROM UserInfo) T WHERE Id > 0) AS PageTable WHERE RowIndex <=10 AND RowIndex >0 ", dtHelper.LastSql);

                var readerHelper = new CapturingReaderHelper { ServerVersion = "15.0.2000.5" };
                using var r = readerHelper.ExecuteReaderByPage("(SELECT Id FROM UserInfo)", "Id", 1, 10, "Id > 0", (IDbDataParameter[])null, "Id ASC");
                Assert.Equal("SELECT * FROM (SELECT ROW_NUMBER() OVER(ORDER BY Id ASC) AS RowIndex, Id FROM (SELECT Id FROM UserInfo) T WHERE Id > 0) AS PageTable WHERE RowIndex <=10 AND RowIndex >0 ", readerHelper.LastSql);
            }
            finally
            {
                BaseSystemInfo.EnableSqlServerOffsetFetch = previous;
            }
        }

        private static readonly System.Reflection.MethodInfo ImportDataSetMethod = typeof(DbHelper)
            .GetMethod("ImportFilledDataSet", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        [Fact]
        public void ImportFilledDataSet_AppendsRowsWithoutOverwritingExistingRows()
        {
            var target = new DataSet();
            var users = target.Tables.Add("Users");
            users.Columns.Add("Id", typeof(int));
            users.Columns.Add("Name", typeof(string));
            users.PrimaryKey = new[] { users.Columns["Id"] };
            users.Rows.Add(1, "LocalOld");
            users.Rows[0].AcceptChanges();
            users.Rows[0]["Name"] = "LocalEdited";

            // 模拟 Fill 出来的临时集：即便目标表带主键，也不能按 PK=2/1 覆盖本地未提交修改（同 PK=1 也只做追加或报约束冲突，绝不静默覆盖）
            var staging = new DataSet();
            var src = staging.Tables.Add("Users");
            src.Columns.Add("Id", typeof(int));
            src.Columns.Add("Name", typeof(string));
            src.Columns.Add("NewCol", typeof(string));
            var r1 = src.NewRow(); r1["Id"] = 2; r1["Name"] = "FromDb2"; r1["NewCol"] = "extra"; src.Rows.Add(r1);
            var r2 = src.NewRow(); r2["Id"] = 3; r2["Name"] = "FromDb3"; r2["NewCol"] = "e3"; src.Rows.Add(r2);
            src.AcceptChanges();

            ImportDataSetMethod.Invoke(null, new object[] { target, staging });

            Assert.Equal(3, users.Rows.Count);
            Assert.Equal("LocalEdited", users.Rows.Find(1)["Name"]);
            Assert.Equal(DataRowState.Modified, users.Rows.Find(1).RowState);
            var appended = users.Rows.Find(2);
            Assert.NotNull(appended);
            Assert.Equal("FromDb2", appended["Name"]);
            Assert.Equal("extra", appended["NewCol"]);
            Assert.Equal(DataRowState.Unchanged, appended.RowState);
        }

        [Fact]
        public void ImportFilledRows_PrimaryKeyCollision_RollsBackPartialImport()
        {
            var method = typeof(DbHelper).GetMethod("ImportFilledRows", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var target = new DataTable("Users");
            target.Columns.Add("Id", typeof(int));
            target.Columns.Add("Name", typeof(string));
            target.PrimaryKey = new[] { target.Columns["Id"] };
            target.Rows.Add(1, "original");
            target.Rows[0].AcceptChanges();

            var staging = target.Clone();
            staging.Rows.Add(2, "first-row-ok");
            staging.Rows.Add(1, "conflicts-with-existing-pk");

            var ex = Assert.Throws<System.Reflection.TargetInvocationException>(() =>
                method.Invoke(null, new object[] { target, staging }));

            Assert.IsType<ConstraintException>(ex.InnerException);
            Assert.Single(target.Rows);
            Assert.Equal("1", target.Rows[0]["Id"].ToString());
            Assert.Equal("original", target.Rows[0]["Name"]);
        }

        private static readonly System.Reflection.MethodInfo ImportFilledRowsMethod = typeof(DbHelper)
            .GetMethod("ImportFilledRows", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        [Fact]
        public void ImportFilledRows_ExpressionColumn_SkippedAndComputedByTarget()
        {
            var target = new DataTable("Orders");
            target.Columns.Add("Id", typeof(int));
            target.Columns.Add("Price", typeof(int));
            target.Columns.Add("Qty", typeof(int));
            target.Columns.Add("Total", typeof(int), "Price * Qty");

            var staging = target.Clone();
            var row = staging.NewRow();
            row["Id"] = 1;
            row["Price"] = 10;
            row["Qty"] = 3;
            staging.Rows.Add(row);
            staging.AcceptChanges();

            ImportFilledRowsMethod.Invoke(null, new object[] { target, staging });

            Assert.Single(target.Rows);
            Assert.Equal(30, target.Rows[0]["Total"]);
            Assert.Equal(DataRowState.Unchanged, target.Rows[0].RowState);
        }

        [Fact]
        public void ImportFilledRows_CaseInsensitiveColumnNames_MapsToExistingTargetColumn()
        {
            var target = new DataTable("Users");
            target.Columns.Add("Id", typeof(int));
            target.Columns.Add("Name", typeof(string));

            var staging = new DataTable("Users");
            staging.Columns.Add("id", typeof(int));
            staging.Columns.Add("NAME", typeof(string));
            staging.Rows.Add(7, "FromDb");
            staging.AcceptChanges();

            ImportFilledRowsMethod.Invoke(null, new object[] { target, staging });

            Assert.Equal(2, target.Columns.Count);
            Assert.Single(target.Rows);
            Assert.Equal(7, target.Rows[0]["Id"]);
            Assert.Equal("FromDb", target.Rows[0]["Name"]);
            Assert.Equal(DataRowState.Unchanged, target.Rows[0].RowState);
        }

        [Fact]
        public void ImportFilledRows_ConstraintFailure_RollsBackAddedColumnsAndRows()
        {
            var target = new DataTable("Users");
            target.Columns.Add("Id", typeof(int));
            target.Columns.Add("Code", typeof(string));
            target.PrimaryKey = new[] { target.Columns["Id"] };
            target.Constraints.Add(new UniqueConstraint("UQ_Code", target.Columns["Code"]));

            var staging = new DataTable("Users");
            staging.Columns.Add("Id", typeof(int));
            staging.Columns.Add("Code", typeof(string));
            staging.Columns.Add("Extra", typeof(string));
            staging.Rows.Add(1, "A", "e1");
            staging.Rows.Add(2, "A", "e2");
            staging.AcceptChanges();

            var ex = Assert.Throws<System.Reflection.TargetInvocationException>(() =>
                ImportFilledRowsMethod.Invoke(null, new object[] { target, staging }));

            Assert.IsType<ConstraintException>(ex.InnerException);
            Assert.Empty(target.Rows);
            Assert.Equal(2, target.Columns.Count);
        }

        [Fact]
        public void ExecuteReader_ReturnsDbDataReader_AndSupportsRepeatedCloseDispose()
        {
            var helper = new TestDbHelper();
            var connection = new TrackingConnection();
            helper.DbConnection = connection;

            var reader = helper.ExecuteReader("select 1");
            var dbReader = Assert.IsAssignableFrom<DbDataReader>(reader);
            Assert.Same(reader, dbReader);

            Assert.True(reader.Read());
            Assert.Equal(1, reader.GetInt32(0));
            dbReader.Dispose();
            reader.Close();
            dbReader.Dispose();

            Assert.True(reader.IsClosed);
            Assert.True(connection.Command.Disposed);
        }

        [Fact]
        public void CloseHelper_WithOpenReader_DoesNotDisposeActiveReaderCommand()
        {
            var connection = new TrackingConnection();
            var helper = new TestDbHelper { DbConnection = connection };

            var reader = helper.ExecuteReader("select 1");
            var activeCommand = connection.Command;
            Assert.False(activeCommand.Disposed);

            // 外部在 reader 未关闭时调用 Close/Dispose，不能提前释放归 reader 所有的命令
            helper.Close();
            Assert.False(activeCommand.Disposed);

            // 归还 reader 时才释放命令，且重复关闭幂等
            reader.Dispose();
            Assert.True(activeCommand.Disposed);
            reader.Close();
        }

        [Fact]
        public void ExecuteReader_WhenCommandThrows_ClearsDisposedDbCommandReference()
        {
            var connection = new ThrowingTrackingConnection();
            var helper = new TestDbHelper { DbConnection = connection };
            var dbCommandProperty = typeof(DbHelper).GetProperty("DbCommand", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.NotNull(dbCommandProperty);

            Assert.Throws<InvalidOperationException>(() => helper.ExecuteReader("select invalid"));

            Assert.NotNull(connection.Command);
            Assert.True(connection.Command.Disposed);
            Assert.Null(dbCommandProperty.GetValue(helper));

            // 后续 Close/Dispose 干净无残留引用
            helper.Close();
            Assert.Null(dbCommandProperty.GetValue(helper));
        }

        [Fact]
        public void SequenceIdentifier_AllowsSchemaPrefix_RejectsBadSegments()
        {
            var scalarHelper = new RecordingScalarHelper();
            var manager = new BaseSequenceManager(scalarHelper, false);

            Assert.Equal("42", manager.GetDb2Sequence("MYSCHEMA.SEQ1"));
            Assert.Equal("SELECT NEXTVAL FOR MYSCHEMA.SEQ1 FROM sysibm.sysdummy1", scalarHelper.LastSql);

            Assert.Throws<ArgumentException>(() => manager.GetDb2Sequence("A..B"));
            Assert.Throws<ArgumentException>(() => manager.GetDb2Sequence(".SEQ"));
            Assert.Throws<ArgumentException>(() => manager.GetDb2Sequence("SEQ."));
            Assert.Throws<ArgumentException>(() => manager.GetDb2Sequence("A.B.C"));
            Assert.Throws<ArgumentException>(() => manager.GetDb2Sequence("A-B"));
        }

        private sealed class CapturingReaderHelper : TestDbHelper
        {
            public string LastSql { get; private set; }

            public override IDataReader ExecuteReader(string commandText, int commandTimeout = 30)
            {
                LastSql = commandText;
                return new DataTable().CreateDataReader();
            }

            public override IDataReader ExecuteReader(string commandText, IDbDataParameter[] dbParameters, int commandTimeout = 30)
            {
                LastSql = commandText;
                return new DataTable().CreateDataReader();
            }
        }

        private sealed class NullFillHelper : TestDbHelper
        {
            public override DataTable Fill(DataTable dt, string commandText, IDbDataParameter[] dbParameters, CommandType commandType, int commandTimeout = 30) => null;

            public override IDbDataParameter[] MakeParameters(string[] targetFileds, object[] targetValues) => Array.Empty<IDbDataParameter>();
        }

        private sealed class BehaviorRecordingConnection : FakeDbConnection
        {
            public CommandBehavior LastRecordedBehavior { get; set; }

            protected override DbCommand CreateDbCommand() => new BehaviorRecordingCommand(this, this);

            protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => new StubDbTransaction(this);
        }

        private sealed class BehaviorRecordingCommand : FakeDbCommand
        {
            private readonly BehaviorRecordingConnection _owner;

            public BehaviorRecordingCommand(DbConnection connection, BehaviorRecordingConnection owner) : base(connection)
            {
                _owner = owner;
            }

            protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
            {
                _owner.LastRecordedBehavior = behavior;
                return new DataTable().CreateDataReader();
            }
        }

        private sealed class StubDbTransaction : DbTransaction
        {
            private readonly DbConnection _connection;

            public StubDbTransaction(DbConnection connection)
            {
                _connection = connection;
            }

            public override IsolationLevel IsolationLevel => IsolationLevel.ReadCommitted;

            protected override DbConnection DbConnection => _connection;

            public override void Commit()
            {
            }

            public override void Rollback()
            {
            }

            protected override void Dispose(bool disposing)
            {
            }
        }

        private sealed class CapturingFillHelper : TestDbHelper
        {
            public string LastSql { get; private set; }

            public override DataTable Fill(string commandText, int commandTimeout = 30)
            {
                LastSql = commandText;
                return new DataTable();
            }

            public override DataTable Fill(string commandText, IDbDataParameter[] dbParameters, int commandTimeout = 30)
            {
                LastSql = commandText;
                return new DataTable();
            }
        }

        private sealed class RecordingScalarHelper : TestDbHelper
        {
            public string LastSql { get; private set; }

            public override object ExecuteScalar(string commandText, int commandTimeout = 30)
            {
                LastSql = commandText;
                return "42";
            }
        }

        private sealed class ThrowingFillHelper : TestDbHelper
        {
            public override DbProviderFactory GetInstance() => ThrowingFillFactory.Instance;
        }

        private sealed class SuccessFillHelper : TestDbHelper
        {
            public override DbProviderFactory GetInstance() => SuccessFillFactory.Instance;
        }

        private sealed class ThrowingFillFactory : DbProviderFactory
        {
            public static ThrowingFillFactory Instance { get; } = new ThrowingFillFactory();

            public override DbConnection CreateConnection() => new FakeDbConnection();

            public override DbCommand CreateCommand() => new FakeDbCommand();

            public override DbDataAdapter CreateDataAdapter() => new ThrowingAdapter();

            public override DbParameter CreateParameter() => new FakeDbParameter();
        }

        private sealed class SuccessFillFactory : DbProviderFactory
        {
            public static SuccessFillFactory Instance { get; } = new SuccessFillFactory();

            public override DbConnection CreateConnection() => new FakeDbConnection();

            public override DbCommand CreateCommand() => new FakeDbCommand();

            public override DbDataAdapter CreateDataAdapter() => new SuccessAdapter();

            public override DbParameter CreateParameter() => new FakeDbParameter();
        }

        private sealed class ThrowingAdapter : DbDataAdapter
        {
            protected override int Fill(DataTable[] dataTables, int startRecord, int maxRecords, IDbCommand command, CommandBehavior behavior)
            {
                var dataTable = dataTables[0];
                dataTable.Columns.Add("Injected", typeof(string));
                dataTable.Rows.Add("bad");
                throw new InvalidOperationException("fill failed");
            }
        }

        private sealed class SuccessAdapter : DbDataAdapter
        {
            protected override int Fill(DataTable[] dataTables, int startRecord, int maxRecords, IDbCommand command, CommandBehavior behavior)
            {
                var dataTable = dataTables[0];
                if (!dataTable.Columns.Contains("Added"))
                {
                    dataTable.Columns.Add("Added", typeof(string));
                }

                var row = dataTable.NewRow();
                row["Id"] = 2;
                row["Added"] = "new";
                dataTable.Rows.Add(row);
                return 1;
            }
        }

        private sealed class TrackingConnection : FakeDbConnection
        {
            public TrackingCommand Command { get; private set; }

            protected override DbCommand CreateDbCommand()
            {
                Command = new TrackingCommand(this);
                return Command;
            }
        }

        private class TrackingCommand : FakeDbCommand
        {
            public TrackingCommand(DbConnection connection) : base(connection)
            {
            }

            public bool Disposed { get; private set; }

            protected override void Dispose(bool disposing)
            {
                Disposed = true;
                base.Dispose(disposing);
            }
        }

        private sealed class ThrowingTrackingConnection : FakeDbConnection
        {
            public TrackingCommand Command { get; private set; }

            protected override DbCommand CreateDbCommand()
            {
                Command = new ThrowingTrackingCommand(this);
                return Command;
            }
        }

        private sealed class ThrowingTrackingCommand : TrackingCommand
        {
            public ThrowingTrackingCommand(DbConnection connection) : base(connection)
            {
            }

            protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
                => throw new InvalidOperationException("Simulated ExecuteReader failure");
        }
    }
}
