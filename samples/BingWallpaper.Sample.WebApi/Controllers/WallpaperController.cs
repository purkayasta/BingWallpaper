using Microsoft.AspNetCore.Mvc;

namespace BingWallpaper.Sample.WebApi.Controllers;

[ApiController]
[Route("[controller]")]
public class WallpaperController(IBingWallpaperService service) : ControllerBase
{
    [HttpGet(Name = "GetBingWallpaper")]
    public async Task<IActionResult> Get(
        int count = 8,
        WallpaperMarket market = WallpaperMarket.UnitedStates,
        CancellationToken cancellationToken = default)
    {
        var result = await service.GetWallpapersAsync(WallpaperSource.Bing, count, market, cancellationToken);

        if (result.IsSuccess)
            return Ok(result.Value);

        var status = result.Error.Kind switch
        {
            ErrorKind.InvalidArgument => StatusCodes.Status400BadRequest,
            ErrorKind.Timeout => StatusCodes.Status504GatewayTimeout,
            _ => StatusCodes.Status502BadGateway,
        };

        return Problem(result.Error.Message, statusCode: status, title: result.Error.Kind.ToStr());
    }

    [HttpGet("markets")]
    public IActionResult Markets()
        => Ok(WallpaperMarket.ToList().Select(market => new { market.Value, market.Name, Code = market.Value.GetCode() }));
}
