using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Handlers.UI.Card;

public record PostCardAuthorizationCommand(CardAuthorizationRequest Request) : IRequest<BasicResponse>;

public class PostCardAuthorizationCommandHandler : IRequestHandler<PostCardAuthorizationCommand, BasicResponse>
{
    readonly ILogger _logger;
    readonly ServerDbContext _context;

    public PostCardAuthorizationCommandHandler(ILogger<PostCardAuthorizationCommandHandler> logger, ServerDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public async Task<BasicResponse> Handle(PostCardAuthorizationCommand request, CancellationToken cancellationToken)
    {
        var chipId = (request.Request.ChipId ?? string.Empty).Trim();
        var accessCode = (request.Request.AccessCode ?? string.Empty).Trim();

        if (string.IsNullOrEmpty(chipId) || string.IsNullOrEmpty(accessCode))
            return new BasicResponse { Success = false };

        var query = _context.CardProfiles
            .AsNoTracking()
            .Where(x => !x.IsNewCard);

        if (request.Request.CardId > 0)
            query = query.Where(x => x.Id == request.Request.CardId);

        var cardProfile = await query
            .FirstOrDefaultAsync(x => x.ChipId == chipId && x.AccessCode == accessCode, cancellationToken);

        return new BasicResponse { Success = cardProfile is not null };
    }
}
