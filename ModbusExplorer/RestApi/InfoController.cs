using IctBaden.Framework.Resource;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace ModbusExplorer.RestApi;

/// <summary>
/// Provides API information
/// </summary>
[ApiController]
[Route("/")]
public class InfoController : ControllerBase
{
    // ReSharper disable once NotAccessedField.Local
    private readonly ILogger _logger;

    /// <inheritdoc />
    public InfoController(ILogger logger)
    {
        _logger = logger;
    }
        
    /// <summary>
    /// Provides API information
    /// in different formats
    /// </summary>
    /// <returns></returns>
    [HttpGet]
    public ActionResult GetInfo()
    {
        var version = typeof(Program).Assembly.GetName().Version;

        var text = ResourceLoader.LoadString("ModbusExplorer.RestApi.AppInfo.html");
        if (text == null) return NoContent();

        var content = text.Replace("%AppInfo%", $"v{version}");

        return new ContentResult
        {
            Content = content, 
            ContentType = "text/html"
        };
    }
        
}