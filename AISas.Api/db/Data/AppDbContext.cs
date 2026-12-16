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
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<StudentParent> StudentParents => Set<StudentParent>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Module>().HasIndex(m => m.Code).IsUnique();
        b.Entity<Student>().HasIndex(s => s.Email).IsUnique();
        b.Entity<Enrollment>().HasIndex(e => new { e.ModuleId, e.StudentId }).IsUnique();

        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<RefreshToken>().HasIndex(t => t.TokenHash).IsUnique();
        b.Entity<RefreshToken>().HasIndex(t => t.SessionId);

        // Deleting a user must not delete modules, students or grades: just clear the link.
        b.Entity<Module>().HasOne(m => m.Lecturer).WithMany()
            .HasForeignKey(m => m.LecturerId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<StudentParent>().HasKey(sp => new { sp.StudentId, sp.ParentUserId });
        b.Entity<StudentParent>().HasOne(sp => sp.Student).WithMany(s => s.Parents)
            .HasForeignKey(sp => sp.StudentId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<StudentParent>().HasOne(sp => sp.ParentUser).WithMany(u => u.Children)
            .HasForeignKey(sp => sp.ParentUserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Grade>().HasOne(g => g.CreatedByUser).WithMany()
            .HasForeignKey(g => g.CreatedByUserId).OnDelete(DeleteBehavior.SetNull);
    }
}
