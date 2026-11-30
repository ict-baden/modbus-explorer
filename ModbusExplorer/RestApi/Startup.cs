using System;
using System.Diagnostics;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

// ReSharper disable UnusedMember.Global

namespace ModbusExplorer.RestApi;

/// <summary>
/// Startup configuration for the API host
/// </summary>
public class Startup
{
    /// <summary>
    /// This method gets called by the runtime. Use this method to add services to the container. 
    /// </summary>
    /// <param name="services"></param>
    public void ConfigureServices(IServiceCollection services)
    {
        try
        {
            services.AddMvc()
                .AddMvcOptions(options =>
                {
                    options.AllowEmptyInputInBodyModelBinding = true;
                    options.InputFormatters.Add(new PlainTextFormatter());
                })
                .AddJsonOptions(jsonOptions =>
                {
                    jsonOptions.JsonSerializerOptions.PropertyNamingPolicy = null;
                    jsonOptions.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
                    jsonOptions.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
                    jsonOptions.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                });
            services.AddControllers();
            
            // Swagger
            //services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "ModbusExplorer API", Version = "v1" });

                // var filePath = Path.Combine(AppContext.BaseDirectory, "ModbusExplorer.xml");
                // c.IncludeXmlComments(filePath);
            });
            
        }
        catch (Exception ex)
        {
            Debugger.Break();
            Trace.TraceError("Exception RestApi Startup: " + ex.Message);
            if (OperatingSystem.IsWindows())
            {
#pragma warning disable CA1416
                EventLog.WriteEntry("ModbusExplorer RestApi", ex.ToString(), EventLogEntryType.Error);
#pragma warning restore CA1416
            }
        }
    }

    /// <summary>
    /// This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
    /// </summary>
    /// <param name="app"></param>
    /// <param name="env"></param>
    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        app.UseRouting();
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });

        // Swagger
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "ModbusExplorer API");
            c.RoutePrefix = "swagger";
        });
            
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });

    }
}