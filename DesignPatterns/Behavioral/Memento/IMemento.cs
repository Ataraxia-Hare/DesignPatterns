namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// An opaque snapshot of an originator's state, retained by a caretaker without exposing its contents.
    /// </summary>
    /// <remarks>
    /// Only the originator that creates a memento should interpret or restore its state. Implementations must keep
    /// captured state independent of later changes to the originator and of subsequent restorations.
    /// A memento does not imply persistence, serialization or thread safety.
    /// </remarks>
    public interface IMemento
    {
    }
}
