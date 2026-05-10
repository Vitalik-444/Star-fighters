using Microsoft.Data.Sqlite;

namespace StarWarsChronicles
{
    public class Database
    {
        private readonly string _connStr;

        public Database(string path)
        {
            _connStr = $"Data Source={path}";
            Init();
        }

        private void Init()
        {
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS HighScores (
                    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                    Score     INTEGER NOT NULL,
                    Level     INTEGER NOT NULL,
                    ShipName  TEXT    NOT NULL,
                    Coins     INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT    NOT NULL
                );
                CREATE TABLE IF NOT EXISTS PlayerData (
                    Key   TEXT PRIMARY KEY,
                    Value TEXT NOT NULL
                );";
            cmd.ExecuteNonQuery();
        }

        public void SaveScore(int score, int level, string ship, int coins)
        {
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO HighScores (Score, Level, ShipName, Coins, CreatedAt)
                VALUES (@s, @l, @sh, @c, @d)";
            cmd.Parameters.AddWithValue("@s", score);
            cmd.Parameters.AddWithValue("@l", level);
            cmd.Parameters.AddWithValue("@sh", ship);
            cmd.Parameters.AddWithValue("@c", coins);
            cmd.Parameters.AddWithValue("@d", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            cmd.ExecuteNonQuery();
        }

        public List<HighScore> GetTopScores(int top = 15)
        {
            var list = new List<HighScore>();
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Score, Level, ShipName, Coins, CreatedAt FROM HighScores ORDER BY Score DESC LIMIT @t";
            cmd.Parameters.AddWithValue("@t", top);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                list.Add(new HighScore(reader.GetInt32(0), reader.GetInt32(1),
                    reader.GetString(2), reader.GetInt32(3), reader.GetString(4)));
            return list;
        }

        public string GetValue(string key, string def = "")
        {
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Value FROM PlayerData WHERE Key=@k";
            cmd.Parameters.AddWithValue("@k", key);
            var result = cmd.ExecuteScalar();
            return result?.ToString() ?? def;
        }

        public void SetValue(string key, string value)
        {
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT OR REPLACE INTO PlayerData (Key, Value) VALUES (@k, @v)";
            cmd.Parameters.AddWithValue("@k", key);
            cmd.Parameters.AddWithValue("@v", value);
            cmd.ExecuteNonQuery();
        }
    }
}
