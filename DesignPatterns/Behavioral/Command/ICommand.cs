namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// Encapsulates a request as an object, separating the code that invokes the request from the receiver that
    /// performs it. Commands can be stored, passed to different invokers and executed later.
    /// </summary>
    /// <remarks>
    /// A concrete command captures its receiver and request arguments and implements <see cref="Execute"/> by calling
    /// the receiver. The invoker depends only on this interface, not on the receiver or the concrete command type.
    /// This contract is synchronous and does not imply that a command is idempotent, reusable or thread-safe.
    /// Exceptions from execution propagate to the caller.
    /// </remarks>
    public interface ICommand
    {
        /// <summary>
        /// Carries out the request represented by this command.
        /// </summary>
        void Execute();
    }
}
