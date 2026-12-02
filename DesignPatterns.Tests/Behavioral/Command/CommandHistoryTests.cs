using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for <see cref="CommandHistory"/>, including ordering, failure recovery and callback reentrancy.
/// </summary>
public class CommandHistoryTests
{
    /// <summary>
    /// Verifies that a new history has neither undo nor redo entries.
    /// </summary>
    [Fact]
    public void Constructor_CreatesEmptyHistory()
    {
        AssertState(new CommandHistory(), 0, 0);
    }

    /// <summary>
    /// Verifies that a missing request is rejected without changing either branch of history.
    /// </summary>
    [Fact]
    public void Execute_ThrowsArgumentNullException_WithoutChangingHistory()
    {
        var history = new CommandHistory();
        var calls = new List<string>();
        history.Execute(CreateCommand(calls, "first"));
        history.Execute(CreateCommand(calls, "second"));
        history.Undo();

        Assert.Throws<ArgumentNullException>("command", () => history.Execute(null!));

        AssertState(history, 1, 1);
        Assert.Equal(new[] { "execute:first", "execute:second", "undo:second" }, calls);
        history.Redo();
        Assert.Equal("execute:second", calls[^1]);
    }

    /// <summary>
    /// Verifies that executed requests are undone in reverse order and redone in their original order.
    /// </summary>
    [Fact]
    public void UndoAndRedo_UseLastInFirstOutOrder_AndRetainTheSameCommands()
    {
        var history = new CommandHistory();
        var calls = new List<string>();
        history.Execute(CreateCommand(calls, "first"));
        history.Execute(CreateCommand(calls, "second"));
        history.Execute(CreateCommand(calls, "third"));
        AssertState(history, 3, 0);

        history.Undo();
        history.Undo();
        history.Undo();
        AssertState(history, 0, 3);

        history.Redo();
        history.Redo();
        history.Redo();
        AssertState(history, 3, 0);

        Assert.Equal(new[]
        {
            "execute:first", "execute:second", "execute:third",
            "undo:third", "undo:second", "undo:first",
            "execute:first", "execute:second", "execute:third",
        }, calls);
    }

    /// <summary>
    /// Verifies that alternating operations keep both stacks consistent across repeated cycles.
    /// </summary>
    [Fact]
    public void UndoAndRedo_CanBeRepeatedAcrossMultipleCycles()
    {
        var history = new CommandHistory();
        var calls = new List<string>();
        history.Execute(CreateCommand(calls, "request"));

        for (var cycle = 0; cycle < 3; cycle++)
        {
            history.Undo();
            AssertState(history, 0, 1);
            history.Redo();
            AssertState(history, 1, 0);
        }

        Assert.Equal(4, calls.Count(call => call == "execute:request"));
        Assert.Equal(3, calls.Count(call => call == "undo:request"));
    }

    /// <summary>
    /// Verifies that a new successful request discards every redo entry while retaining earlier undo entries.
    /// </summary>
    [Fact]
    public void Execute_DiscardsRedoBranch_AfterSuccessfulExecution()
    {
        var history = new CommandHistory();
        var calls = new List<string>();
        history.Execute(CreateCommand(calls, "first"));
        history.Execute(CreateCommand(calls, "second"));
        history.Execute(CreateCommand(calls, "third"));
        history.Undo();
        history.Undo();

        history.Execute(CreateCommand(calls, "replacement"));

        AssertState(history, 2, 0);
        Assert.Throws<InvalidOperationException>(() => history.Redo());
        history.Undo();
        history.Undo();
        Assert.Equal(["undo:replacement", "undo:first"], calls.TakeLast(2));
    }

    /// <summary>
    /// Verifies that an unavailable operation throws without damaging entries in the opposite stack.
    /// </summary>
    /// <param name="operation">The unavailable history operation.</param>
    [Theory]
    [InlineData("Undo")]
    [InlineData("Redo")]
    public void EmptyOperation_ThrowsInvalidOperationException_AndPreservesOtherStack(string operation)
    {
        var history = new CommandHistory();
        var calls = new List<string>();
        var command = CreateCommand(calls, "request");

        Assert.Throws<InvalidOperationException>(() => ChangeHistory(history, operation, command));
        AssertState(history, 0, 0);

        history.Execute(command);
        if (operation == "Undo")
        {
            history.Undo();
        }

        var callCount = calls.Count;

        Assert.Throws<InvalidOperationException>(() => ChangeHistory(history, operation, command));

        Assert.Equal(callCount, calls.Count);
        AssertState(history, operation == "Undo" ? 0 : 1, operation == "Undo" ? 1 : 0);
        ChangeHistory(history, operation == "Undo" ? "Redo" : "Undo", command);
        Assert.Equal(operation == "Undo" ? "execute:request" : "undo:request", calls[^1]);
    }

