using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Darling.Core;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Darling.WindowsTests")]

namespace Darling.Windows;

// All SQL is internal and static. Bind values with SQLITE_TRANSIENT so SQLite owns a copy.
public sealed partial class LocalStore : IDisposable
{
    private const string Library = "winsqlite3.dll";
    [DllImport(Library)] private static extern int sqlite3_open16([MarshalAs(UnmanagedType.LPWStr)] string path, out nint handle);
    [DllImport(Library)] private static extern int sqlite3_close(nint handle);
    [DllImport(Library)] private static extern int sqlite3_prepare16_v2(nint handle, [MarshalAs(UnmanagedType.LPWStr)] string sql, int len, out nint stmt, nint tail);
    [DllImport(Library)] private static extern int sqlite3_bind_text16(nint stmt, int col, [MarshalAs(UnmanagedType.LPWStr)] string value, int len, nint destructor);
    [DllImport(Library)] private static extern int sqlite3_step(nint stmt);
    [DllImport(Library)] private static extern nint sqlite3_column_text16(nint stmt, int col);
    [DllImport(Library)] private static extern int sqlite3_column_count(nint stmt);
    [DllImport(Library)] private static extern int sqlite3_finalize(nint stmt);

    private nint db;
    private readonly object mutex = new();
    private static void Require(int code)
    {
        if (code != 0) throw new IOException($"Local database error {code}.");
    }

    internal List<string[]> Query(string sql, params string[] arguments)
    {
        lock (mutex)
        {
            ObjectDisposedException.ThrowIf(db == 0, this);
            Require(sqlite3_prepare16_v2(db, sql, -1, out var stmt, 0));
            try
            {
                for (int i = 0; i < arguments.Length; i++)
                    Require(sqlite3_bind_text16(stmt, i + 1, arguments[i], arguments[i].Length * 2, -1));
                var rows = new List<string[]>();
                int status;
                while ((status = sqlite3_step(stmt)) == 100)
                {
                    string[] row = new string[sqlite3_column_count(stmt)];
                    for (int i = 0; i < row.Length; i++)
                        row[i] = Marshal.PtrToStringUni(sqlite3_column_text16(stmt, i)) ?? "";
                    rows.Add(row);
                }
                if (status != 101) Require(status);
                return rows;
            }
            finally { sqlite3_finalize(stmt); }
        }
    }

    private void Transaction(Action write)
    {
        lock (mutex)
        {
            Query("BEGIN IMMEDIATE");
            try { write(); Query("COMMIT"); }
            catch { Query("ROLLBACK"); throw; }
        }
    }

    public LocalStore(DataPaths paths)
    {
        Directory.CreateDirectory(paths.Root);
        try
        {
            Require(sqlite3_open16(paths.Database, out db));
            Query("PRAGMA busy_timeout=1500");
            Query("PRAGMA trusted_schema=OFF");
            Query("PRAGMA secure_delete=ON");
            if (Query("PRAGMA quick_check")[0][0] != "ok") throw new InvalidDataException("Database check failed.");
            int version = int.Parse(Query("PRAGMA user_version")[0][0]);
            if (version > 2 || version < 0) throw new InvalidDataException("Unknown database version.");
            if (version == 1)
                Query("VACUUM INTO ?", paths.Database + ".v1-" + Guid.NewGuid().ToString("N") + ".bak");
            if (version < 2) Transaction(() =>
            {
                if (version == 0)
                    Query("CREATE TABLE prefs (name TEXT PRIMARY KEY, value TEXT NOT NULL)");
                Query("CREATE TABLE reminder (id TEXT PRIMARY KEY, due INTEGER NOT NULL, body TEXT NOT NULL, delivered INTEGER DEFAULT 0)");
                Query("CREATE INDEX reminder_due ON reminder(delivered,due)");
                Query("CREATE TABLE journal (id TEXT PRIMARY KEY, entry TEXT NOT NULL, status TEXT NOT NULL)");
                Query("CREATE TABLE events (time INTEGER, tool TEXT, state TEXT)");
                Query("PRAGMA user_version=2");
            });
        }
        catch { Dispose(); throw; }
    }

    private static string Seal<T>(T value) => Convert.ToBase64String(
        ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(value), null, DataProtectionScope.CurrentUser));
    private static T Open<T>(string data) => JsonSerializer.Deserialize<T>(
        ProtectedData.Unprotect(Convert.FromBase64String(data), null, DataProtectionScope.CurrentUser))
        ?? throw new InvalidDataException("Invalid protected data.");

    private T Read<T>(string key, T fallback) =>
        Query("SELECT value FROM prefs WHERE name=?", key).FirstOrDefault() is { } row ? Open<T>(row[0]) : fallback;
    private void Save<T>(string key, T value) => Query("INSERT OR REPLACE INTO prefs VALUES(?,?)", key, Seal(value));

    public Settings Preferences => Read("settings", new Settings()).Validate();
    public void SaveSettings(Settings value) => Save("settings", value.Validate());
    public void Dispose()
    {
        lock (mutex)
        {
            if (db != 0) sqlite3_close(db);
            db = 0;
        }
    }
}
