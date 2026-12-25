//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections;
using System.Data;
using System.Data.Common;

namespace DotNet.Util
{
    /// <summary>
    /// 把命令的释放绑到读取器关闭时。ExecuteReader 不能在返回前 Dispose 命令，否则读取器依赖的命令已经失效。
    /// 继承 DbDataReader，兼容外部向 DbDataReader / IDataReader 的转换（具体 SqlDataReader 等强转不再适用，见 CHANGELOG）。
    /// </summary>
    internal sealed class OwnedDataReader : DbDataReader
    {
        private readonly Action<IDbCommand> _onCommandReleased;
        private IDataReader _inner;
        private IDbCommand _command;
        private bool _closed;

        public OwnedDataReader(IDataReader inner, IDbCommand command, Action<IDbCommand> onCommandReleased = null)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _command = command;
            _onCommandReleased = onCommandReleased;
        }

        public override int Depth => _inner.Depth;

        public override bool IsClosed => _inner == null || _inner.IsClosed;

        public override int RecordsAffected => _inner.RecordsAffected;

        public override int FieldCount => _inner.FieldCount;

        public override bool HasRows => (_inner as DbDataReader)?.HasRows ?? false;

        public override object this[int i] => _inner[i];

        public override object this[string name] => _inner[name];

        public override void Close()
        {
            if (_closed)
            {
                return;
            }
            _closed = true;
            try
            {
                _inner?.Close();
            }
            finally
            {
                var command = _command;
                _command = null;
                command?.Dispose();
                _onCommandReleased?.Invoke(command);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Close();
                _inner?.Dispose();
                _inner = null;
            }
            base.Dispose(disposing);
        }

        public override bool NextResult() => _inner.NextResult();

        public override bool Read() => _inner.Read();

        public override DataTable GetSchemaTable() => _inner.GetSchemaTable();

        public override IEnumerator GetEnumerator() => new DbEnumerator(this);

        public override string GetName(int i) => _inner.GetName(i);

        public override string GetDataTypeName(int i) => _inner.GetDataTypeName(i);

        public override Type GetFieldType(int i) => _inner.GetFieldType(i);

        public override object GetValue(int i) => _inner.GetValue(i);

        public override int GetValues(object[] values) => _inner.GetValues(values);

        public override int GetOrdinal(string name) => _inner.GetOrdinal(name);

        public override bool GetBoolean(int i) => _inner.GetBoolean(i);

        public override byte GetByte(int i) => _inner.GetByte(i);

        public override long GetBytes(int i, long fieldOffset, byte[] buffer, int bufferoffset, int length) => _inner.GetBytes(i, fieldOffset, buffer, bufferoffset, length);

        public override char GetChar(int i) => _inner.GetChar(i);

        public override long GetChars(int i, long fieldoffset, char[] buffer, int bufferoffset, int length) => _inner.GetChars(i, fieldoffset, buffer, bufferoffset, length);

        public override Guid GetGuid(int i) => _inner.GetGuid(i);

        public override short GetInt16(int i) => _inner.GetInt16(i);

        public override int GetInt32(int i) => _inner.GetInt32(i);

        public override long GetInt64(int i) => _inner.GetInt64(i);

        public override float GetFloat(int i) => _inner.GetFloat(i);

        public override double GetDouble(int i) => _inner.GetDouble(i);

        public override string GetString(int i) => _inner.GetString(i);

        public override decimal GetDecimal(int i) => _inner.GetDecimal(i);

        public override DateTime GetDateTime(int i) => _inner.GetDateTime(i);

        public override bool IsDBNull(int i) => _inner.IsDBNull(i);
    }
}
