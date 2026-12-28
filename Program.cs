using Microsoft.EntityFrameworkCore;
using MikesLog.Contracts;
using MikesLog.Data;
using MikesLog.Models;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
}

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => "Hello World!");

app.MapGet("/users", async (AppDbContext db, CancellationToken ct) =>
    await db.Users.ToListAsync(ct));

app.MapGet("/users/{id:int}", async (int id, AppDbContext db, CancellationToken ct) =>
{
    var user = await db.Users.FirstOrDefaultAsync(x => x.Id == id, ct);
    if (user == null)
    {
        return Results.NotFound($"Cannot find user with id={id}");
    }

    return Results.Ok(user);
});

app.MapPost("/users", async (CreateUserRequest request, AppDbContext db, CancellationToken ct) =>
{
    var user = new User
    {
        Name = request.Name,
        Email = request.Email
    };

    db.Users.Add(user);
    await db.SaveChangesAsync(ct);

    return Results.Created($"/users/{user.Id}", user);
});

app.MapPut("/users/{id:int}", async (int id, UpdateUserRequest request, AppDbContext db, CancellationToken ct) =>
{
    var user = await db.Users.FirstOrDefaultAsync(x => x.Id == id, ct);
    if (user == null)
    {
        return Results.NotFound($"Cannot find user with id={id}");
    }

    user.Name = request.Name;
    user.Email = request.Email;

    await db.SaveChangesAsync(ct);

    return Results.Ok(user);
});

app.MapDelete("/users/{id:int}", async (int id, AppDbContext db, CancellationToken ct) =>
{
    var user = await db.Users.FirstOrDefaultAsync(x => x.Id == id, ct);
    if (user == null)
    {
        return Results.NotFound($"Cannot find user with id={id}");
    }

    db.Users.Remove(user);

    await db.SaveChangesAsync(ct);

    return Results.NoContent();
});

app.Run();
