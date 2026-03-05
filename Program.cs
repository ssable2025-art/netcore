using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// ❌ INTENTIONALLY VULNERABLE: SQL injection via string concatenation
app.MapGet("/users", async (HttpContext ctx) =>
{
    var name = ctx.Request.Query["name"].ToString(); // untrusted input

    // Point this to a local test DB (e.g., a dev SQL Server instance)
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Server=localhost;Database=TestDb;Trusted_Connection=True;TrustServerCertificate=True";

    await using var conn = new SqlConnection(connectionString);
    await conn.OpenAsync();

    // 🚨 Vulnerable query (DO NOT USE IN REAL CODE)
    var sql = $"SELECT Id, Name, Email FROM dbo.Users WHERE Name = '{name}'";

    await using var cmd = new SqlCommand(sql, conn);
    await using var reader = await cmd.ExecuteReaderAsync();

    var results = new List<object>();
    while (await reader.ReadAsync())
    {
        results.Add(new
        {
            Id = reader.GetInt32(0),
            Name = reader.GetString(1),
            Email = reader.GetString(2)
        });
    }

    return Results.Ok(results);
});


app.Run();
