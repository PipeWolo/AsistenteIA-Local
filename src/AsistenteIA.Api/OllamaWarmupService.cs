using AsistenteIA.Application.Interfaces;

namespace AsistenteIA.Api;

public class OllamaWarmupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OllamaWarmupService> _logger;

    public OllamaWarmupService(IServiceProvider serviceProvider, ILogger<OllamaWarmupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var ollama = scope.ServiceProvider.GetRequiredService<IOllamaClient>();
            await ollama.PrecargarModelosAsync();
            _logger.LogInformation("Modelos de Ollama precargados en memoria.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudieron precargar los modelos (¿Ollama está corriendo?).");
        }
    }
}