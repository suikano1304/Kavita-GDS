using Kavita.Models.Entities.Enums;
using Kavita.Models.Parser;
using Kavita.Services.Scanner;

namespace Kavita.Services.Tests;

public class GdsPortTests
{
    [Fact]
    public void MissingRemoteFilePreservesCreationAndScanTimes()
    {
        var date = DateTime.UtcNow.AddDays(-2);
        var file = new Kavita.Models.Entities.MangaFile { FilePath = Path.Join(Path.GetTempPath(), Guid.NewGuid() + ".txt"), FileCreatedUtc = date, FileLastWriteTimeUtc = date };
        file.UpdateLastModified();
        Assert.Equal(date, file.FileCreatedUtc);
        Assert.Equal(date, file.FileLastWriteTimeUtc);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public void CrossFolderGroupingPreservesUnchangedSiblings(bool gds, int count)
    {
        ScannedSeriesResult Row(MangaFormat format, bool changed) => new()
        {
            ParsedSeries = new ParsedSeries { Name = "Series", NormalizedName = "series", Format = format },
            HasChanged = changed,
            ParsedInfos = [new ParserInfo { Series = "Series", Format = format,
                Filename = changed ? "new.epub" : "", UnchangedFiles = changed ? [] : ["/old/book.txt"] }]
        };
        var groups = ScannerService.TrackFoundSeriesAndFiles(
            [Row(MangaFormat.Text, false), Row(MangaFormat.Epub, true)],
            [new SeriesNameMatch(1, MangaFormat.Text, "series", "", "")], gds);
        Assert.Equal(count, groups.Count);
        if (gds)
        {
            var group = Assert.Single(groups);
            Assert.Equal(1, group.Key.ExistingSeriesId);
            Assert.Equal(2, group.Value.Count);
            Assert.True(KeptFiles.From(group.Value).Contains("/old/book.txt"));
        }
    }

    [Fact]
    public void DifferentAuthorsStaySeparateOnRescan()
    {
        var owner = new SeriesModified { SeriesName = "Novel", FolderPath = "/a", LowestFolderPath = "/a",
            FilesByFolder = new Dictionary<string, IReadOnlyList<KnownFile>> {
                ["/a"] = [new KnownFile(1, "/a/Novel [Jane]#42.epub", 12, null)] } };
        var known = new KnownSeriesFolders(new Dictionary<string, IList<SeriesModified>> { ["/a"] = [owner] }, true);
        Assert.Equal("Novel (John)", known.ResolveGdsName("/b/Novel [John].epub", "Novel"));
        Assert.Equal("Novel", known.ResolveGdsName("/b/Novel [Jane].epub", "Novel"));
    }
}
