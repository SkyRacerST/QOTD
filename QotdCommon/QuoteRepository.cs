using Microsoft.Data.Sqlite;

namespace QotdCommon;

/// <summary>
/// Репозиторий цитат поверх SQLite.
/// Сам создаёт файл БД и схему при первом обращении.
/// </summary>
public sealed class QuoteRepository
{
    private readonly string _connectionString;

    public string DatabasePath { get; }

    public QuoteRepository(string databasePath)
    {
        DatabasePath = databasePath;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        }.ToString();

        EnsureCreated();
    }

    private void EnsureCreated()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS quotes (
                    id       INTEGER PRIMARY KEY AUTOINCREMENT,
                    text     TEXT NOT NULL,
                    author   TEXT NOT NULL,
                    category TEXT
                );
                """;
            cmd.ExecuteNonQuery();
        }

        // Заполняем стартовым набором, если таблица пуста.
        using (var countCmd = conn.CreateCommand())
        {
            countCmd.CommandText = "SELECT COUNT(*) FROM quotes;";
            var count = Convert.ToInt64(countCmd.ExecuteScalar());
            if (count == 0)
            {
                Seed(conn);
            }
        }
    }

    private static void Seed(SqliteConnection conn)
    {
        var seed = new (string Text, string Author, string Category)[]
        {
            ("Знание — сила", "Фрэнсис Бэкон", "Мудрость"),
            ("Я мыслю, следовательно, существую", "Рене Декарт", "Философия"),
            ("Через тернии к звёздам", "Сенека", "Мотивация"),
            ("Познай самого себя", "Сократ", "Философия"),
            ("Нет ничего постоянного, кроме перемен", "Гераклит", "Философия"),
            ("Успех — это умение двигаться от неудачи к неудаче, не теряя энтузиазма", "Уинстон Черчилль", "Мотивация"),
            ("Человек — это то, во что он верит", "Антон Чехов", "Мудрость"),
            ("Сложнее всего начать действовать, всё остальное зависит от упорства", "Амелия Эрхарт", "Мотивация"),
            ("Всё гениальное просто", "Иосиф Сталин", "Мудрость"),
            ("Кто не рискует, тот не пьёт шампанское", "Народная мудрость", "Юмор"),
            ("Знание некоторых принципов легко возмещает незнание некоторых фактов", "Клод Гельвеций", "Наука"),
            ("Наука — это организованный скептицизм", "Мартин Шварц", "Наука"),
            ("Краткость — сестра таланта", "Антон Чехов", "Литература"),
            ("Быть или не быть — вот в чём вопрос", "Уильям Шекспир", "Литература"),
            ("Порядок освобождает мышление", "Джон Локк", "Мудрость")
        };

        using var tx = conn.BeginTransaction();
        using var insert = conn.CreateCommand();
        insert.Transaction = tx;
        insert.CommandText = "INSERT INTO quotes (text, author, category) VALUES ($t, $a, $c);";
        var pT = insert.CreateParameter(); pT.ParameterName = "$t"; insert.Parameters.Add(pT);
        var pA = insert.CreateParameter(); pA.ParameterName = "$a"; insert.Parameters.Add(pA);
        var pC = insert.CreateParameter(); pC.ParameterName = "$c"; insert.Parameters.Add(pC);

        foreach (var (text, author, category) in seed)
        {
            pT.Value = text;
            pA.Value = author;
            pC.Value = category;
            insert.ExecuteNonQuery();
        }

        tx.Commit();
    }

    /// <summary>Возвращает случайную цитату из БД.</summary>
    public Quote GetRandomQuote()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, text, author, category
            FROM quotes
            ORDER BY RANDOM()
            LIMIT 1;
            """;
        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            return new Quote { Text = "База цитат пуста", Author = "Сервер" };
        }
        return new Quote
        {
            Id = reader.GetInt64(0),
            Text = reader.GetString(1),
            Author = reader.GetString(2),
            Category = reader.IsDBNull(3) ? null : reader.GetString(3)
        };
    }

    /// <summary>Количество цитат в БД.</summary>
    public long Count()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM quotes;";
        return Convert.ToInt64(cmd.ExecuteScalar());
    }
}
