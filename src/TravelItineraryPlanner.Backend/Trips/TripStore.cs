using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace TravelItineraryPlanner.Backend.Trips;

public sealed class TripStore
{
    private readonly string connectionString;

    public TripStore(string file)
    {
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = file, Pooling = false, ForeignKeys = true, DefaultTimeout = 2
        }.ToString();
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS routes(
                id TEXT PRIMARY KEY, user_id TEXT NOT NULL REFERENCES accounts(id), body TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS events(
                event_type TEXT NOT NULL, occurred_at_utc TEXT NOT NULL, user_id TEXT NOT NULL, route_id TEXT);
            """;
        cmd.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var db = new SqliteConnection(connectionString);
        db.Open();
        return db;
    }

    public List<Trip> Read(string owner, string? id = null)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT body FROM routes WHERE user_id=$user AND ($id IS NULL OR id=$id) ORDER BY rowid DESC";
        cmd.Parameters.AddWithValue("$user",owner);
        cmd.Parameters.AddWithValue("$id",(object?)id ?? DBNull.Value);
        using var reader = cmd.ExecuteReader();
        var result = new List<Trip>();
        while (reader.Read()) result.Add(JsonSerializer.Deserialize<Trip>(reader.GetString(0)) ?? throw new JsonException());
        return result;
    }

    public Trip Save(string owner, Trip trip)
    {
        var saved = trip with { Id = trip.Id ?? Guid.NewGuid().ToString() };
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = trip.Id == null
            ? "INSERT INTO routes(id,user_id,body) VALUES($id,$user,$body)"
            : "UPDATE routes SET body=$body WHERE id=$id AND user_id=$user";
        cmd.Parameters.AddWithValue("$user",owner);
        cmd.Parameters.AddWithValue("$id",saved.Id);
        cmd.Parameters.AddWithValue("$body",JsonSerializer.Serialize(saved));
        if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException();
        Log(owner,"route_saved",saved.Id,tx);
        tx.Commit();
        return saved;
    }

    public void Log(string owner, string type, string? id = null, SqliteTransaction? tx = null)
    {
        using var own = tx == null ? Open() : null;
        using var cmd = (own ?? tx!.Connection!).CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT INTO events VALUES($type,$time,$owner,$id)";
        cmd.Parameters.AddWithValue("$type",type);
        cmd.Parameters.AddWithValue("$time",DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("$owner",owner);
        cmd.Parameters.AddWithValue("$id",(object?)id ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }
}
