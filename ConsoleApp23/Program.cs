using System;
using System.Net.Http;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using System.Threading.Tasks;

class Program
{
    private static readonly string apiKey = "62ab4bc478940328398f84f1c4376c9d"; 
    private static readonly string connectionString = "Data Source=weather.db";

    static async Task Main()
    {
        InitDatabase();

        while (true)
        {
            Console.WriteLine("\nChoose option:");
            Console.WriteLine("1 - Get weather and save to DB");
            Console.WriteLine("2 - Calculate average temperature");
            Console.WriteLine("3 - Find coldest & hottest day");
            Console.WriteLine("0 - Exit");
            Console.Write("Enter choice: ");

            string choice = Console.ReadLine();
            if (choice == "0") break;

            switch (choice)
            {
                case "1":
                    Console.Write("Enter city: ");
                    string city = Console.ReadLine();
                    await GetAndSaveWeather(city);
                    break;

                case "2":
                    Console.Write("Enter city: ");
                    string cityAvg = Console.ReadLine();
                    Console.Write("Enter start date (yyyy-MM-dd): ");
                    string start = Console.ReadLine();
                    Console.Write("Enter end date (yyyy-MM-dd): ");
                    string end = Console.ReadLine();
                    CalculateAverageTemp(cityAvg, start, end);
                    break;

                case "3":
                    Console.Write("Enter city: ");
                    string cityRange = Console.ReadLine();
                    Console.Write("Enter start date (yyyy-MM-dd): ");
                    string start2 = Console.ReadLine();
                    Console.Write("Enter end date (yyyy-MM-dd): ");
                    string end2 = Console.ReadLine();
                    FindMinMax(cityRange, start2, end2);
                    break;
            }
        }
    }

    
    static void InitDatabase()
    {
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText =
        @"CREATE TABLE IF NOT EXISTS Weather(
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            City TEXT,
            Temp REAL,
            Description TEXT,
            DateTime TEXT
        );";
        cmd.ExecuteNonQuery();
    }

    
    static async Task GetAndSaveWeather(string city)
    {
        using var client = new HttpClient();
        string url = $"https://api.openweathermap.org/data/2.5/weather?q={city}&appid={apiKey}&units=metric";
        string json = await client.GetStringAsync(url);

        using var doc = JsonDocument.Parse(json);
        double temp = doc.RootElement.GetProperty("main").GetProperty("temp").GetDouble();
        string description = doc.RootElement.GetProperty("weather")[0].GetProperty("description").GetString();
        string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        Console.WriteLine($"Weather in {city}: {temp}°C, {description}");

        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Weather (City, Temp, Description, DateTime) VALUES ($city, $temp, $desc, $time)";
        cmd.Parameters.AddWithValue("$city", city);
        cmd.Parameters.AddWithValue("$temp", temp);
        cmd.Parameters.AddWithValue("$desc", description);
        cmd.Parameters.AddWithValue("$time", time);
        cmd.ExecuteNonQuery();
    }

    
    static void CalculateAverageTemp(string city, string start, string end)
    {
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT AVG(Temp) 
            FROM Weather
            WHERE City=$city AND DateTime BETWEEN $start AND $end";
        cmd.Parameters.AddWithValue("$city", city);
        cmd.Parameters.AddWithValue("$start", start);
        cmd.Parameters.AddWithValue("$end", end + " 23:59:59");

        var result = cmd.ExecuteScalar();
        Console.WriteLine($"Average temp in {city} from {start} to {end}: {result}°C");
    }

    
    static void FindMinMax(string city, string start, string end)
    {
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT City, Temp, DateTime FROM Weather
            WHERE City=$city AND DateTime BETWEEN $start AND $end
            ORDER BY Temp ASC LIMIT 1";
        cmd.Parameters.AddWithValue("$city", city);
        cmd.Parameters.AddWithValue("$start", start);
        cmd.Parameters.AddWithValue("$end", end + " 23:59:59");

        using var reader = cmd.ExecuteReader();
        if (reader.Read())
            Console.WriteLine($"Coldest day: {reader.GetDouble(1)}°C at {reader.GetString(2)}");

        cmd.CommandText = @"
            SELECT City, Temp, DateTime FROM Weather
            WHERE City=$city AND DateTime BETWEEN $start AND $end
            ORDER BY Temp DESC LIMIT 1";
        reader.Close();
        using var reader2 = cmd.ExecuteReader();
        if (reader2.Read())
            Console.WriteLine($"Hottest day: {reader2.GetDouble(1)}°C at {reader2.GetString(2)}");
    }
}
