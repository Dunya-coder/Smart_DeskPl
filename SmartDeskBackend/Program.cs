using System.Text.Json;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);

// Configure CORS and Port
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();
app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

string dbPath = Path.Combine(app.Environment.ContentRootPath, "smartdesk.db");
string connString = $"Data Source={dbPath}";

// 1. Initialize SQLite Database with Tables & Initial Data
InitDatabase(connString);

// ================= API ENDPOINTS =================

// Auth / Login (PIN or role)
app.MapPost("/api/auth/login", (LoginRequest req) =>
{
    using var conn = new SqliteConnection(connString);
    conn.Open();

    using var cmd = conn.CreateCommand();
    cmd.CommandText = "SELECT id, name, pin, role, grade, avatar, coins, stars FROM users WHERE (name = @name OR pin = @pin) LIMIT 1";
    cmd.Parameters.AddWithValue("@name", req.Name ?? "");
    cmd.Parameters.AddWithValue("@pin", req.Pin ?? "");

    using var reader = cmd.ExecuteReader();
    if (reader.Read())
    {
        var user = new
        {
            Id = reader.GetInt64(0),
            Name = reader.GetString(1),
            Pin = reader.GetString(2),
            Role = reader.GetString(3),
            Grade = reader.IsDBNull(4) ? 1 : reader.GetInt32(4),
            Avatar = reader.IsDBNull(5) ? "🦁" : reader.GetString(5),
            Coins = reader.IsDBNull(6) ? 0 : reader.GetInt32(6),
            Stars = reader.IsDBNull(7) ? 0 : reader.GetInt32(7)
        };
        return Results.Ok(new { success = true, user });
    }
    return Results.BadRequest(new { success = false, message = "Ism yoki PIN noto'g'ri kiritildi!" });
});

// Get Books (Filter by Grade or Subject)
app.MapGet("/api/books", (int? grade, string? subject) =>
{
    using var conn = new SqliteConnection(connString);
    conn.Open();

    using var cmd = conn.CreateCommand();
    string sql = "SELECT id, title, subject, grade, cover_color, icon, description, pages_count, pdf_url FROM books WHERE 1=1";
    if (grade.HasValue && grade.Value > 0)
    {
        sql += " AND grade = @grade";
        cmd.Parameters.AddWithValue("@grade", grade.Value);
    }
    if (!string.IsNullOrEmpty(subject))
    {
        sql += " AND subject = @subject";
        cmd.Parameters.AddWithValue("@subject", subject);
    }
    sql += " ORDER BY grade ASC, id ASC";
    cmd.CommandText = sql;

    using var reader = cmd.ExecuteReader();
    var list = new List<object>();
    while (reader.Read())
    {
        list.Add(new
        {
            Id = reader.GetInt64(0),
            Title = reader.GetString(1),
            Subject = reader.GetString(2),
            Grade = reader.GetInt32(3),
            CoverColor = reader.GetString(4),
            Icon = reader.GetString(5),
            Description = reader.IsDBNull(6) ? "" : reader.GetString(6),
            PagesCount = reader.GetInt32(7),
            PdfUrl = reader.IsDBNull(8) ? "" : reader.GetString(8)
        });
    }
    return Results.Ok(list);
});

// Add Book (Teacher / Admin)
app.MapPost("/api/books", (BookDto book) =>
{
    using var conn = new SqliteConnection(connString);
    conn.Open();

    using var cmd = conn.CreateCommand();
    cmd.CommandText = @"INSERT INTO books (title, subject, grade, cover_color, icon, description, pages_count, pdf_url) 
                        VALUES (@title, @subject, @grade, @cover, @icon, @desc, @pages, @url);
                        SELECT last_insert_rowid();";
    cmd.Parameters.AddWithValue("@title", book.Title);
    cmd.Parameters.AddWithValue("@subject", book.Subject);
    cmd.Parameters.AddWithValue("@grade", book.Grade);
    cmd.Parameters.AddWithValue("@cover", string.IsNullOrEmpty(book.CoverColor) ? "from-emerald-400 to-teal-600" : book.CoverColor);
    cmd.Parameters.AddWithValue("@icon", string.IsNullOrEmpty(book.Icon) ? "📚" : book.Icon);
    cmd.Parameters.AddWithValue("@desc", book.Description ?? "");
    cmd.Parameters.AddWithValue("@pages", book.PagesCount > 0 ? book.PagesCount : 120);
    cmd.Parameters.AddWithValue("@url", book.PdfUrl ?? "");

    var newId = (long)cmd.ExecuteScalar()!;
    return Results.Ok(new { success = true, id = newId });
});

