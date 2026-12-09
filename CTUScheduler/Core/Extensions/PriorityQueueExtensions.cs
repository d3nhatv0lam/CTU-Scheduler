using System;
using System.Collections.Generic;

namespace CTUScheduler.Core.Extensions;

public static class PriorityQueueExtensions
{
    /// <summary>
    /// Xuất danh sách theo thứ tự ưu tiên tăng dần (Nhỏ đến Lớn theo Comparer của hàng đợi).
    /// </summary>
    public static IReadOnlyList<TElement> ToOrderList<TElement, TPriority>(this PriorityQueue<TElement, TPriority> queue,
        int? take = null)
    {
        ArgumentNullException.ThrowIfNull(queue);

        var count = Math.Min(queue.Count, take ?? queue.Count);
        if (count <= 0) return [];

        var copy = new PriorityQueue<TElement, TPriority>(queue.UnorderedItems, queue.Comparer);
        var array = new TElement[count];

        for (var i = 0; i < count; i++)
        {
            array[i] = copy.Dequeue();
        }

        return array;
    }

    /// <summary>
    /// Xuất danh sách theo thứ tự ưu tiên giảm dần (Lớn đến Nhỏ theo Comparer của hàng đợi).
    /// </summary>
    public static IReadOnlyList<TElement> ToReverseOrderList<TElement, TPriority>(this PriorityQueue<TElement, TPriority> queue,
        int? take = null)
    {
        ArgumentNullException.ThrowIfNull(queue);

        var count = Math.Min(queue.Count, take ?? queue.Count);
        if (count <= 0) return [];

        var copy = new PriorityQueue<TElement, TPriority>(queue.UnorderedItems, queue.Comparer);
        var skip = copy.Count - count;
        for (var i = 0; i < skip; i++)
        {
            copy.Dequeue();
        }

        var array = new TElement[count];
        for (var i = count - 1; i >= 0; i--)
        {
            array[i] = copy.Dequeue();
        }

        return array;
    }
}