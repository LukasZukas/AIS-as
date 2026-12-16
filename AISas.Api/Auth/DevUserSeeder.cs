using AisAs.Api.Data;
using AISas.Api.tables;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AISas.Api.Auth;

/// <summary>
/// Creates demo accounts in Development. Done in code rather than in seed.sql because password
/// hashes must be made by the password hasher. Accounts that already exist are left alone.
/// </summary>
public static class DevUserSeeder
{
    public const string DemoPassword = "Password123!";

    // Lecturer e-mail and the codes of the modules they teach.
    private static readonly (string Email, string[] ModuleCodes)[] Lecturers =
    [
        ("lecturer.petraitis@example.test", ["CS101", "CS102", "CS201"]),
        ("lecturer.jonaitiene@example.test", ["DB201", "DB202", "AI201"]),
        ("lecturer.kairys@example.test", ["WEB301", "WEB302", "SEC301"]),
        ("lecturer.vaitkus@example.test", ["CS301", "NET201"]),
        ("lecturer.mazeika@example.test", ["MAT101"])
    ];

    // Parent e-mail and the e-mails of their children (student records from seed.sql).
    private static readonly (string Email, string[] ChildEmails)[] Parents =
    [
        ("andrius.kazlauskas@example.test", ["jonas@example.test", "emilija@example.test"]),
        ("rasa.petrauskiene@example.test", ["ieva@example.test"]),
        ("vida.jankauskiene@example.test", ["mantas@example.test"]),
        ("laima.vaitkiene@example.test", ["greta@example.test"]),
        ("dalia.balciuniene@example.test", ["tomas@example.test"])
    ];

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DevUserSeeder));

        try
        {
            await db.Users.AnyAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Skipping user seeding: the database is not reachable or not migrated.");
            return;
        }

        var created = 0;
        async Task<User> GetOrCreate(string email, string role)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user is not null) return user;
            user = new User { Email = email, Role = role, CreatedAt = DateTime.UtcNow };
            user.PasswordHash = hasher.HashPassword(user, DemoPassword);
            db.Users.Add(user);
            await db.SaveChangesAsync();
            created++;
            return user;
        }

        await GetOrCreate("admin@example.test", Roles.Admin);

        foreach (var (email, codes) in Lecturers)
        {
            var lecturer = await GetOrCreate(email, Roles.Lecturer);
            foreach (var module in await db.Modules.Where(m => codes.Contains(m.Code) && m.LecturerId == null).ToListAsync())
                module.LecturerId = lecturer.Id;
        }

        foreach (var (email, childEmails) in Parents)
        {
            var parent = await GetOrCreate(email, Roles.Parent);
            var children = await db.Students
                .Where(s => childEmails.Contains(s.Email) && !s.Parents.Any(p => p.ParentUserId == parent.Id))
                .ToListAsync();
            foreach (var child in children)
                db.StudentParents.Add(new StudentParent { StudentId = child.Id, ParentUserId = parent.Id, CreatedAt = DateTime.UtcNow });
        }

        await db.SaveChangesAsync();
        if (created > 0)
            logger.LogInformation("Seeded {Count} demo users. Password for all of them: {Password}", created, DemoPassword);
    }
}
