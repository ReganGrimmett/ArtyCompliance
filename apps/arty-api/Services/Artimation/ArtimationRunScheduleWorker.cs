using Arty.Api.Data.Tenant.Artimation;

namespace Arty.Api.Services.Artimation;

// Production adapter over the bounded durable sweep; no HTTP context, credential or human JWT.
internal sealed class ArtimationRunScheduleWorker(IServiceScopeFactory scopes,ArtimationRunScheduleWorkerOptions options,
    ILogger<ArtimationRunScheduleWorker> logger):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        options.RequireValid();
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(options.InitialDelaySeconds),stoppingToken);
            while(!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await using var scope=scopes.CreateAsyncScope();
                    var result=await scope.ServiceProvider.GetRequiredService<ArtimationRunScheduleSweepService>().SweepAsync(stoppingToken);
                    if(result.Unavailable>0)logger.LogWarning("Schedule sweep has {UnavailableCount} unavailable observations.",result.Unavailable);
                }
                catch(OperationCanceledException)when(stoppingToken.IsCancellationRequested){break;}
                catch(Exception){logger.LogWarning("Bounded schedule sweep is unavailable; durable claims remain recoverable.");}
                // The bounded batch sweep runs sequentially after scheduling, using independent canonical scopes.
                try
                {
                    await using var batchScope=scopes.CreateAsyncScope();
                    await batchScope.ServiceProvider.GetRequiredService<ArtimationRunBatchService>().SweepAsync(options,stoppingToken);
                }
                catch(OperationCanceledException)when(stoppingToken.IsCancellationRequested){break;}
                catch(Exception){logger.LogWarning("Bounded batch sweep is unavailable; independent child history remains recoverable.");}
                await Task.Delay(TimeSpan.FromSeconds(options.IntervalSeconds),stoppingToken);
            }
        }
        catch(OperationCanceledException)when(stoppingToken.IsCancellationRequested){}
    }
}