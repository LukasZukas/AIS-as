using AISas.Api.tables;
using Microsoft.EntityFrameworkCore;

namespace AisAs.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Module> Modules => Set<Module>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Grade> Grades => Set<Grade>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Module>().HasIndex(m => m.Code).IsUnique();
        b.Entity<Student>().HasIndex(s => s.Email).IsUnique();
        b.Entity<Enrollment>().HasIndex(e => new { e.ModuleId, e.StudentId }).IsUnique();
    }
}
