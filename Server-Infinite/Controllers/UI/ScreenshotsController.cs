using System.Net;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using ServerInfinite.Handlers.UI.Card;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Controllers.UI;

[ApiController]
[Route("ui/screenshots")]
[Consumes("application/json")]
public class ScreenshotsController(IMediator mediator) : BaseController<ScreenshotsController>
{
    [HttpPost("list")]
    public async Task<ActionResult<GameScreenshots>> List(CardAuthorizationRequest request, CancellationToken token)
    {
        var images = await mediator.Send(new GetScreenshotsQuery(request), token);
        if (images is null) return Unauthorized();
        return new GameScreenshots(images, CanOpenFolder());
    }

    [HttpPost("open-folder")]
    public async Task<IActionResult> OpenFolder(CardAuthorizationRequest request, CancellationToken token)
    {
        if (!CanOpenFolder()) return StatusCode(StatusCodes.Status403Forbidden);
        if (!await mediator.Send(new OpenScreenshotFolderCommand(request), token)) return Unauthorized();
        return NoContent();
    }

    // Explorer opens on the Windows desktop hosting the server.
    private bool CanOpenFolder()
    {
        var connection = HttpContext.Connection;
        var remote = connection.RemoteIpAddress;
        return OperatingSystem.IsWindows() && Environment.UserInteractive && remote is not null &&
               (IPAddress.IsLoopback(remote) || remote.Equals(connection.LocalIpAddress));
    }
}
