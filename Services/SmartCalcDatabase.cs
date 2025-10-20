using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using SQLite;
using NuhijaAmarIM23A.Models;

namespace NuhijaAmarIM23A.Services
{
    public class SmartCalcDatabase
    {
        private readonly SQLiteAsyncConnection _db;
        private bool _initialized;

        public string DbPath { get; }

        public SmartCalcDatabase()
        {
            DbPath = Path.Combine(FileSystem.AppDataDirectory, "smartcalc.db3");

            var flags = SQLiteOpenFlags.ReadWrite
                      | SQLiteOpenFlags.Create
                      | SQLiteOpenFlags.FullMutex
                      | SQLiteOpenFlags.SharedCache;

            _db = new SQLiteAsyncConnection(DbPath, flags);
        }

        public async Task InitializeAsync()
        {
            if (_initialized) return;

            await _db.CreateTableAsync<HistoryItem>();
            _initialized = true;

            Debug.WriteLine($"[SQLite] Ready: {DbPath}");
        }

        private Task EnsureInitAsync() => _initialized ? Task.CompletedTask : InitializeAsync();

        // --- CRUD ---

        public async Task<int> AddHistoryAsync(string expression, string result)
        {
            await EnsureInitAsync();
            var item = new HistoryItem
            {
                Expression = expression,
                Result = result,
                CreatedAt = DateTime.UtcNow
            };
            return await _db.InsertAsync(item);
        }

        public async Task<List<HistoryItem>> GetRecentAsync(int take = 20)
        {
            await EnsureInitAsync();
            return await _db.Table<HistoryItem>()
                            .OrderByDescending(h => h.Id)
                            .Take(take)
                            .ToListAsync();
        }

        public async Task<int> CountAsync()
        {
            await EnsureInitAsync();
            return await _db.Table<HistoryItem>().CountAsync();
        }

        public async Task ClearAsync()
        {
            await EnsureInitAsync();
            await _db.DeleteAllAsync<HistoryItem>();
        }

        public async Task DeleteAsync(int id)
        {
            await EnsureInitAsync();
            await _db.DeleteAsync<HistoryItem>(id);
        }
    }
}