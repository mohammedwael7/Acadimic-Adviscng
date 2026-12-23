using AcademicAdvising.Domain.Catalog;

namespace AcademicAdvising.Domain.Registration;

/// <summary>A course in a request. Created through <see cref="RegistrationRequest"/>.</summary>
public sealed class RegistrationRequestItem
{
    private RegistrationRequestItem() { }

    internal RegistrationRequestItem(int courseId, int? sourceRecItemId)
    {
        CourseId = courseId;
        SourceRecItemId = sourceRecItemId;
    }

    public int ItemId { get; private set; }
    public int RequestId { get; private set; }
    public int CourseId { get; private set; }
    public int? SourceRecItemId { get; private set; }

    public Course Course { get; private set; } = null!;
}
