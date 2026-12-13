using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Common.Utils;
using ServerInfinite.Handlers.Upload;
using ServerInfinite.Models.Cards;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Handlers.UI.Card;

public record GetScreenshotsQuery(CardAuthorizationRequest Card) : IRequest<List<GameScreenshot>?>;
public record OpenScreenshotFolderCommand(CardAuthorizationRequest Card) : IRequest<bool>;

public class ScreenshotHandlers(ServerDbContext context) :
    IRequestHandler<GetScreenshotsQuery, List<GameScreenshot>?>,
    IRequestHandler<OpenScreenshotFolderCommand, bool>
{
    private IQueryable<CardProfile> FindCard(CardAuthorizationRequest card) =>
        context.CardProfiles.Where(c => c.AccessCode == card.AccessCode && c.ChipId == card.ChipId);

    public async Task<List<GameScreenshot>?> Handle(GetScreenshotsQuery request, CancellationToken token)
    {
        var card = await FindCard(request.Card)
            .Select(c => new { Files = c.UploadImages.Select(image => image.Filename).ToList() })
            .FirstOrDefaultAsync(token);
        if (card is null) return null;

        var directory = new DirectoryInfo(UploadImageCommandHandler.ImageDirectory);
        if (!directory.Exists || card.Files.Count == 0) return [];

        var names = card.Files.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return directory.EnumerateFiles("*.jpg")
            .Where(file => names.Contains(file.Name) && !file.Attributes.HasFlag(FileAttributes.ReparsePoint))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .ThenBy(file => file.Name)
            .Select(file => new GameScreenshot($"uploadimage/{Uri.EscapeDataString(file.Name)}", file.LastWriteTimeUtc))
            .ToList();
    }

    public async Task<bool> Handle(OpenScreenshotFolderCommand request, CancellationToken token)
    {
        if (!await FindCard(request.Card).AnyAsync(token)) return false;

        var directory = Directory.CreateDirectory(UploadImageCommandHandler.ImageDirectory);
        await ExplorerFolder.OpenAsync(directory.FullName, token);
        return true;
    }
}
