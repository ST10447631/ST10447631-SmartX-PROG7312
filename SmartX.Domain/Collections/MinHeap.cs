namespace SmartX.Domain.Collections;

// Binary min-heap written by hand, stored in a List. The smallest priority is always at
// index 0. Prim's algorithm uses it to pick the cheapest next link in O(log n).
public class MinHeap<TItem, TPriority> where TPriority : IComparable<TPriority>
{
    private readonly List<(TItem Item, TPriority Priority)> _data = new();

    public int Count => _data.Count;

    public void Enqueue(TItem item, TPriority priority)
    {
        _data.Add((item, priority));
        SiftUp(_data.Count - 1);
    }

    // Looks at the smallest entry without removing it.
    public bool TryPeek(out TItem item, out TPriority priority)
    {
        if (_data.Count == 0)
        {
            item = default!;
            priority = default!;
            return false;
        }
        (item, priority) = _data[0];
        return true;
    }

    public bool TryDequeue(out TItem item, out TPriority priority)
    {
        if (_data.Count == 0)
        {
            item = default!;
            priority = default!;
            return false;
        }

        (item, priority) = _data[0];

        // Move the last entry to the top, then sink it back to its place.
        int last = _data.Count - 1;
        _data[0] = _data[last];
        _data.RemoveAt(last);
        if (_data.Count > 0) SiftDown(0);
        return true;
    }

    private void SiftUp(int index)
    {
        while (index > 0)
        {
            int parent = (index - 1) / 2;
            if (_data[index].Priority.CompareTo(_data[parent].Priority) >= 0) break;
            Swap(index, parent);
            index = parent;
        }
    }

    private void SiftDown(int index)
    {
        int count = _data.Count;
        while (true)
        {
            int left = 2 * index + 1;
            int right = left + 1;
            int smallest = index;

            if (left < count && _data[left].Priority.CompareTo(_data[smallest].Priority) < 0)
                smallest = left;
            if (right < count && _data[right].Priority.CompareTo(_data[smallest].Priority) < 0)
                smallest = right;

            if (smallest == index) return;
            Swap(index, smallest);
            index = smallest;
        }
    }

    private void Swap(int a, int b) => (_data[a], _data[b]) = (_data[b], _data[a]);
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//