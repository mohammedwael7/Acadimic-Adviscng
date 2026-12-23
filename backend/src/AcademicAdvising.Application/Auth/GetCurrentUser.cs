using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;

namespace AcademicAdvising.Application.Auth;

public sealed record GetCurrentUser;

internal sealed class GetCurrentUserHandler(IRequestContext context, IUserRepository users)
    : IQueryHandler<GetCurrentUser, SignedInUser>
{
    public async Task<Result<SignedInUser>> HandleAsync(GetCurrentUser request, CancellationToken cancellationToken) =>
        await users.GetByIdAsync(context.RequiredUserId(), cancellationToken) is { IsActive: true } user
            ? SignedInUser.From(user)
            : Error.Unauthorized();
}
