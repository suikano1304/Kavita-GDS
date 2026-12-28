using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Kavita.API.Database;
using Kavita.API.Services;
using Kavita.Models.Entities.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kavita.Services.HostedServices;

// File markers survive restarts without a second database. A new scan replaces
// the generation token, so a worker finishing an older pass cannot drop it.
internal sealed class GdsCoverQueue(string root)
{
    private readonly string _folder = Path.Join(root, "gds-cover-queue");
    private readonly object _gate = new();
    internal record Work(int Library, int Series, bool Preview, string Token);

    internal void Enqueue(int library, int series)
    {
        lock (_gate)
        {
            Directory.CreateDirectory(_folder);
            var path = Path.Join(_folder, $"{library}-{series}.first");
            File.WriteAllText(path + ".tmp", Guid.NewGuid().ToString("N"));
            File.Move(path + ".tmp", path, true);
        }
    }

    internal Work? Next(bool allowRest = true)
    {
        lock (_gate)
        {
            if (!Directory.Exists(_folder)) return null;
            foreach (var ext in allowRest ? new[] { ".first", ".rest" } : new[] { ".first" })
            foreach (var path in Directory.EnumerateFiles(_folder, "*" + ext).OrderBy(File.GetLastWriteTimeUtc))
            {
                if (File.GetLastWriteTimeUtc(path) > DateTime.UtcNow) continue;
                var parts = Path.GetFileNameWithoutExtension(path).Split('-');
                if (parts.Length == 2 && int.TryParse(parts[0], out var library) && int.TryParse(parts[1], out var series))
                    return new Work(library, series, ext == ".first", File.ReadAllText(path));
            }
            return null;
        }
    }

    internal void Finish(Work job, bool retry = false)
    {
        lock (_gate)
        {
            var path = Path.Join(_folder, $"{job.Library}-{job.Series}" + (job.Preview ? ".first" : ".rest"));
            if (!File.Exists(path) || File.ReadAllText(path) != job.Token) return;
            if (retry) File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(5));
            else if (job.Preview) File.Move(path, Path.ChangeExtension(path, ".rest"), true);
            else File.Delete(path);
        }
    }
}

internal sealed class GdsCoverWorker(GdsCoverQueue queue, IServiceScopeFactory scopes,
    ILogger<GdsCoverWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        var allowRestAt = DateTime.UtcNow;
        while (!stoppingToken.IsCancellationRequested)
        {
            GdsCoverQueue.Work? job = null;
            try
            {
                job = queue.Next(DateTime.UtcNow >= allowRestAt);
                if (job == null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
                    continue;
                }

                using var scope = scopes.CreateScope();
                var services = scope.ServiceProvider;
                var unit = services.GetRequiredService<IUnitOfWork>();
                var series = await unit.SeriesRepository.GetFullSeriesForSeriesIdAsync(job.Series, stoppingToken);
                if (series?.LibraryId == job.Library && series.Library?.Type == LibraryType.GDS)
                {
                    var covers = services.GetRequiredService<GdsCoverPass>();
                    covers.Preview = job.Preview;
                    covers.Cancellation = stoppingToken;
                    await services.GetRequiredService<IMetadataService>()
                        .GenerateCoversForSeries(series, false, false, stoppingToken);
                }
                stoppingToken.ThrowIfCancellationRequested();
                queue.Finish(job);
                if (job.Preview) allowRestAt = DateTime.UtcNow.AddSeconds(15);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Deferred GDS cover pass failed for {SeriesId}, retaining work", job?.Series);
                try { if (job != null) queue.Finish(job, retry: true); }
                catch (Exception failure) { logger.LogWarning(failure, "Could not postpone cover pass"); }
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            }
        }
    }
}

public sealed class GdsCoverPass
{
    internal System.Collections.Generic.HashSet<object> Visited { get; } = new();
    internal bool Preview { get; set; }
    internal CancellationToken Cancellation { get; set; }
    internal bool Background => Cancellation.CanBeCanceled;
}