    /// <summary>
    /// Verifies that failures propagate unchanged, retain both stacks and allow retrying the same operation.
    /// </summary>
    /// <param name="operation">The operation whose command callback fails.</param>
    [Theory]
    [InlineData("Execute")]
    [InlineData("Undo")]
    [InlineData("Redo")]
    public void FailedOperation_PreservesHistory_AndCanBeRetried(string operation)
    {
        var history = new CommandHistory();
        var calls = new List<string>();
        var first = CreateCommand(calls, "first");
        var second = CreateCommand(calls, "second");
        var third = CreateCommand(calls, "third");
        history.Execute(first);
        history.Execute(second);
        history.Execute(third);
        history.Undo();
        var callCount = calls.Count;
        var command = operation switch
        {
            "Undo" => second,
            "Redo" => third,
            _ => CreateCommand(calls, "new"),
        };
        var originalAction = operation == "Undo" ? command.UndoAction : command.ExecuteAction;
        var expected = new InvalidOperationException("Command failed.");
        Action fail = () => throw expected;
        if (operation == "Undo")
        {
            command.UndoAction = fail;
        }
        else
        {
            command.ExecuteAction = fail;
        }

        var actual = Assert.Throws<InvalidOperationException>(() => ChangeHistory(history, operation, command));

        Assert.Same(expected, actual);
        AssertState(history, 2, 1);
        Assert.Equal(callCount, calls.Count);

        if (operation == "Undo")
        {
            command.UndoAction = originalAction;
        }
        else
        {
            command.ExecuteAction = originalAction;
        }

        ChangeHistory(history, operation, command);

        AssertState(history, operation == "Undo" ? 1 : 3, operation == "Undo" ? 2 : 0);
        Assert.Equal(operation switch
        {
            "Undo" => "undo:second",
            "Redo" => "execute:third",
            _ => "execute:new",
        }, calls[^1]);

        if (operation == "Undo")
        {
            history.Redo();
            history.Redo();
            Assert.Equal(["execute:second", "execute:third"], calls.TakeLast(2));
        }
        else
        {
            history.Undo();
            history.Undo();
            history.Undo();
            Assert.Equal("undo:first", calls[^1]);
        }
    }

    /// <summary>
    /// Verifies that callback reads observe history before the active operation is committed.
    /// </summary>
    /// <param name="operation">The operation whose callback observes history.</param>
    [Theory]
    [InlineData("Execute")]
    [InlineData("Undo")]
    [InlineData("Redo")]
    public void Properties_DescribePreOperationHistory_DuringCallbacks(string operation)
    {
        var history = new CommandHistory();
        var observations = new List<(int Undo, int Redo, bool CanUndo, bool CanRedo)>();

        void Observe()
        {
            observations.Add((history.UndoCount, history.RedoCount, history.CanUndo, history.CanRedo));
        }

        var command = new CallbackCommand(Observe, Observe);
        PrepareOperation(history, operation, command);
        observations.Clear();
        var expected = (history.UndoCount, history.RedoCount, history.CanUndo, history.CanRedo);

        ChangeHistory(history, operation, command);

        Assert.Equal(expected, Assert.Single(observations));
        AssertState(history, operation == "Undo" ? 0 : 1, operation == "Undo" ? 1 : 0);
    }

    /// <summary>
    /// Verifies that every mutating member rejects reentrant calls during execute, undo and redo callbacks.
    /// </summary>
    /// <param name="operation">The outer operation.</param>
    /// <param name="nestedOperation">The operation attempted from its callback.</param>
    [Theory]
    [InlineData("Execute", "Execute")]
    [InlineData("Execute", "Undo")]
    [InlineData("Execute", "Redo")]
    [InlineData("Execute", "Clear")]
    [InlineData("Undo", "Execute")]
    [InlineData("Undo", "Undo")]
    [InlineData("Undo", "Redo")]
    [InlineData("Undo", "Clear")]
    [InlineData("Redo", "Execute")]
    [InlineData("Redo", "Undo")]
    [InlineData("Redo", "Redo")]
    [InlineData("Redo", "Clear")]
    public void Mutation_RejectsReentrantChanges_WithoutChangingOuterOperation(string operation, string nestedOperation)
    {
        var history = new CommandHistory();
        var nestedCalls = new List<string>();
        var nestedCommand = CreateCommand(nestedCalls, "nested");
        var reenter = false;
        var reentryCount = 0;

        void Reenter()
        {
            if (reenter)
            {
                reentryCount++;
                Assert.Throws<InvalidOperationException>(() => ChangeHistory(history, nestedOperation, nestedCommand));
            }
        }

        var command = new CallbackCommand(Reenter, Reenter);
        PrepareOperation(history, operation, command);
        reenter = true;

        ChangeHistory(history, operation, command);

        Assert.Equal(1, reentryCount);
        Assert.Empty(nestedCalls);
        AssertState(history, operation == "Undo" ? 0 : 1, operation == "Undo" ? 1 : 0);
    }

