using System;
using System.Data;
using System.Data.Common;
using DotNet.Business;
using DotNet.Util;
using DotNet.Util.Tests.Db;
using Xunit;

namespace DotNet.Util.Tests.Db
{
    public class ReviewFixTests
    {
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
        public void SqlServerOffsetFetch_RequiresMajorVersion11()
        {
            Assert.False(DbUtil.SupportsSqlServerOffsetFetch(null));
            Assert.Equal(0, DbUtil.GetSqlServerMajorVersion(null));
            Assert.Equal(0, DbUtil.GetSqlServerMajorVersion("not-a-version"));
            Assert.Equal(10, DbUtil.GetSqlServerMajorVersion("10.50.1600.1"));
            Assert.Equal(11, DbUtil.GetSqlServerMajorVersion("11.0.2100.60"));
            Assert.False(DbUtil.SupportsSqlServerOffsetFetch(new TestDbHelper { ServerVersion = "10.0.1600.22" }));
            Assert.True(DbUtil.SupportsSqlServerOffsetFetch(new TestDbHelper { ServerVersion = "11.0.2100.60" }));
        }

        [Fact]
        public void OracleSequenceName_RejectsStatementSeparator()
        {
            var manager = new BaseSequenceManager(new TestDbHelper(), false);

            Assert.Throws<ArgumentException>(() => manager.GetOracleSequence("A;DROP"));
            Assert.Throws<ArgumentException>(() => manager.GetDb2Sequence("NEXTVAL FOR X"));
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

        private sealed class TrackingCommand : FakeDbCommand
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
    }
}
