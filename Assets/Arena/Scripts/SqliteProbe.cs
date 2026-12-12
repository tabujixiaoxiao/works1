using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace ArenaDemo
{
    // 实现 SQLite 启动计数的读写验证。
    // 使用独立数据库保存启动次数。
    // 调用 Windows 系统 SQLite 接口创建并更新计数。
    // 重新打开数据库校验已提交的结果。
    public static class SqliteProbe
    {
        // 声明 SQLite 连接、查询和资源释放接口。
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_open(byte[] filename, out IntPtr db);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_close(IntPtr db);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_exec(IntPtr db, byte[] sql, IntPtr callback, IntPtr user, out IntPtr error);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern void sqlite3_free(IntPtr p);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int length, out IntPtr statement, IntPtr tail);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr statement);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_column_int(IntPtr statement, int column);
        [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr statement);
        // 将 SQL 和路径转换为以零字节结尾的 UTF-8 数据。
        static byte[] Utf8(string value) => Encoding.UTF8.GetBytes(value + "\0");
        // 设置验证数据库的持久化路径。
        public static string DatabasePath => Path.Combine(Application.persistentDataPath, "day1-probe.sqlite");

        // 创建目录并调用 sqlite3_open() 打开数据库。
        static IntPtr Open()
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            int result = sqlite3_open(Utf8(DatabasePath), out var db);
            if (result != 0) { if (db != IntPtr.Zero) sqlite3_close(db); throw new IOException("SQLite open failed: " + result); }
            return db;
        }

        // 调用 sqlite3_exec() 执行 SQL 并释放错误信息。
        static void Execute(IntPtr db, string sql)
        {
            int result = sqlite3_exec(db, Utf8(sql), IntPtr.Zero, IntPtr.Zero, out var error);
            if (error != IntPtr.Zero) sqlite3_free(error);
            if (result != 0) throw new IOException("SQLite command failed: " + result);
        }

        // 调用 sqlite3_step() 读取启动计数记录。
        // 调用 sqlite3_finalize() 释放查询语句。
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

        // 调用 Open()、Execute() 和 ReadVisits() 验证计数持久化。
        // 返回更新后的启动次数。
        public static int Run()
        {
            IntPtr db = Open();
            int expected;
            try
            {
                Execute(db, "CREATE TABLE IF NOT EXISTS probe(id INTEGER PRIMARY KEY, value INTEGER NOT NULL); INSERT OR IGNORE INTO probe VALUES(1,0);");
                // 读取事务提交前的启动次数。
                expected = ReadVisits(db) + 1;
                Execute(db, "BEGIN IMMEDIATE; UPDATE probe SET value=value+1 WHERE id=1; COMMIT;");
            }
            finally { sqlite3_close(db); }
            // 重新建立连接并校验启动次数。
            db = Open();
            try { if (ReadVisits(db) != expected) throw new IOException("SQLite persistence mismatch"); }
            finally { sqlite3_close(db); }
            Debug.Log("DAY1_SQLITE_OK visits=" + expected + " path=" + DatabasePath);
            return expected;
        }
    }
}
