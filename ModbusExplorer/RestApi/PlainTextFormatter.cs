using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Formatters;

namespace ModbusExplorer.RestApi;

public class PlainTextFormatter : IInputFormatter
{
    public bool CanRead(InputFormatterContext context) => 
        context.HttpContext.Request.ContentType?.Contains("text/plain", System.StringComparison.OrdinalIgnoreCase) ?? false;

    public Task<InputFormatterResult> ReadAsync(InputFormatterContext context)
    {
        using var reader = new StreamReader(context.HttpContext.Request.Body);
        var result = reader.ReadToEndAsync();
        return Task.FromResult(InputFormatterResult.Success(result.Result));
    }
}