using System;
using SQLite;

namespace NuhijaAmarIM23A.Models
{
    [Table("History")]
    public class HistoryItem
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [NotNull]
        public string Expression { get; set; } = string.Empty;

        [NotNull]
        public string Result { get; set; } = string.Empty;

        [Indexed]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Ignore]
        public string Display => $"{Expression} = {Result}";
    }
}
