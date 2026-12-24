//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Data;

namespace DotNet.Util
{
    /// <summary>
    /// 把命令的释放绑到读取器关闭时。ExecuteReader 不能在返回前 Dispose 命令，否则读取器依赖的命令已经失效。
    /// </summary>
    internal sealed class OwnedDataReader : IDataReader
    {
        private IDataReader _inner;
        private IDbCommand _command;

        public OwnedDataReader(IDataReader inner, IDbCommand command)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _command = command;
        }

        public int Depth => _inner.Depth;

        public bool IsClosed => _inner == null || _inner.IsClosed;

        public int RecordsAffected => _inner.RecordsAffected;

        public int FieldCount => _inner.FieldCount;

        public object this[int i] => _inner[i];

        public object this[string name] => _inner[name];

        public void Close()
        {
            _inner?.Close();
            _command?.Dispose();
            _command = null;
        }

        public void Dispose()
        {
            Close();
            _inner?.Dispose();
            _inner = null;
        }

        public bool NextResult() => _inner.NextResult();

        public bool Read() => _inner.Read();

        public DataTable GetSchemaTable() => _inner.GetSchemaTable();

        public string GetName(int i) => _inner.GetName(i);

        public string GetDataTypeName(int i) => _inner.GetDataTypeName(i);

        public Type GetFieldType(int i) => _inner.GetFieldType(i);

        public object GetValue(int i) => _inner.GetValue(i);

        public int GetValues(object[] values) => _inner.GetValues(values);

        public int GetOrdinal(string name) => _inner.GetOrdinal(name);

        public bool GetBoolean(int i) => _inner.GetBoolean(i);

        public byte GetByte(int i) => _inner.GetByte(i);

        public long GetBytes(int i, long fieldOffset, byte[] buffer, int bufferoffset, int length) => _inner.GetBytes(i, fieldOffset, buffer, bufferoffset, length);

        public char GetChar(int i) => _inner.GetChar(i);

        public long GetChars(int i, long fieldoffset, char[] buffer, int bufferoffset, int length) => _inner.GetChars(i, fieldoffset, buffer, bufferoffset, length);

        public Guid GetGuid(int i) => _inner.GetGuid(i);

        public short GetInt16(int i) => _inner.GetInt16(i);

        public int GetInt32(int i) => _inner.GetInt32(i);

        public long GetInt64(int i) => _inner.GetInt64(i);

        public float GetFloat(int i) => _inner.GetFloat(i);

        public double GetDouble(int i) => _inner.GetDouble(i);

        public string GetString(int i) => _inner.GetString(i);

        public decimal GetDecimal(int i) => _inner.GetDecimal(i);

        public DateTime GetDateTime(int i) => _inner.GetDateTime(i);

        public IDataReader GetData(int i) => _inner.GetData(i);

        public bool IsDBNull(int i) => _inner.IsDBNull(i);
    }
}