// Book Read Event & Rewards
app.MapPost("/api/books/read", (BookReadRequest req) =>
{
    using var conn = new SqliteConnection(connString);
    conn.Open();

    using var cmd = conn.CreateCommand();
    cmd.CommandText = @"INSERT INTO book_reads (student_id, book_id, opened_at, pages_read) 
                        VALUES (@student_id, @book_id, datetime('now'), @pages);
                        UPDATE users SET coins = coins + 5, stars = stars + 1 WHERE id = @student_id;";
    cmd.Parameters.AddWithValue("@student_id", req.StudentId);
    cmd.Parameters.AddWithValue("@book_id", req.BookId);
    cmd.Parameters.AddWithValue("@pages", req.PagesRead > 0 ? req.PagesRead : 1);
    cmd.ExecuteNonQuery();

    return Results.Ok(new { success = true, earnedCoins = 5, earnedStars = 1 });
});

// Events & Contests (Tadbirlar, Musobaqalar)
app.MapGet("/api/events", () =>
{
    using var conn = new SqliteConnection(connString);
    conn.Open();

    using var cmd = conn.CreateCommand();
    cmd.CommandText = "SELECT id, title, type, date, location, description, banner_color, icon, participants_count FROM events ORDER BY date ASC";
    using var reader = cmd.ExecuteReader();
    var list = new List<object>();
    while (reader.Read())
    {
        list.Add(new
        {
            Id = reader.GetInt64(0),
            Title = reader.GetString(1),
            Type = reader.GetString(2),
            Date = reader.GetString(3),
            Location = reader.GetString(4),
            Description = reader.GetString(5),
            BannerColor = reader.GetString(6),
            Icon = reader.GetString(7),
            ParticipantsCount = reader.GetInt32(8)
        });
    }
    return Results.Ok(list);
});

// Create Event
app.MapPost("/api/events", (EventDto ev) =>
{
    using var conn = new SqliteConnection(connString);
    conn.Open();

    using var cmd = conn.CreateCommand();
    cmd.CommandText = @"INSERT INTO events (title, type, date, location, description, banner_color, icon) 
                        VALUES (@title, @type, @date, @location, @desc, @banner, @icon);
                        SELECT last_insert_rowid();";
    cmd.Parameters.AddWithValue("@title", ev.Title);
    cmd.Parameters.AddWithValue("@type", ev.Type);
    cmd.Parameters.AddWithValue("@date", ev.Date);
    cmd.Parameters.AddWithValue("@location", ev.Location);
    cmd.Parameters.AddWithValue("@desc", ev.Description ?? "");
    cmd.Parameters.AddWithValue("@banner", string.IsNullOrEmpty(ev.BannerColor) ? "from-purple-500 to-indigo-600" : ev.BannerColor);
    cmd.Parameters.AddWithValue("@icon", string.IsNullOrEmpty(ev.Icon) ? "🎉" : ev.Icon);

    var newId = (long)cmd.ExecuteScalar()!;
    return Results.Ok(new { success = true, id = newId });
});

// Premium Courses (To'garaklar, Qo'shimcha kurslar)
app.MapGet("/api/courses", () =>
{
    using var conn = new SqliteConnection(connString);
    conn.Open();

    using var cmd = conn.CreateCommand();
    cmd.CommandText = "SELECT id, title, teacher_name, category, price, rating, lessons_count, icon, badge, description, is_premium FROM courses ORDER BY id ASC";
    using var reader = cmd.ExecuteReader();
    var list = new List<object>();
    while (reader.Read())
    {
        list.Add(new
        {
            Id = reader.GetInt64(0),
            Title = reader.GetString(1),
            TeacherName = reader.GetString(2),
            Category = reader.GetString(3),
            Price = reader.GetString(4),
            Rating = reader.GetDouble(5),
            LessonsCount = reader.GetInt32(6),
            Icon = reader.GetString(7),
            Badge = reader.GetString(8),
            Description = reader.GetString(9),
            IsPremium = reader.GetInt32(10) == 1
        });
    }
    return Results.Ok(list);
});

