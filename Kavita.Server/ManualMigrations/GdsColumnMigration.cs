using System;
using System.Data;
using System.Threading.Tasks;
using Kavita.Database;
using Microsoft.EntityFrameworkCore;

namespace Kavita.Server.ManualMigrations;

// SQLite rebuilds tables using the upstream migration's historical model.
// Keep fork columns in the same database until the replacement tables are ready.
internal static class GdsColumnMigration
{
    private static readonly (string Table, string Field, string Type)[] Fields =
    [
        ("Library", "NormalizedName", "TEXT"),
        ("Chapter", "NormalizedTitleName", "TEXT"),
        ("Series", "GdsScanFingerprint", "TEXT"),
        ("Series", "GdsScanFingerprintVersion", "INTEGER NOT NULL DEFAULT 0"),
        ("Series", "ContentLastModified", "TEXT NOT NULL DEFAULT '0001-01-01 00:00:00'"),
        ("Series", "ContentLastModifiedUtc", "TEXT NOT NULL DEFAULT '0001-01-01 00:00:00'"),
        ("MangaFile", "FileCreated", "TEXT NOT NULL DEFAULT '0001-01-01 00:00:00'"),
        ("MangaFile", "FileCreatedUtc", "TEXT NOT NULL DEFAULT '0001-01-01 00:00:00'")
    ];

    public static async Task RunAsync(DataContext context, bool save)
    {
        if (!context.Database.IsSqlite()) return;
        var db = context.Database.GetDbConnection();
        var close = db.State != ConnectionState.Open;
        if (close) await db.OpenAsync();
        try
        {
            await using var tx = await db.BeginTransactionAsync();
            await using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            async Task<bool> Exists(string sql)
            {
                cmd.CommandText = sql;
                return await cmd.ExecuteScalarAsync() != null;
            }
            async Task Execute(string sql)
            {
                cmd.CommandText = sql;
                await cmd.ExecuteNonQueryAsync();
            }
            foreach (var (table, field, type) in Fields)
            {
                var backup = $"__GdsKeep_{table}_{field}";
                var present = await Exists($"SELECT 1 FROM pragma_table_info('{table}') WHERE name='{field}'");
                if (save)
                {
                    if (!present || await Exists($"SELECT 1 FROM sqlite_master WHERE name='{backup}'")) continue;
                    await Execute($"CREATE TABLE {backup}(Id INTEGER PRIMARY KEY, Value)");
                    await Execute($"INSERT INTO {backup} SELECT Id, {field} FROM {table}");
                    continue;
                }
                if (!present) await Execute($"ALTER TABLE {table} ADD COLUMN {field} {type}");
                if (!await Exists($"SELECT 1 FROM sqlite_master WHERE name='{backup}'")) continue;
                if (!present)
                    await Execute($"UPDATE {table} SET {field}=b.Value FROM {backup} AS b WHERE b.Id={table}.Id");
                await Execute($"DROP TABLE {backup}");
            }
            await tx.CommitAsync();
        }
        finally
        {
            if (close) await db.CloseAsync();
        }
    }
}
