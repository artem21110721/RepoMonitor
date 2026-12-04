using RepoMonitor.Core.Collections;

namespace RepoMonitor.Tests;

public class BoundedRingBufferTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Constructor_NonPositiveCapacity_ThrowsArgumentOutOfRange(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BoundedRingBuffer<int>(capacity));
    }

    [Fact]
    public void Add_OverCapacity_EvictsOldestItemsInFifoOrder()
    {
        var buffer = new BoundedRingBuffer<int>(3);

        buffer.Add(1);
        buffer.Add(2);
        buffer.Add(3);
        buffer.Add(4);
        buffer.Add(5);

        Assert.Equal(3, buffer.Count);
        Assert.Equal(3, buffer.Capacity);
        Assert.Equal(new[] { 3, 4, 5 }, buffer.ToArray());
    }

    [Fact]
    public void Clear_ResetsCountAndContents()
    {
        var buffer = new BoundedRingBuffer<string>(2);
        buffer.Add("a");
        buffer.Add("b");

        buffer.Clear();

        Assert.Empty(buffer);
        buffer.Add("c");
        Assert.Equal(new[] { "c" }, buffer.ToArray());
    }
}
