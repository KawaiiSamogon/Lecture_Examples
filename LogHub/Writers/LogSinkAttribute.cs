namespace LogHub.Writers;

[AttributeUsage(AttributeTargets.Class)]
public sealed class LogSinkAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}
