using Microsoft.EntityFrameworkCore;
using TickIT.Data;
using TickIT.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<TickITDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

var app = builder.Build();

// Dev seed: categories + a placeholder requester (UserID 1) until login exists.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<TickITDbContext>();

    db.Database.Migrate();

    if (!db.TicketCategories.Any())
    {
        db.TicketCategories.AddRange(
            new TicketCategory { CategoryName = "Hardware" },
            new TicketCategory { CategoryName = "Software" },
            new TicketCategory { CategoryName = "Network" },
            new TicketCategory { CategoryName = "Account Access" },
            new TicketCategory { CategoryName = "Other" });
    }
    if (!db.Users.Any())
    {
        db.Users.Add(new User
        {
            FirstName = "Demo",
            LastName = "User",
            Username = "demo",
            Email = "demo@tickit.local",
            PasswordHash = "n/a",
            ContactNumber = "0000000000",
            Department = "IT",
            Role = "user"
        });
    }
    db.SaveChanges();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Landing}/{id?}")
    .WithStaticAssets();


app.Run();