// Create Course
app.MapPost("/api/courses", (CourseDto c) =>
{
    using var conn = new SqliteConnection(connString);
    conn.Open();

    using var cmd = conn.CreateCommand();
    cmd.CommandText = @"INSERT INTO courses (title, teacher_name, category, price, rating, lessons_count, icon, badge, description, is_premium)
                        VALUES (@title, @teacher, @cat, @price, 5.0, @lessons, @icon, @badge, @desc, @is_premium);
                        SELECT last_insert_rowid();";
    cmd.Parameters.AddWithValue("@title", c.Title);
    cmd.Parameters.AddWithValue("@teacher", c.TeacherName);
    cmd.Parameters.AddWithValue("@cat", c.Category);
    cmd.Parameters.AddWithValue("@price", c.Price ?? "Bepul");
    cmd.Parameters.AddWithValue("@lessons", c.LessonsCount > 0 ? c.LessonsCount : 12);
    cmd.Parameters.AddWithValue("@icon", string.IsNullOrEmpty(c.Icon) ? "🚀" : c.Icon);
    cmd.Parameters.AddWithValue("@badge", string.IsNullOrEmpty(c.Badge) ? "Yangi" : c.Badge);
    cmd.Parameters.AddWithValue("@desc", c.Description ?? "");
    cmd.Parameters.AddWithValue("@is_premium", c.IsPremium ? 1 : 0);

    var newId = (long)cmd.ExecuteScalar()!;
    return Results.Ok(new { success = true, id = newId });
});

// Students List & Leaderboard
app.MapGet("/api/students", () =>
{
    using var conn = new SqliteConnection(connString);
    conn.Open();

    using var cmd = conn.CreateCommand();
    cmd.CommandText = @"SELECT u.id, u.name, u.grade, u.avatar, u.coins, u.stars, 
                        COUNT(b.id) as read_count 
                        FROM users u 
                        LEFT JOIN book_reads b ON u.id = b.student_id 
                        WHERE u.role = 'student' 
                        GROUP BY u.id 
                        ORDER BY u.stars DESC, u.coins DESC";
    using var reader = cmd.ExecuteReader();
    var list = new List<object>();
    while (reader.Read())
    {
        list.Add(new
        {
            Id = reader.GetInt64(0),
            Name = reader.GetString(1),
            Grade = reader.GetInt32(2),
            Avatar = reader.GetString(3),
            Coins = reader.GetInt32(4),
            Stars = reader.GetInt32(5),
            ReadCount = reader.GetInt32(6)
        });
    }
    return Results.Ok(list);
});

// Notifications
app.MapGet("/api/notifications", (long? studentId) =>
{
    using var conn = new SqliteConnection(connString);
    conn.Open();

    using var cmd = conn.CreateCommand();
    cmd.CommandText = "SELECT id, title, message, date, type, is_read FROM notifications ORDER BY id DESC LIMIT 20";
    using var reader = cmd.ExecuteReader();
    var list = new List<object>();
    while (reader.Read())
    {
        list.Add(new
        {
            Id = reader.GetInt64(0),
            Title = reader.GetString(1),
            Message = reader.GetString(2),
            Date = reader.GetString(3),
            Type = reader.GetString(4),
            IsRead = reader.GetInt32(5) == 1
        });
    }
    return Results.Ok(list);
});

app.MapPost("/api/notifications", (NotificationDto n) =>
{
    using var conn = new SqliteConnection(connString);
    conn.Open();

    using var cmd = conn.CreateCommand();
    cmd.CommandText = @"INSERT INTO notifications (title, message, date, type, is_read) 
                        VALUES (@title, @message, datetime('now'), @type, 0);";
    cmd.Parameters.AddWithValue("@title", n.Title);
    cmd.Parameters.AddWithValue("@message", n.Message);
    cmd.Parameters.AddWithValue("@type", string.IsNullOrEmpty(n.Type) ? "info" : n.Type);
    cmd.ExecuteNonQuery();

    return Results.Ok(new { success = true });
});

// App Startup
Console.WriteLine("=================================================");
Console.WriteLine("🚀 Smart Desk Dunya (1-4 Sinflar) Platformasi!");
Console.WriteLine("🌐 Manzil: http://localhost:5000");
Console.WriteLine("=================================================");

app.Run("http://localhost:5000");

