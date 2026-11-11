namespace SmartX.Domain.Collections;

// Self-balancing binary search tree written by hand (AVL). Telemetry history needs
// range queries ("readings between 14:00 and 16:00"), and a tree keeps them at
// O(log n + k) where a plain list would have to scan every entry.
public class AvlTree<TKey, TValue> where TKey : IComparable<TKey>
{
    private sealed class Node(TKey key, TValue value)
    {
        public TKey Key = key;
        public TValue Value = value;
        public int Height = 1;          // stored so balance checks never walk the subtree
        public Node? Left;
        public Node? Right;
    }

    private Node? _root;

    public int Count { get; private set; }

    // Counted so the README and benchmarks can show the tree really does rebalance.
    public int RotationCount { get; private set; }

    public int Height => HeightOf(_root);

    private static int HeightOf(Node? node) => node?.Height ?? 0;

    // Positive = left-heavy, negative = right-heavy. Anything beyond +/-1 needs a rotation.
    private static int BalanceOf(Node node) => HeightOf(node.Left) - HeightOf(node.Right);

    private static void UpdateHeight(Node node) =>
        node.Height = 1 + Math.Max(HeightOf(node.Left), HeightOf(node.Right));

    private Node RotateRight(Node y)
    {
        var x = y.Left!;
        y.Left = x.Right;
        x.Right = y;
        // y is now below x, so it must be updated first.
        UpdateHeight(y);
        UpdateHeight(x);
        RotationCount++;
        return x;
    }

    private Node RotateLeft(Node x)
    {
        var y = x.Right!;
        x.Right = y.Left;
        y.Left = x;
        UpdateHeight(x);
        UpdateHeight(y);
        RotationCount++;
        return y;
    }

    // Restores the AVL rule on the way back up from an insert. The four cases are
    // LL and RR (one rotation) and LR and RL (two rotations).
    private Node Rebalance(Node node)
    {
        UpdateHeight(node);
        int balance = BalanceOf(node);

        if (balance > 1)
        {
            // Left-Right case: the left child leans right, so straighten it first.
            if (BalanceOf(node.Left!) < 0)
                node.Left = RotateLeft(node.Left!);
            return RotateRight(node);   // Left-Left case
        }

        if (balance < -1)
        {
            // Right-Left case: the right child leans left, so straighten it first.
            if (BalanceOf(node.Right!) > 0)
                node.Right = RotateRight(node.Right!);
            return RotateLeft(node);    // Right-Right case
        }

        return node;
    }

    // Returns true when a new key was added. An equal key overwrites the value and returns false.
    public bool Insert(TKey key, TValue value)
    {
        bool added = false;
        _root = Insert(_root, key, value, ref added);
        if (added) Count++;
        return added;
    }

    private Node Insert(Node? node, TKey key, TValue value, ref bool added)
    {
        if (node is null)
        {
            added = true;
            return new Node(key, value);
        }

        int cmp = key.CompareTo(node.Key);
        if (cmp < 0)
            node.Left = Insert(node.Left, key, value, ref added);
        else if (cmp > 0)
            node.Right = Insert(node.Right, key, value, ref added);
        else
        {
            node.Value = value;   // same key: replace, shape unchanged
            return node;
        }

        return Rebalance(node);
    }

    public bool TryGetMin(out TKey key, out TValue value)
    {
        var node = _root;
        while (node?.Left is not null) node = node.Left;
        key = node is null ? default! : node.Key;
        value = node is null ? default! : node.Value;
        return node is not null;
    }

    public bool TryGetMax(out TKey key, out TValue value)
    {
        var node = _root;
        while (node?.Right is not null) node = node.Right;
        key = node is null ? default! : node.Key;
        value = node is null ? default! : node.Value;
        return node is not null;
    }

    // All entries with from <= key <= to (both ends inclusive), oldest first or newest first.
    // Subtrees that cannot contain anything in range are skipped, which is what makes this
    // O(log n + k). nodesVisited reports how many nodes were actually looked at.
    public List<KeyValuePair<TKey, TValue>> RangeQuery(
        TKey from, TKey to, bool descending, int limit, out int nodesVisited)
    {
        var results = new List<KeyValuePair<TKey, TValue>>();
        int visited = 0;

        if (limit > 0 && from.CompareTo(to) <= 0)
            Collect(_root, from, to, descending, limit, results, ref visited);

        nodesVisited = visited;
        return results;
    }

    private static void Collect(Node? node, TKey from, TKey to, bool descending, int limit,
        List<KeyValuePair<TKey, TValue>> results, ref int visited)
    {
        if (node is null || results.Count >= limit) return;
        visited++;

        // Only descend where something in range can still live.
        bool goLeft = node.Key.CompareTo(from) > 0;
        bool goRight = node.Key.CompareTo(to) < 0;
        bool inRange = node.Key.CompareTo(from) >= 0 && node.Key.CompareTo(to) <= 0;

        var first = descending ? node.Right : node.Left;
        var second = descending ? node.Left : node.Right;
        bool goFirst = descending ? goRight : goLeft;
        bool goSecond = descending ? goLeft : goRight;

        if (goFirst) Collect(first, from, to, descending, limit, results, ref visited);

        // The limit may have been reached inside the first subtree.
        if (results.Count >= limit) return;
        if (inRange) results.Add(new KeyValuePair<TKey, TValue>(node.Key, node.Value));

        if (goSecond) Collect(second, from, to, descending, limit, results, ref visited);
    }

    // Counts the entries in a range without building a list (used for "total in range" when a page is truncated).
    public int CountInRange(TKey from, TKey to, out int nodesVisited)
    {
        int visited = 0;
        int count = from.CompareTo(to) <= 0 ? CountIn(_root, from, to, ref visited) : 0;
        nodesVisited = visited;
        return count;
    }

    private static int CountIn(Node? node, TKey from, TKey to, ref int visited)
    {
        if (node is null) return 0;
        visited++;

        int count = 0;
        if (node.Key.CompareTo(from) > 0) count += CountIn(node.Left, from, to, ref visited);
        if (node.Key.CompareTo(from) >= 0 && node.Key.CompareTo(to) <= 0) count++;
        if (node.Key.CompareTo(to) < 0) count += CountIn(node.Right, from, to, ref visited);
        return count;
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//