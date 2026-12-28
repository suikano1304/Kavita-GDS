using Kavita.Models.Builders;
using Kavita.Models.Entities.Enums;
using Kavita.Models.Parser;
using Kavita.Services.Builders;
using Kavita.Services.HostedServices;
using Kavita.Services.Scanner;

namespace Kavita.Services.Tests;

public class GdsQueueTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory().FullName;
    public void Dispose() => Directory.Delete(_dir, true);

    [Fact]
    public void RestartKeepsBothStagesAndNewRepresentativesTakePriority()
    {
        var queue = new GdsCoverQueue(_dir);
        queue.Enqueue(1, 10);
        queue.Finish(queue.Next()!);
        queue = new GdsCoverQueue(_dir);
        Assert.Null(queue.Next(allowRest: false));
        Assert.False(queue.Next()!.Preview);
        queue.Enqueue(1, 11);
        var preview = queue.Next()!;
        Assert.True(preview.Preview);
        Assert.Equal(11, preview.Series);
        queue.Finish(preview, retry: true);
        Assert.Equal(10, queue.Next()!.Series);
    }

    [Fact]
    public void NewerRequestIsNotLostByOlderCompletion()
    {
        var queue = new GdsCoverQueue(_dir);
        queue.Enqueue(1, 10);
        var stale = queue.Next()!;
        queue.Enqueue(1, 10);
        queue.Finish(stale);
        Assert.True(queue.Next()!.Preview);
        queue.Finish(queue.Next()!);
        var old = queue.Next()!;
        queue.Enqueue(1, 10);
        queue.Finish(queue.Next()!);
        queue.Finish(old);
        Assert.NotNull(queue.Next());
        queue.Finish(queue.Next()!);
        Assert.Null(queue.Next());
    }

    [Fact]
    public void OnlyCompleteArchiveGroupsAreDeferred()
    {
        var archive = new ParserInfo { Series = "sample", Format = MangaFormat.Archive };
        Assert.True(ScannerService.DeferGdsCovers([archive]));
        Assert.False(ScannerService.DeferGdsCovers([]));
        Assert.False(ScannerService.DeferGdsCovers([archive, new ParserInfo { Series = "sample", Format = MangaFormat.Text }]));
        Assert.False(ScannerService.DeferGdsCovers([archive, new ParserInfo { Series = "sample", UnchangedFiles = ["existing"] }]));
    }

    [Theory]
    [InlineData(22, false)]
    [InlineData(0, false)]
    [InlineData(500, true)]
    public void EmptyCbzDoesNotOpenRemoteCover(int length, bool expected)
    {
        var file = new MangaFileBuilder("sample.CBZ", MangaFormat.Archive).WithBytes(length).Build();
        Assert.Equal(expected, GdsCoverService.CanReadCover(file));
    }
}