// ================= DATABASE INITIALIZER =================
void InitDatabase(string connectionString)
{
    using var conn = new SqliteConnection(connectionString);
    conn.Open();

    using var cmd = conn.CreateCommand();
    cmd.CommandText = @"
        CREATE TABLE IF NOT EXISTS users (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL,
            pin TEXT NOT NULL,
            role TEXT NOT NULL DEFAULT 'student',
            grade INTEGER DEFAULT 1,
            avatar TEXT DEFAULT '🦁',
            coins INTEGER DEFAULT 50,
            stars INTEGER DEFAULT 5
        );

        CREATE TABLE IF NOT EXISTS books (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            title TEXT NOT NULL,
            subject TEXT NOT NULL,
            grade INTEGER NOT NULL,
            cover_color TEXT NOT NULL,
            icon TEXT NOT NULL,
            description TEXT,
            pages_count INTEGER DEFAULT 120,
            pdf_url TEXT
        );

        CREATE TABLE IF NOT EXISTS book_reads (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            student_id INTEGER NOT NULL,
            book_id INTEGER NOT NULL,
            opened_at TEXT NOT NULL,
            pages_read INTEGER DEFAULT 1
        );

        CREATE TABLE IF NOT EXISTS events (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            title TEXT NOT NULL,
            type TEXT NOT NULL,
            date TEXT NOT NULL,
            location TEXT NOT NULL,
            description TEXT,
            banner_color TEXT NOT NULL,
            icon TEXT NOT NULL,
            participants_count INTEGER DEFAULT 0
        );

        CREATE TABLE IF NOT EXISTS courses (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            title TEXT NOT NULL,
            teacher_name TEXT NOT NULL,
            category TEXT NOT NULL,
            price TEXT NOT NULL,
            rating REAL DEFAULT 5.0,
            lessons_count INTEGER DEFAULT 12,
            icon TEXT NOT NULL,
            badge TEXT NOT NULL,
            description TEXT,
            is_premium INTEGER DEFAULT 1
        );

        CREATE TABLE IF NOT EXISTS notifications (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            title TEXT NOT NULL,
            message TEXT NOT NULL,
            date TEXT NOT NULL,
            type TEXT DEFAULT 'info',
            is_read INTEGER DEFAULT 0
        );
    ";
    cmd.ExecuteNonQuery();

    // Check if initial users exist
    cmd.CommandText = "SELECT COUNT(*) FROM users";
    long count = (long)cmd.ExecuteScalar()!;
    if (count == 0)
    {
        // Seed Users
        cmd.CommandText = @"
            INSERT INTO users (name, pin, role, grade, avatar, coins, stars) VALUES
            ('Ali Valiyev', '1111', 'student', 1, '🦁', 120, 15),
            ('Madina Karimova', '2222', 'student', 2, '🦄', 190, 24),
            ('Jasur Alimov', '3333', 'student', 3, '🚀', 80, 9),
            ('Zuhra Qosimova', '4444', 'student', 4, '🌸', 210, 30),
            ('Ustoz Nilufar', '7777', 'teacher', 0, '👩‍🏫', 500, 100);
        ";
        cmd.ExecuteNonQuery();

        // Seed 1-4 Grade Books
        cmd.CommandText = @"
            INSERT INTO books (title, subject, grade, cover_color, icon, description, pages_count, pdf_url) VALUES
            ('Alifbe', 'Ona tili', 1, 'from-amber-400 to-orange-500', '🔤', '1-sinf o''quvchilari uchun harflar, so''zlar va rasmli ertaklar', 112, ''),
            ('Matematika 1-qism', 'Matematika', 1, 'from-blue-400 to-indigo-600', '🔢', 'Raqamlar, oddiy qo''shish va ayirish mashqlari', 128, ''),
            ('Tabiiy fan (Science)', 'Tabiiy fan', 1, 'from-emerald-400 to-green-600', '🌱', 'Olamni o''rganamiz: tabiat, o''simliklar va hayvonlar', 96, ''),
            ('O''qish kitobi', 'Adabiyot', 2, 'from-rose-400 to-pink-600', '📖', 'Qiziqarli ertaklar, she''rlar va hikoyalar to''plami', 144, ''),
            ('Matematika 2-sinf', 'Matematika', 2, 'from-cyan-400 to-blue-600', '📐', 'Ko''paytirish jadvali, geometrik shakllar va masalalar', 160, ''),
            ('Ingliz tili (Kids English)', 'Chet tili', 2, 'from-violet-400 to-purple-600', '🇬🇧', 'Ranglar, oila a''zolari va jonivorlar ingliz tilida', 104, ''),
            ('Matematika 3-sinf', 'Matematika', 3, 'from-sky-500 to-blue-700', '🧮', 'Ko''p xonali sonlar, amallar va mantiqiy jumboqlar', 176, ''),
            ('Ona tili va Savodxonlik', 'Ona tili', 3, 'from-amber-500 to-red-500', '✍️', 'Imlo qoidalari, chiroyli yozuv va nutq o''stirish', 152, ''),
            ('Informatika va Raqamli olam', 'IT & Texnologiya', 4, 'from-indigo-500 to-purple-700', '💻', 'Smart Desk plansheti, kompyuter savodxonligi va algoritmlar', 120, ''),
            ('Tarixdan hikoyalar', 'Tarix', 4, 'from-yellow-500 to-amber-700', '🏛️', 'Buyuk ajdodlarimiz: Amir Temur, Beruniy, Ibn Sino', 136, '');
        ";
        cmd.ExecuteNonQuery();

        // Seed Events (Tadbirlar)
        cmd.CommandText = @"
            INSERT INTO events (title, type, date, location, description, banner_color, icon, participants_count) VALUES
            ('Bilimdonlar Bellashuvi - 2026', 'Musobaqa', '2026-12-05', 'Maktab Faollar Zali', '1-4 sinf o''quvchilari o''rtasida matematika va tezkor topqirlik bellashuvi!', 'from-amber-500 to-orange-600', '🏆', 36),
            ('Ertaklar Olamiga Sayohat', 'Tadbir', '2026-12-10', 'Smart Kutubxona', 'Teatrlashtirilgan ertak qahramonlari chiqishlari va ijodiy rasmlar ko''rgazmasi', 'from-pink-500 to-rose-600', '🎭', 52),
            ('Kichik Robototexnika Ko''rgazmasi', 'Master-klass', '2026-12-18', 'IT xona (Smart Desk)', 'O''quvchilar qo''lda yasagan robotlar va aqlli o''yinchoqlar ko''rigi', 'from-cyan-500 to-blue-600', '🤖', 28);
        ";
        cmd.ExecuteNonQuery();

        // Seed Premium / To'garak Courses
        cmd.CommandText = @"
            INSERT INTO courses (title, teacher_name, category, price, rating, lessons_count, icon, badge, description, is_premium) VALUES
            ('Mental Arifmetika (Tezkor hisoblash)', 'Ustoz Nilufar', 'Matematika', '150,000 so''m/oy', 4.9, 16, '🧠', 'TOP Kurs', 'Kalkulyatorsiz, tasavvur orqali chaqmoqdek tez qo''shish va ayirish sirlari', 1),
            ('Kichkintoylar uchun Dasturlash (Scratch)', 'Ustoz Azim', 'IT & Robototexnika', '180,000 so''m/oy', 5.0, 20, '🕹️', 'Qiziqarli', 'Rangli bloklar yordamida o''z animatsiya va o''yinlarini yaratish', 1),
            ('Chiroyli Husnixat va Kaligrafiya', 'Ustoz Dilnoza', 'Ijod', 'Bepul (Maktab hisobidan)', 4.8, 12, '✒️', 'Tavsiya etiladi', '1-4 sinflarda harflarni tekis, ravon va go''zal yozish san''ati', 0),
            ('Ingliz tili: Speak Smart Kids', 'Ustoz Madina', 'Til o''rganish', '160,000 so''m/oy', 4.9, 24, '🗣️', 'Yangi', 'O''yinlar, multfilmlar va qo''shiqlar orqali ravon gapirish', 1);
        ";
        cmd.ExecuteNonQuery();

        // Seed Notifications
        cmd.CommandText = @"
            INSERT INTO notifications (title, message, date, type, is_read) VALUES
            ('Xush kelibsiz!', 'Smart Desk planshetingiz orqali maktab darsliklarini uydan olib kelmasdan bemalol o''qishingiz mumkin!', 'Bugun', 'welcome', 0),
            ('Yangi tadbir e''lon qilindi', '5-dekabr kuni Bilimdonlar Bellashuvi bo''lib o''tadi. Qatnashish uchun ustozingizga murojaat qiling.', 'Kecha', 'event', 0),
            ('Haftalik ballar hisoblandi', 'Faol kitob o''qigan o''quvchilarga 20 tadan qo''shimcha oltin tanga (Coins) berildi!', '2 kun oldin', 'reward', 0);
        ";
        cmd.ExecuteNonQuery();
    }
}

// Request & DTO Records
record LoginRequest(string? Name, string? Pin);
record BookDto(string Title, string Subject, int Grade, string? CoverColor, string? Icon, string? Description, int PagesCount, string? PdfUrl);
record BookReadRequest(long StudentId, long BookId, int PagesRead);
record EventDto(string Title, string Type, string Date, string Location, string? Description, string? BannerColor, string? Icon);
record CourseDto(string Title, string TeacherName, string Category, string? Price, int LessonsCount, string? Icon, string? Badge, string? Description, bool IsPremium);
record NotificationDto(string Title, string Message, string? Type);
