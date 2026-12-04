using RepoMonitor.Core.Models;
using RepoMonitor.Core.Services;

namespace RepoMonitor.Tests;

public class ActivityAggregatorTests
{
    private static ActivityItem CreateItem(
        string repo,
        string externalId,
        DateTimeOffset timestamp,
        GitPlatform platform = GitPlatform.GitHub,
        ActivityType type = ActivityType.Commit)
    {
        return new ActivityItem
        {
            Platform = platform,
            RepositoryFullName = repo,
            RepositoryShortName = repo.Split('/').Last(),
            Type = type,
            ExternalId = externalId,
            Author = "tester",
            Title = $"Event {externalId}",
            Timestamp = timestamp,
            Url = $"https://github.com/{repo}/commit/{externalId}"
        };
    }

    [Fact]
    public void Constructor_NonPositiveCapacity_ThrowsArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ActivityAggregator(0));
    }

    [Fact]
    public void AddRange_DeduplicatesCaseInsensitively()
    {
        var aggregator = new ActivityAggregator(10);
        var now = DateTimeOffset.UtcNow;

        var firstBatch = aggregator.AddRange(new[]
        {
            CreateItem("Org/Repo", "abc123", now),
            CreateItem("org/repo", "ABC123", now.AddMinutes(1))
        });

        var secondBatch = aggregator.AddRange(new[]
        {
            CreateItem("ORG/REPO", "abc123", now.AddMinutes(2)),
            CreateItem("Org/Repo", "def456", now.AddMinutes(3))
        });

        Assert.Single(firstBatch);
        Assert.Single(secondBatch);
        Assert.Equal("def456", secondBatch[0].ExternalId);
        Assert.Equal(2, aggregator.GetAllSorted().Count);
    }

    [Fact]
    public void GetAllSorted_ReturnsNewestFirstAcrossRepositories()
    {
        var aggregator = new ActivityAggregator(10);
        var t1 = new DateTimeOffset(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
        var t2 = t1.AddMinutes(10);
        var t3 = t1.AddMinutes(20);

        aggregator.AddRange(new[]
        {
            CreateItem("org/repo-a", "1", t1),
            CreateItem("org/repo-b", "2", t3),
            CreateItem("org/repo-a", "3", t2)
        });

        var sorted = aggregator.GetAllSorted();

        Assert.Equal(new[] { "2", "3", "1" }, sorted.Select(x => x.ExternalId).ToArray());
    }

    [Fact]
    public void AddRange_RespectsCapacityPerRepository()
    {
        var aggregator = new ActivityAggregator(capacityPerRepo: 2);
        var t = new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

        aggregator.AddRange(new[]
        {
            CreateItem("org/repo-a", "1", t),
            CreateItem("org/repo-a", "2", t.AddMinutes(1)),
            CreateItem("org/repo-a", "3", t.AddMinutes(2)),
            CreateItem("org/repo-b", "b1", t.AddMinutes(3))
        });

        var repoA = aggregator.GetByRepository(GitPlatform.GitHub, "ORG/REPO-A");
        var repoB = aggregator.GetByRepository(GitPlatform.GitHub, "org/repo-b");

        Assert.Equal(new[] { "3", "2" }, repoA.Select(x => x.ExternalId).ToArray());
        Assert.Single(repoB);
    }

    [Fact]
    public void GetByRepository_UnknownRepo_ReturnsEmpty()
    {
        var aggregator = new ActivityAggregator(10);

        var result = aggregator.GetByRepository(GitPlatform.GitLab, "group/missing");

        Assert.Empty(result);
    }
}
