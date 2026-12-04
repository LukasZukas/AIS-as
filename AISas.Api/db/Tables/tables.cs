using System.ComponentModel.DataAnnotations;

namespace AISas.Api.tables;

public class Module
{
    public int Id { get; set; }
    [MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(20)]  public string Code { get; set; } = "";
    [MaxLength(1000)] public string? Description { get; set; }
    public int Credits { get; set; }
    public List<Enrollment> Enrollments { get; set; } = new();
}

public class Student
{
    public int Id { get; set; }
    [MaxLength(100)] public string FirstName { get; set; } = "";
    [MaxLength(100)] public string LastName { get; set; } = "";
    [MaxLength(200)] public string Email { get; set; } = "";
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
    public int EnrollmentId { get; set; }
    public Enrollment Enrollment { get; set; } = null!;
}
