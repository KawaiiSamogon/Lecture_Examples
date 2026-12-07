using System.Collections.ObjectModel;

namespace LogHub.Graphs;

public sealed class DependencyNode(string name)
{
    private readonly List<DependencyNode> _dependencies = [];

    public string Name { get; } = string.IsNullOrWhiteSpace(name)
        ? throw new ArgumentException("Имя сервиса не может быть пустым.", nameof(name))
        : name;

    public IReadOnlyList<DependencyNode> Dependencies => _dependencies.AsReadOnly();

    internal void AddDependency(DependencyNode dependency)
    {
        if (!_dependencies.Contains(dependency))
            _dependencies.Add(dependency);
    }

    public override string ToString() => Name;
}
