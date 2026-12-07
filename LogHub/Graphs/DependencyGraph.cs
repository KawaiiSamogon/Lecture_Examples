namespace LogHub.Graphs;

/// <summary>Ориентированный граф: ребро A → B означает, что сервис A зависит от B.</summary>
public sealed class DependencyGraph
{
    private readonly Dictionary<string, DependencyNode> _nodes = new(StringComparer.Ordinal);

    public IReadOnlyCollection<DependencyNode> Nodes => _nodes.Values.ToArray();

    public DependencyNode AddNode(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Имя сервиса не может быть пустым.", nameof(name));

        if (_nodes.TryGetValue(name, out var existing))
            return existing;

        var node = new DependencyNode(name);
        _nodes.Add(name, node);
        return node;
    }

    public void AddDependency(string service, string dependency) =>
        AddNode(service).AddDependency(AddNode(dependency));

    public IEnumerable<DependencyNode> DepthFirst(DependencyNode? root = null) =>
        new ManualTraversal(this, root, TraversalOrder.DepthFirst);

    public IEnumerable<DependencyNode> BreadthFirst(DependencyNode? root = null) =>
        new ManualTraversal(this, root, TraversalOrder.BreadthFirst);

    public IEnumerable<DependencyNode> DepthFirstYield(DependencyNode? root = null) =>
        TraverseDepthFirst(GetRoots(root));

    public IEnumerable<DependencyNode> BreadthFirstYield(DependencyNode? root = null) =>
        TraverseBreadthFirst(GetRoots(root));

    /// <summary>Возвращает найденный цикл с повторённой первой вершиной в конце.</summary>
    public IReadOnlyList<DependencyNode>? FindCycle()
    {
        var state = new Dictionary<DependencyNode, VisitState>();
        var path = new List<DependencyNode>();
        IReadOnlyList<DependencyNode>? found = null;

        bool Visit(DependencyNode node)
        {
            state[node] = VisitState.Active;
            path.Add(node);

            foreach (var dependency in node.Dependencies)
            {
                if (!state.TryGetValue(dependency, out var dependencyState))
                {
                    if (Visit(dependency))
                        return true;
                }
                else if (dependencyState == VisitState.Active)
                {
                    var cycleStart = path.IndexOf(dependency);
                    found = path.Skip(cycleStart).Append(dependency).ToArray();
                    return true;
                }
            }

            path.RemoveAt(path.Count - 1);
            state[node] = VisitState.Complete;
            return false;
        }

        foreach (var node in _nodes.Values)
            if (!state.ContainsKey(node) && Visit(node))
                return found;

        return null;
    }

    private IReadOnlyList<DependencyNode> GetRoots(DependencyNode? root)
    {
        if (root is null)
            return _nodes.Values.ToArray();
        if (!_nodes.TryGetValue(root.Name, out var registered) || !ReferenceEquals(root, registered))
            throw new ArgumentException("Корневой узел должен принадлежать этому графу.", nameof(root));
        return [root];
    }

    private static IEnumerable<DependencyNode> TraverseDepthFirst(IReadOnlyList<DependencyNode> roots)
    {
        var pending = new Stack<DependencyNode>(roots.Reverse());
        var visited = new HashSet<DependencyNode>();
        while (pending.TryPop(out var node))
        {
            if (!visited.Add(node))
                continue;
            yield return node;
            foreach (var dependency in node.Dependencies.Reverse())
                pending.Push(dependency);
        }
    }

    private static IEnumerable<DependencyNode> TraverseBreadthFirst(IReadOnlyList<DependencyNode> roots)
    {
        var pending = new Queue<DependencyNode>(roots);
        var visited = new HashSet<DependencyNode>();
        while (pending.TryDequeue(out var node))
        {
            if (!visited.Add(node))
                continue;
            yield return node;
            foreach (var dependency in node.Dependencies)
                pending.Enqueue(dependency);
        }
    }

    private enum VisitState { Active, Complete }
    private enum TraversalOrder { DepthFirst, BreadthFirst }

    private sealed class ManualTraversal(
        DependencyGraph graph,
        DependencyNode? root,
        TraversalOrder order) : IEnumerable<DependencyNode>
    {
        public IEnumerator<DependencyNode> GetEnumerator() =>
            new ManualTraversalEnumerator(graph.GetRoots(root), order).Initialize();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>Отдельный перечислитель на каждый foreach; состояние не хранит сам граф.</summary>
    private sealed class ManualTraversalEnumerator(
        IReadOnlyList<DependencyNode> roots,
        TraversalOrder order) : IEnumerator<DependencyNode>
    {
        private readonly Stack<DependencyNode> _stack = new();
        private readonly Queue<DependencyNode> _queue = new();
        private readonly HashSet<DependencyNode> _visited = [];
        private DependencyNode? _current;
        private bool _hasCurrent;
        private bool _disposed;

        public DependencyNode Current => _hasCurrent
            ? _current!
            : throw new InvalidOperationException("Перечислитель не находится на элементе.");

        object System.Collections.IEnumerator.Current => Current;

        public bool MoveNext()
        {
            if (_disposed)
                return false;

            while (TryTake(out var node))
            {
                if (!_visited.Add(node))
                    continue;

                if (order == TraversalOrder.DepthFirst)
                {
                    foreach (var dependency in node.Dependencies.Reverse())
                        _stack.Push(dependency);
                }
                else
                {
                    foreach (var dependency in node.Dependencies)
                        _queue.Enqueue(dependency);
                }

                _current = node;
                _hasCurrent = true;
                return true;
            }

            _current = null;
            _hasCurrent = false;
            return false;
        }

        public void Reset()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _visited.Clear();
            _stack.Clear();
            _queue.Clear();
            _current = null;
            _hasCurrent = false;
            Seed();
        }

        public void Dispose()
        {
            _disposed = true;
            _stack.Clear();
            _queue.Clear();
            _visited.Clear();
            _current = null;
            _hasCurrent = false;
        }

        private bool TryTake(out DependencyNode node)
        {
            if (order == TraversalOrder.DepthFirst && _stack.Count > 0)
            {
                node = _stack.Pop();
                return true;
            }
            if (order == TraversalOrder.BreadthFirst && _queue.Count > 0)
            {
                node = _queue.Dequeue();
                return true;
            }
            node = null!;
            return false;
        }

        private void Seed()
        {
            if (order == TraversalOrder.DepthFirst)
                foreach (var root in roots.Reverse()) _stack.Push(root);
            else
                foreach (var root in roots) _queue.Enqueue(root);
        }

        // The iterator is initialized with independent state for each GetEnumerator call.
        public ManualTraversalEnumerator Initialize()
        {
            Seed();
            return this;
        }
    }
}
