using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.AcademicCalendar;

/// <summary>A course offered in one semester.</summary>
public sealed class CourseOffering
{
    private CourseOffering() { }

    public CourseOffering(
        int courseId, int semesterId, int? capacity = null, short? plannedSessions = null,
        bool summerOnlyForRetake = false, string? instructorName = null)
    {
        CourseId = courseId;
        SemesterId = semesterId;
        Change(capacity, plannedSessions, summerOnlyForRetake, instructorName);
    }

    public int OfferingId { get; private set; }
    public int CourseId { get; private set; }
    public int SemesterId { get; private set; }
    public bool IsActive { get; private set; } = true;

    /// <summary>Null means no limit.</summary>
    public int? Capacity { get; private set; }

    /// <summary>Denominator of the 25% absence limit. Used in Phase 2.</summary>
    public short? PlannedSessions { get; private set; }

    public bool SummerOnlyForRetake { get; private set; }
    public string? InstructorName { get; private set; }

    public Course Course { get; private set; } = null!;
    public Semester Semester { get; private set; } = null!;

    /// <summary>Changes everything except the course and the semester. A lower capacity removes nobody.</summary>
    public void Change(int? capacity, short? plannedSessions, bool summerOnlyForRetake, string? instructorName)
    {
        Guard.That(capacity is null or > 0, Guard.InvalidValue, "Capacity must be positive, or null for no limit.");
        Guard.That(plannedSessions is null or > 0, Guard.InvalidValue, "PlannedSessions must be positive or null.");
        Capacity = capacity;
        PlannedSessions = plannedSessions;
        SummerOnlyForRetake = summerOnlyForRetake;
        InstructorName = Guard.Optional(instructorName, 150, nameof(InstructorName));
    }

    public bool HasRoomFor(int registeredCount) => Capacity is null || registeredCount < Capacity;

    public void Deactivate() => IsActive = false;
}
