using System.Reflection;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.Identity;

namespace AcademicAdvising.Domain.UnitTests;

internal static class Support
{
    public static readonly DateTime Now = new(2026, 9, 20, 8, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 9, 20);

    /// <summary>Fails unless the action is refused with this exact error code.</summary>
    public static void AssertRefused(string code, Action action) =>
        Assert.Equal(code, Assert.Throws<DomainException>(action).Code);

    public static User NewStudentUser() => User.CreateStudent("student@test.edu", "hash", "طالب", Now);

    public static User NewStaff(RoleName role = RoleName.AcademicAdvisor) =>
        User.CreateStaff("staff@test.edu", "hash", "مرشد", role, Now);

    /// <summary>The grade scale is reference data that only the seed creates, so it has no public constructor.</summary>
    public static GradeScale Grade(string letter, decimal minPoints = 0, decimal maxPoints = 0,
        int? minPct = null, int? maxPct = null)
    {
        var grade = (GradeScale)Activator.CreateInstance(typeof(GradeScale), nonPublic: true)!;
        Set(nameof(GradeScale.GradeLetter), letter);
        Set(nameof(GradeScale.MinPoints), minPoints);
        Set(nameof(GradeScale.MaxPoints), maxPoints);
        Set(nameof(GradeScale.MinPct), (decimal?)minPct);
        Set(nameof(GradeScale.MaxPct), (decimal?)maxPct);
        Set(nameof(GradeScale.IsPassing), minPct is not null);
        return grade;

        void Set(string property, object? value) => typeof(GradeScale)
            .GetProperty(property, BindingFlags.Instance | BindingFlags.Public)!.SetValue(grade, value);
    }
}
