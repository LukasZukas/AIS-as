using System.ComponentModel.DataAnnotations;

namespace AISas.Api.tables;

public class Module
{
    public int Id { get; set; }
    [MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(20)]  public string Code { get; set; } = "";
    [MaxLength(1000)] public string? Description { get; set; }
    public int Credits { get; set; }
    /// <summary>The lecturer who teaches the module. Only they (and admins) may manage its students and grades.</summary>
    public int? LecturerId { get; set; }
    public User? Lecturer { get; set; }
    public List<Enrollment> Enrollments { get; set; } = new();
}

public class Student
{
    public int Id { get; set; }
    [MaxLength(100)] public string FirstName { get; set; } = "";
    [MaxLength(100)] public string LastName { get; set; } = "";
    [MaxLength(200)] public string Email { get; set; } = "";
    /// <summary>Parent accounts that may view this student's modules and grades.</summary>
    public List<StudentParent> Parents { get; set; } = new();
    public List<Enrollment> Enrollments { get; set; } = new();
}

public class Enrollment
{
    public int Id { get; set; }
    public int ModuleId { get; set; }
    public Module Module { get; set; } = null!;
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public List<Grade> Grades { get; set; } = new();
}

public class Grade
{
    public int Id { get; set; }
    public int Value { get; set; }
    public DateTime Date { get; set; }
    [MaxLength(500)] public string? Comment { get; set; }
    /// <summary>The user who entered or last changed the grade.</summary>
    public int? CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }
    public int EnrollmentId { get; set; }
    public Enrollment Enrollment { get; set; } = null!;
}

/// <summary>A login account. Not a domain object: it only controls who may do what.</summary>
public class User
{
    public int Id { get; set; }
    [MaxLength(200)] public string Email { get; set; } = "";
    [MaxLength(500)] public string PasswordHash { get; set; } = "";
    [MaxLength(20)] public string Role { get; set; } = Roles.Parent;
    public DateTime CreatedAt { get; set; }

    // --- Two-factor authentication (TOTP, e.g. Google Authenticator) ---
    public bool TwoFactorEnabled { get; set; }
    /// <summary>The TOTP secret, encrypted with AES-GCM. Set by setup, used once enabled.</summary>
    [MaxLength(200)] public string? TwoFactorSecret { get; set; }
    /// <summary>Time step of the last accepted code, so a code cannot be used twice.</summary>
    public long? TwoFactorLastUsedStep { get; set; }
    public int TwoFactorFailedCount { get; set; }
    public DateTime? TwoFactorLockoutEnd { get; set; }

    public List<RefreshToken> RefreshTokens { get; set; } = new();
    /// <summary>For a parent: the students (children) they may view.</summary>
    public List<StudentParent> Children { get; set; } = new();
}

/// <summary>
/// Links a parent account to a student. Many-to-many: a parent may have several children and a
/// student may have two parents. Only an admin can create the link.
/// </summary>
public class StudentParent
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int ParentUserId { get; set; }
    public User ParentUser { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}

/// <summary>The three roles of the system.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Lecturer = "Lecturer";
    public const string Parent = "Parent";

    public static readonly string[] All = [Admin, Lecturer, Parent];
}

/// <summary>
/// A refresh token. Only a SHA-256 hash of the token is stored, so a database leak does not
/// reveal usable tokens. All tokens issued from one login share a SessionId; access tokens carry
/// the same id in their "sid" claim, so revoking the session also invalidates its access tokens.
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid SessionId { get; set; }
    [MaxLength(64)] public string TokenHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    /// <summary>Set when the token was used and exchanged for a new one (rotation).</summary>
    public DateTime? ReplacedAt { get; set; }
}
