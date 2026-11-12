using SmartX.Domain.Collections;
using Xunit;

namespace SmartX.Tests;

public class MinHeapTests
{
    [Fact]
    public void Dequeue_ReturnsPrioritiesInAscendingOrder()
    {
        var rng = new Random(5);
        var heap = new MinHeap<int, int>();
        var values = Enumerable.Range(0, 1000).Select(_ => rng.Next(0, 10_000)).ToList();
        foreach (int v in values) heap.Enqueue(v, v);

        var drained = new List<int>();
        while (heap.TryDequeue(out _, out int priority)) drained.Add(priority);

        Assert.Equal(values.OrderBy(v => v).ToList(), drained);
    }

    [Fact]
    public void EmptyHeap_TryDequeueReturnsFalse()
    {
        var heap = new MinHeap<string, int>();

        Assert.False(heap.TryDequeue(out _, out _));
        Assert.False(heap.TryPeek(out _, out _));
    }

    [Fact]
    public void TryPeek_ShowsSmallestWithoutRemovingIt()
    {
        var heap = new MinHeap<string, int>();
        heap.Enqueue("b", 2);
        heap.Enqueue("a", 1);
        heap.Enqueue("c", 3);

        Assert.True(heap.TryPeek(out string item, out int priority));
        Assert.Equal("a", item);
        Assert.Equal(1, priority);
        Assert.Equal(3, heap.Count);
    }

    [Fact]
    public void EqualPriorities_AreAllReturned()
    {
        var heap = new MinHeap<int, int>();
        for (int i = 0; i < 10; i++) heap.Enqueue(i, 1);

        int count = 0;
        while (heap.TryDequeue(out _, out _)) count++;

        Assert.Equal(10, count);
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//