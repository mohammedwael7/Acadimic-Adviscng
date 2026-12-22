using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.AcademicCalendar;

public enum ResultType
{
    Midterm,
    Coursework,
    Final,
    SemesterGpa,
    CumulativeGpa,
}

/// <summary>Whether one type of result is visible to students. Entering a grade does not publish it.</summary>
public sealed class GradePublication
{
    private GradePublication() { }

    /// <param name="semesterId">The semester whose results are controlled.</param>
    /// <param name="resultType">The type of result.</param>
    /// <param name="programId">Null means every program.</param>
    public GradePublication(int semesterId, ResultType resultType, int? programId = null)
    {
        SemesterId = semesterId;
        ResultType = resultType;
        ProgramId = programId;
    }

    public int PublicationId { get; private set; }
    public int SemesterId { get; private set; }
    public int? ProgramId { get; private set; }
    public ResultType ResultType { get; private set; }
    public bool IsPublished { get; private set; }
    public DateTime? PublishedAt { get; private set; }

    /// <summary>Whoever published the result or withdrew its publication last.</summary>
    public int? PublishedByUserId { get; private set; }

    public void Publish(int byUserId, DateTime now)
    {
        IsPublished = true;
        PublishedAt = Guard.Utc(now, nameof(now));
        PublishedByUserId = byUserId;
    }

    public void Unpublish(int byUserId)
    {
        IsPublished = false;
        PublishedAt = null;
        PublishedByUserId = byUserId;
    }
}
