using System.Collections.Generic;
using CTUScheduler.Core.Extensions;
using FluentAssertions;
using Xunit;

namespace CTUScheduler.Tests.Core.Extensions;

public class PriorityQueueExtensionsTests
{
    [Fact]
    public void ToOrderList_WithTake_ReturnsSmallestElementsInAscendingOrder()
    {
        var queue = new PriorityQueue<string, int>();
        queue.Enqueue("c", 3);
        queue.Enqueue("a", 1);
        queue.Enqueue("e", 5);
        queue.Enqueue("b", 2);
        queue.Enqueue("d", 4);

        var result = queue.ToOrderList(take: 3);

        result.Should().Equal("a", "b", "c");
        queue.Count.Should().Be(5);
    }

    [Fact]
    public void ToReverseOrderList_WithTakeLessThanCount_ReturnsTopLargestElementsDescending()
    {
        var queue = new PriorityQueue<string, int>();
        queue.Enqueue("c", 3);
        queue.Enqueue("a", 1);
        queue.Enqueue("e", 5);
        queue.Enqueue("b", 2);
        queue.Enqueue("d", 4);

        var result = queue.ToReverseOrderList(take: 2);

        result.Should().Equal("e", "d");
        queue.Count.Should().Be(5);
    }

    [Fact]
    public void ToReverseOrderList_WithoutTake_ReturnsAllElementsDescending()
    {
        var queue = new PriorityQueue<int, int>();
        queue.Enqueue(10, 10);
        queue.Enqueue(30, 30);
        queue.Enqueue(20, 20);

        var result = queue.ToReverseOrderList();

        result.Should().Equal(30, 20, 10);
    }

    [Fact]
    public void ToOrderList_WithCustomComparer_PreservesQueueComparer()
    {
        var descendingComparer = Comparer<int>.Create((x, y) => y.CompareTo(x));
        var queue = new PriorityQueue<int, int>(descendingComparer);
        queue.Enqueue(1, 1);
        queue.Enqueue(3, 3);
        queue.Enqueue(2, 2);

        var ordered = queue.ToOrderList();
        var reversed = queue.ToReverseOrderList(take: 2);

        ordered.Should().Equal(3, 2, 1);
        reversed.Should().Equal(1, 2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void ToOrderAndReverseOrderList_NonPositiveTake_ReturnsEmpty(int take)
    {
        var queue = new PriorityQueue<int, int>();
        queue.Enqueue(1, 1);

        queue.ToOrderList(take).Should().BeEmpty();
        queue.ToReverseOrderList(take).Should().BeEmpty();
    }
}
