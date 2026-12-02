namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A command that can reverse its most recent successful execution.
    /// </summary>
    /// <remarks>
    /// The concrete command captures any state needed to undo its work. After a successful <see cref="Undo"/>,
    /// calling <see cref="ICommand.Execute"/> again must reapply the request so that <see cref="CommandHistory"/>
    /// can redo it. Undoing before execution, and executing the same instance multiple times without undoing, are
    /// supported only if the concrete command explicitly implements those behaviors.
    /// <para>
    /// Exceptions propagate to the caller. For reliable history recovery, a failed execution or undo must leave the
    /// receiver and the command's undo state unchanged; the history cannot roll back partial effects.
    /// </para>
    /// </remarks>
    public interface IUndoableCommand : ICommand
    {
        /// <summary>
        /// Reverses the most recent successful execution of this command.
        /// </summary>
        void Undo();
    }
}
