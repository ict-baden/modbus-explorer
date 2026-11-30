using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace ModbusExplorer.RestApi;

[ApiController]
[Route("items")]
public class ItemsController : ControllerBase
{
    // ReSharper disable once NotAccessedField.Local
    private readonly ILogger _logger;

    /// <inheritdoc />
    public ItemsController(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Returns Modbus items information
    /// </summary>
    /// <returns></returns>
    [HttpGet]
    public ActionResult GetAllItems()
    {
        var explorer = Program.Explorer;
        if (explorer == null) return Conflict();

        var result = explorer.GetAllItems();
        return Ok(result);
    }
    
    /// <summary>
    /// Returns Modbus item information
    /// </summary>
    /// <returns></returns>
    [HttpGet]
    [Route("{nameOrId}")]
    public ActionResult GetItem([FromRoute] string nameOrId)
    {
        var explorer = Program.Explorer;
        if (explorer == null) return Conflict();

        var result = explorer.GetItemValue(nameOrId);

        return result.Success
            ? Ok(result.Data)
            : NotFound();
    }
    
    /// <summary>
    /// Returns Modbus item value
    /// </summary>
    /// <returns></returns>
    [HttpGet]
    [Route("{nameOrId}/value")]
    public ActionResult GetItemValue([FromRoute] string nameOrId)
    {
        var explorer = Program.Explorer;
        if (explorer == null) return Conflict();

        var result = explorer.GetItemValue(nameOrId);

        return result.Success
            ? Ok(result.Data.CurrentValue)
            : NotFound();
    }
    
    /// <summary>
    /// Set Modbus item value
    /// </summary>
    /// <returns></returns>
    [HttpPut]
    [Route("{nameOrId}/value")]
    [Consumes("text/plain")]
    public ActionResult SetItemValue([FromRoute] string nameOrId, [FromBody] string value)
    {
        var explorer = Program.Explorer;
        if (explorer == null) return Conflict();

        var result = explorer.SetItemValue(nameOrId, value);

        return result.Success
            ? Ok(result.Data)
            : NotFound();
    }

    /// <summary>
    /// Set Modbus item value
    /// </summary>
    /// <returns></returns>
    [HttpPut]
    [Route("{nameOrId}")]
    [Consumes("application/json")]
    public ActionResult SetItemValueJson([FromRoute] string nameOrId, [FromBody] ModbusItemModel value)
    {
        var explorer = Program.Explorer;
        if (explorer == null) return Conflict();

        var result = explorer.SetItemValue(nameOrId, value.CurrentValue);

        return result.Success
            ? Ok(result.Data)
            : NotFound();
    }

}
