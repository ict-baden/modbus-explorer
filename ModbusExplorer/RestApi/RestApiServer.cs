using System;
using System.Threading.Tasks;
using IctBaden.Framework.Logging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ModbusExplorer.RestApi;

/// <summary>
/// Provides the ModbusExplorer REST-API
/// </summary>
public sealed class RestApiServer : IDisposable
{
    private readonly ILogger _logger;
    private readonly IHost _host;
    private Task? _api;

    /// <summary>
    /// Constructs a REST-API server 
    /// </summary>
    /// <param name="logger">Logger to be used</param>
    /// <param name="port">IP port to listen on</param>
    /// <param name="publicReachable">Allows public/local only hosting</param>
    public RestApiServer(ILogger logger, int port, bool publicReachable)
    {
        _logger = logger;

        var endpoint = publicReachable ? "*" : "localhost";

        _host = Host.CreateDefaultBuilder()
            .ConfigureLogging(logging =>
            {
                logging.ClearProviders();
#pragma warning disable IDISP001
                var tronLoggerProvider = new TronLoggerProvider(Logger.GetLogConfiguration(LogLevel.Warning));
#pragma warning restore IDISP001
                logging.AddProvider(tronLoggerProvider);
                logging.AddConsole();
                logging.SetMinimumLevel(LogLevel.Warning);
            })
            .ConfigureServices(services =>
            {
                services.AddSingleton(_logger);
                services.AddSingleton(this);
            })
            .ConfigureWebHostDefaults(webBuilder =>
            {
                webBuilder.UseSockets();
                webBuilder.UseUrls($"http://{endpoint}:{port}");
                webBuilder.UseStartup<Startup>();
            })
            .Build();
    }

    /// <summary>
    /// Starts the API
    /// </summary>
    public void Start()
    {
        _api = _host.RunAsync();
    }

    /// <summary>
    /// Terminates the API
    /// </summary>
    public void Dispose()
    {
        try
        {
            _logger.LogTrace("Terminate RestApi");
            _host.StopAsync().Wait();
            _host.WaitForShutdown();
            _api?.Wait(100);
        }
        catch
        {
            // ignore
        }
    }

}