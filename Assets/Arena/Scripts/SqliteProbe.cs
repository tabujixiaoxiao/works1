using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace ArenaDemo
{
    // Windows 10/11 system SQLite; no downloaded native dependency is required.
    // This is a separate feasibility probe, not the future inventory database.
    // SQLite 可行性验证：调用 Windows 10/11 系统库，仅保存启动计数。
    // 此类不是背包系统，也不支持其他平台；验证文件与未来正式存档隔离。
    public static class SqliteProbe
    {
        // 通过 P/Invoke 调用原生 C 接口；连接和语句句柄必须显式关闭/释放。
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_open(byte[] filename, out IntPtr db);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_close(IntPtr db);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_exec(IntPtr db, byte[] sql, IntPtr callback, IntPtr user, out IntPtr error);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern void sqlite3_free(IntPtr p);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int length, out IntPtr statement, IntPtr tail);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr statement);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_column_int(IntPtr statement, int column);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr statement);
        // SQLite 接收以零字节结尾的 UTF-8 字符串，不能直接依赖系统默认编码。
        static byte[] Utf8(string value) => Encoding.UTF8.GetBytes(value + "\0");
        // 保存到 Unity 的持久化用户目录，避免写入可能没有权限的程序安装目录。
        public static string DatabasePath => Path.Combine(Application.persistentDataPath, "day1-probe.sqlite");

        // 创建存档目录并打开数据库；打开失败时也清理可能已分配的句柄。
        static IntPtr Open()
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            int result = sqlite3_open(Utf8(DatabasePath), out var db);
            if (result != 0) { if (db != IntPtr.Zero) sqlite3_close(db); throw new IOException("SQLite open failed: " + result); }
            return db;
        }

        // 执行内部固定 SQL；没有拼接用户输入。SQLite 返回的错误字符串需由其自身释放。
        static void Execute(IntPtr db, string sql)
        {
            int result = sqlite3_exec(db, Utf8(sql), IntPtr.Zero, IntPtr.Zero, out var error);
            if (error != IntPtr.Zero) sqlite3_free(error);
            if (result != 0) throw new IOException("SQLite command failed: " + result);
        }

        // 准备查询并读取 id=1 的启动计数；100 表示 SQLITE_ROW，即有一行结果。
        // 无论读取成功与否，finally 都会释放预编译语句。
        static int ReadVisits(IntPtr db)
        {
            int result = sqlite3_prepare_v2(db, Utf8("SELECT value FROM probe WHERE id=1;"), -1, out var statement, IntPtr.Zero);
            if (result != 0) { if (statement != IntPtr.Zero) sqlite3_finalize(statement); throw new IOException("SQLite prepare failed: " + result); }
            try
            {
                if (sqlite3_step(statement) != 100) throw new IOException("SQLite row missing");
                return sqlite3_column_int(statement, 0);
            }
            finally { sqlite3_finalize(statement); }
        }

        // 完整验证链路：建表/补初值 → 计数事务加一 → 关闭 → 重新打开 → 校验。
        // 返回更新后的次数，让界面及自动检查可以确认跨启动持久化。
        public static int Run()
        {
            IntPtr db = Open();
            int expected;
            try
            {
                Execute(db, "CREATE TABLE IF NOT EXISTS probe(id INTEGER PRIMARY KEY, value INTEGER NOT NULL); INSERT OR IGNORE INTO probe VALUES(1,0);");
                // 这是一份单进程顺序验证；不用于多个客户端同时写入的并发测试。
                expected = ReadVisits(db) + 1;
                Execute(db, "BEGIN IMMEDIATE; UPDATE probe SET value=value+1 WHERE id=1; COMMIT;");
            }
            finally { sqlite3_close(db); }
            // 必须重新建立连接再读，才能验证数据已提交，而不只停留在原连接的状态中。
            db = Open();
            try { if (ReadVisits(db) != expected) throw new IOException("SQLite persistence mismatch"); }
            finally { sqlite3_close(db); }
            Debug.Log("DAY1_SQLITE_OK visits=" + expected + " path=" + DatabasePath);
            return expected;
        }
    }
}
