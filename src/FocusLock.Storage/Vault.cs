using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using FocusLock.Core;

namespace FocusLock.Storage;
public sealed class Vault(string directory)
{
    private readonly string path=Path.Combine(directory,"session.db");
    private SqliteConnection Open()
    {
        var db=new SqliteConnection(new SqliteConnectionStringBuilder { DataSource=path,Pooling=false }.ToString());
        db.Open();
        return db;
    }
    public State Load()
    {
        Directory.CreateDirectory(directory);
        using var db=Open();
        using var cmd=db.CreateCommand();
        cmd.CommandText="CREATE TABLE IF NOT EXISTS state(id INTEGER PRIMARY KEY CHECK(id=1), payload BLOB NOT NULL);";
        cmd.ExecuteNonQuery();
        cmd.CommandText="SELECT payload FROM state WHERE id=1";
        if(cmd.ExecuteScalar() is not byte[] blob) return new();
        return JsonSerializer.Deserialize<State>(ProtectedData.Unprotect(blob,null,DataProtectionScope.CurrentUser),Wire.Json) ?? throw new InvalidDataException();
    }
    public void Save(State state)
    {
        if(!File.Exists(path)) throw new IOException("State database missing.");
        using var db=Open();
        using var cmd=db.CreateCommand();
        cmd.CommandText="INSERT INTO state VALUES(1,$v) ON CONFLICT(id) DO UPDATE SET payload=excluded.payload";
        cmd.Parameters.AddWithValue("$v",ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(state,Wire.Json),null,DataProtectionScope.CurrentUser));
        cmd.ExecuteNonQuery();
    }
}
