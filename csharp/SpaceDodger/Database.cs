using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;

namespace SpaceDodger;

record ScoreEntry(string Name, int Score, string PlayedAt);

static class Database
{
    // ====== SETARI - schimba doar aici daca serverul tau are alt nume ======
    // LocalDB (vine cu Visual Studio):  (localdb)\MSSQLLocalDB
    // SQL Server Express:               .\SQLEXPRESS
    // SQL Server Developer (implicit):  localhost
    const string Server = @"localhost\SQLEXPRESS01";
    const string DbName = "SpaceDodger";
    // ======================================================================

    static string Conn(string db) => new SqlConnectionStringBuilder
    {
        DataSource = Server,
        InitialCatalog = db,
        IntegratedSecurity = true,      // autentificare Windows (la fel ca in SSMS)
        TrustServerCertificate = true,
        Encrypt = false,
        ConnectTimeout = 5
    }.ToString();

    static SqlConnection Open()
    {
        var c = new SqlConnection(Conn(DbName));
        c.Open();
        return c;
    }

    // Creeaza baza de date si tabelele daca nu exista
    public static void Init()
    {
        using (var master = new SqlConnection(Conn("master")))
        {
            master.Open();
            using var cmd = master.CreateCommand();
            cmd.CommandText = $"IF DB_ID(N'{DbName}') IS NULL CREATE DATABASE [{DbName}];";
            cmd.ExecuteNonQuery();
        }

        using var conn = Open();
        using var create = conn.CreateCommand();
        create.CommandText = @"
            IF OBJECT_ID(N'dbo.Players', N'U') IS NULL
                CREATE TABLE dbo.Players (
                    Id   INT IDENTITY(1,1) PRIMARY KEY,
                    Name NVARCHAR(20) NOT NULL UNIQUE
                );
            IF OBJECT_ID(N'dbo.Scores', N'U') IS NULL
                CREATE TABLE dbo.Scores (
                    Id       INT IDENTITY(1,1) PRIMARY KEY,
                    PlayerId INT NOT NULL REFERENCES dbo.Players(Id),
                    Score    INT NOT NULL,
                    PlayedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
                );";
        create.ExecuteNonQuery();
    }

    // Returneaza Id-ul jucatorului; il creeaza daca nu exista
    public static int GetOrCreatePlayer(string name)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            IF NOT EXISTS (SELECT 1 FROM dbo.Players WHERE Name = @name)
                INSERT INTO dbo.Players (Name) VALUES (@name);
            SELECT Id FROM dbo.Players WHERE Name = @name;";
        cmd.Parameters.AddWithValue("@name", name);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public static void SaveScore(int playerId, int score)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO dbo.Scores (PlayerId, Score) VALUES (@p, @s);";
        cmd.Parameters.AddWithValue("@p", playerId);
        cmd.Parameters.AddWithValue("@s", score);
        cmd.ExecuteNonQuery();
    }

    public static int GetBestScore(int playerId)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT ISNULL(MAX(Score), 0) FROM dbo.Scores WHERE PlayerId = @p;";
        cmd.Parameters.AddWithValue("@p", playerId);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public static List<ScoreEntry> GetTop(int count)
    {
        var list = new List<ScoreEntry>();
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT TOP (@n) p.Name, s.Score, s.PlayedAt
            FROM dbo.Scores s JOIN dbo.Players p ON p.Id = s.PlayerId
            ORDER BY s.Score DESC, s.PlayedAt ASC;";
        cmd.Parameters.AddWithValue("@n", count);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new ScoreEntry(r.GetString(0), r.GetInt32(1), r.GetDateTime(2).ToString("yyyy-MM-dd HH:mm")));
        return list;
    }
}
