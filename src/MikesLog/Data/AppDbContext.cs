using Microsoft.EntityFrameworkCore;
using MikesLog.Models;

namespace MikesLog.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
}