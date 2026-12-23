using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Events;

namespace WorkPermit.Infrastructure.Logging;

public static class SerilogConfiguration
{
    public static LoggerConfiguration ConfigureWorkPermitLogging(
        this LoggerConfiguration loggerConfiguration,
        IConfiguration configuration)
    {
        var options = new LoggingOptions();
        configuration.GetSection(LoggingOptions.SectionName).Bind(options);

        var logPath = Path.Combine(options.Directory, "workpermit-.json");

        return loggerConfiguration
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Destructure.With<SensitiveDataDestructuringPolicy>()
            .WriteTo.Console(new WorkPermitJsonFormatter())
            .WriteTo.File(
                formatter: new WorkPermitJsonFormatter(),
                path: logPath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: options.RetainedFileCountLimit,
                shared: true);
    }
}
