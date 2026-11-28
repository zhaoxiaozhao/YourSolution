using Microsoft.Extensions.Configuration;

namespace YourSolution.BuildingBlocks.Messaging;

public sealed record MessagingOptions
{
    public string Host { get; init; } = "localhost";

    public int Port { get; init; } = 5672;

    public string UserName { get; init; } = "guest";

    public string Password { get; init; } = "guest";

    public string VirtualHost { get; init; } = "/";

    public string Exchange { get; init; } = "yoursolution.events";

    public static MessagingOptions From(IConfiguration configuration)
        => new()
        {
            Host = configuration["RabbitMq:Host"] ?? "localhost",
            Port = int.TryParse(configuration["RabbitMq:Port"], out var port) ? port : 5672,
            UserName = configuration["RabbitMq:UserName"] ?? "guest",
            Password = configuration["RabbitMq:Password"] ?? "guest",
            VirtualHost = configuration["RabbitMq:VirtualHost"] ?? "/",
            Exchange = configuration["RabbitMq:Exchange"] ?? "yoursolution.events"
        };
}
