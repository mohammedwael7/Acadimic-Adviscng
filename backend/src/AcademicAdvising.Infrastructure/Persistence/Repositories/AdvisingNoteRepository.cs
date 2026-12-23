using AcademicAdvising.Application.Advising;
using AcademicAdvising.Domain.Advising;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class AdvisingNoteRepository(AppDbContext context) : IAdvisingNoteRepository
{
    public async Task<AdvisingPage<NoteView>> ListAsync(
        NoteFilter filter, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var notes = context.AdvisingNotes.Where(n => n.StudentId == filter.StudentId
            && (!filter.VisibleToStudentOnly || n.IsVisibleToStudent)
            && (filter.MeetingId == null || n.MeetingId == filter.MeetingId));
        var total = await notes.CountAsync(cancellationToken);
        var items = await (
            from note in notes
            join advisor in context.Advisors on note.AdvisorId equals advisor.AdvisorId
            orderby note.NoteId descending
            select new NoteView(note.NoteId, note.StudentId, note.AdvisorId, advisor.User.FullNameAr, note.MeetingId,
                note.NoteText, note.IsVisibleToStudent, note.CreatedAt))
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new(items, page, pageSize, total);
    }

    public void Add(AdvisingNote note) => context.AdvisingNotes.Add(note);
}
