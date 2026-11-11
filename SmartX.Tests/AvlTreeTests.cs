using SmartX.Domain.Collections;
using Xunit;

namespace SmartX.Tests;

public class AvlTreeTests
{
    [Fact]
    public void SortedInserts_StayBalanced()
    {
        var tree = new AvlTree<int, int>();
        for (int i = 1; i <= 10_000; i++) tree.Insert(i, i);

        Assert.Equal(10_000, tree.Count);
        // The AVL worst case is about 1.44 * log2(n + 2), roughly 19 here. A plain BST would be 10,000 tall.
        Assert.True(tree.Height <= 19, $"Height was {tree.Height}");
        Assert.True(tree.RotationCount > 0);
    }

    [Fact]
    public void RandomRanges_MatchLinearScan()
    {
        var rng = new Random(7);
        var keys = new HashSet<int>();
        while (keys.Count < 2000) keys.Add(rng.Next(0, 100_000));

        var tree = new AvlTree<int, int>();
        foreach (int k in keys) tree.Insert(k, k);
        var sorted = keys.OrderBy(k => k).ToList();

        for (int run = 0; run < 50; run++)
        {
            int a = rng.Next(0, 100_000), b = rng.Next(0, 100_000);
            int from = Math.Min(a, b), to = Math.Max(a, b);

            var expected = sorted.Where(k => k >= from && k <= to).ToList();
            var expectedDesc = expected.OrderByDescending(k => k).ToList();

            var asc = tree.RangeQuery(from, to, false, int.MaxValue, out _).Select(p => p.Key).ToList();
            var desc = tree.RangeQuery(from, to, true, int.MaxValue, out _).Select(p => p.Key).ToList();

            Assert.Equal(expected, asc);
            Assert.Equal(expectedDesc, desc);
            Assert.Equal(expected.Count, tree.CountInRange(from, to, out _));
        }
    }

    [Fact]
    public void Boundaries_AreInclusive()
    {
        var tree = new AvlTree<int, string>();
        tree.Insert(10, "a");
        tree.Insert(20, "b");
        tree.Insert(30, "c");

        Assert.Equal(3, tree.RangeQuery(10, 30, false, 100, out _).Count);
        Assert.Single(tree.RangeQuery(11, 29, false, 100, out _));
        Assert.Single(tree.RangeQuery(10, 10, false, 100, out _));
        Assert.Empty(tree.RangeQuery(31, 40, false, 100, out _));
    }

    [Fact]
    public void DescendingWithLimit_ReturnsNewestFirst()
    {
        var tree = new AvlTree<int, int>();
        for (int i = 1; i <= 100; i++) tree.Insert(i, i);

        var keys = tree.RangeQuery(1, 100, true, 5, out _).Select(p => p.Key).ToList();
        Assert.Equal(new[] { 100, 99, 98, 97, 96 }, keys);
    }

    [Fact]
    public void FromAfterTo_ReturnsEmpty()
    {
        var tree = new AvlTree<int, int>();
        tree.Insert(5, 5);

        Assert.Empty(tree.RangeQuery(10, 1, false, 100, out int visited));
        Assert.Equal(0, visited);
    }

    [Fact]
    public void EqualKey_OverwritesAndKeepsCount()
    {
        var tree = new AvlTree<int, string>();
        Assert.True(tree.Insert(1, "first"));
        Assert.False(tree.Insert(1, "second"));

        Assert.Equal(1, tree.Count);
        Assert.Equal("second", tree.RangeQuery(1, 1, false, 10, out _)[0].Value);
    }

    [Fact]
    public void NarrowRange_SkipsMostOfTheTree()
    {
        var tree = new AvlTree<int, int>();
        for (int i = 0; i < 10_000; i++) tree.Insert(i, i);

        var hits = tree.RangeQuery(5000, 5009, false, int.MaxValue, out int visited);

        Assert.Equal(10, hits.Count);
        // O(log n + k): about 14 levels plus the 10 hits, nowhere near 10,000.
        Assert.True(visited < 60, $"Visited {visited} nodes");
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//