    /// <summary>
    /// Verifies that an unhandled reentrancy failure releases the guard and leaves the history reusable.
    /// </summary>
    [Fact]
    public void Execute_ReleasesGuard_WhenReentrantMutationExceptionPropagates()
    {
        var history = new CommandHistory();
        var calls = new List<string>();
        var command = new CallbackCommand(history.Clear, history.Clear);

        Assert.Throws<InvalidOperationException>(() => history.Execute(command));
        AssertState(history, 0, 0);

        history.Execute(CreateCommand(calls, "next"));
        history.Undo();
        history.Redo();
        history.Clear();

        AssertState(history, 0, 0);
        Assert.Equal(new[] { "execute:next", "undo:next", "execute:next" }, calls);
    }

    /// <summary>
    /// Verifies that clearing both branches forgets commands without invoking them or changing their receiver.
    /// </summary>
    [Fact]
    public void Clear_ForgetsBothStacks_WithoutCallingCommands_AndAllowsReuse()
    {
        var history = new CommandHistory();
        var calls = new List<string>();
        history.Execute(CreateCommand(calls, "first"));
        history.Execute(CreateCommand(calls, "second"));
        history.Undo();
        var expectedCalls = calls.ToArray();

        history.Clear();
        history.Clear();

        AssertState(history, 0, 0);
        Assert.Equal(expectedCalls, calls);
        Assert.Throws<InvalidOperationException>(() => history.Undo());
        Assert.Throws<InvalidOperationException>(() => history.Redo());

        history.Execute(CreateCommand(calls, "next"));
        history.Undo();
        AssertState(history, 0, 1);
        Assert.Equal(["execute:next", "undo:next"], calls.TakeLast(2));
    }

    /// <summary>
    /// Verifies that independent invokers never share history.
    /// </summary>
    [Fact]
    public void Histories_KeepTheirEntriesIndependent()
    {
        var first = new CommandHistory();
        var second = new CommandHistory();
        var calls = new List<string>();
        first.Execute(CreateCommand(calls, "first"));
        second.Execute(CreateCommand(calls, "second"));

        first.Undo();
        second.Clear();
        first.Redo();

        AssertState(first, 1, 0);
        AssertState(second, 0, 0);
        Assert.Equal(new[] { "execute:first", "execute:second", "undo:first", "execute:first" }, calls);
    }

    private static void AssertState(CommandHistory history, int undoCount, int redoCount)
    {
        Assert.Equal(undoCount, history.UndoCount);
        Assert.Equal(redoCount, history.RedoCount);
        Assert.Equal(undoCount > 0, history.CanUndo);
        Assert.Equal(redoCount > 0, history.CanRedo);
    }

    private static CallbackCommand CreateCommand(List<string> calls, string name)
    {
        return new CallbackCommand(() => calls.Add($"execute:{name}"), () => calls.Add($"undo:{name}"));
    }

    private static void PrepareOperation(CommandHistory history, string operation, IUndoableCommand command)
    {
        if (operation != "Execute")
        {
            history.Execute(command);
        }

        if (operation == "Redo")
        {
            history.Undo();
        }
    }

    private static void ChangeHistory(CommandHistory history, string operation, IUndoableCommand command)
    {
        switch (operation)
        {
            case "Execute":
                history.Execute(command);
                break;
            case "Undo":
                history.Undo();
                break;
            case "Redo":
                history.Redo();
                break;
            case "Clear":
                history.Clear();
                break;
            default:
                throw new ArgumentException($"Unknown history operation '{operation}'.", nameof(operation));
        }
    }

    private sealed class CallbackCommand : IUndoableCommand
    {
        public CallbackCommand(Action execute, Action undo)
        {
            ExecuteAction = execute;
            UndoAction = undo;
        }

        public Action ExecuteAction { get; set; }

        public Action UndoAction { get; set; }

        public void Execute()
        {
            ExecuteAction();
        }

        public void Undo()
        {
            UndoAction();
        }
    }
}
