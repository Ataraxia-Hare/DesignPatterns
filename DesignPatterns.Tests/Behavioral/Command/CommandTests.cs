using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for the Command contracts and <see cref="Command{TReceiver}"/> receiver binding.
/// </summary>
public class CommandTests
{
    /// <summary>
    /// Verifies that a missing receiver is rejected with the offending parameter name.
    /// </summary>
    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenReceiverIsNull()
    {
        Assert.Throws<ArgumentNullException>("receiver", () => new AppendCommand(null!, "text"));
    }

    /// <summary>
    /// Verifies that constructing a command captures its request without invoking the receiver.
    /// </summary>
    [Fact]
    public void Constructor_DoesNotExecuteRequest()
    {
        var receiver = new TextBuffer();

        _ = new AppendCommand(receiver, "text");

        Assert.Equal(string.Empty, receiver.Text);
    }

    /// <summary>
    /// Verifies that the protected receiver remains the exact instance supplied by the caller.
    /// </summary>
    [Fact]
    public void Receiver_ReturnsOriginalInstance_ForTheWholeLifetime()
    {
        var receiver = new TextBuffer();
        var command = new AppendCommand(receiver, "text");

        Assert.Same(receiver, command.CurrentReceiver);

        command.Execute();

        Assert.Same(receiver, command.CurrentReceiver);
    }

    /// <summary>
    /// Verifies that requests capture different arguments while sharing one receiver.
    /// </summary>
    [Fact]
    public void Execute_UsesCapturedArguments_AndSharedReceiver()
    {
        var receiver = new TextBuffer();
        ICommand first = new AppendCommand(receiver, "Hello");
        ICommand second = new AppendCommand(receiver, ", commands!");

        second.Execute();
        first.Execute();

        Assert.Equal(", commands!Hello", receiver.Text);
    }

    /// <summary>
    /// Verifies that a receiver is used as it is at execution time rather than copied at construction.
    /// </summary>
    [Fact]
    public void Execute_UsesCurrentReceiverState_WhenExecutionIsDeferred()
    {
        var receiver = new TextBuffer();
        var command = new AppendCommand(receiver, " later");
        receiver.Append("Changed");

        command.Execute();

        Assert.Equal("Changed later", receiver.Text);
    }

    /// <summary>
    /// Verifies that requests bound to different receivers do not affect each other.
    /// </summary>
    [Fact]
    public void Execute_LeavesOtherReceiversUnchanged()
    {
        var first = new TextBuffer();
        var second = new TextBuffer();
        var command = new AppendCommand(first, "one");
        _ = new AppendCommand(second, "two");

        command.Execute();

        Assert.Equal("one", first.Text);
        Assert.Equal(string.Empty, second.Text);
    }

    /// <summary>
    /// Verifies that the common contract accepts commands both with and without the receiver base class.
    /// </summary>
    [Fact]
    public void ICommand_InvokesDifferentConcreteCommands_WithoutKnowingTheirReceivers()
    {
        var receiver = new TextBuffer();
        ICommand[] commands =
        [
            new AppendCommand(receiver, "Hello"),
            new ReplaceCommand(receiver, "Replaced"),
            new AppendCommand(receiver, "!")
        ];

        foreach (var command in commands)
        {
            command.Execute();
        }

        Assert.Equal("Replaced!", receiver.Text);
    }

    /// <summary>
    /// Verifies that the base class does not impose a one-shot execution policy.
    /// </summary>
    [Fact]
    public void Execute_CanBeRepeated_WhenConcreteCommandSupportsIt()
    {
        var receiver = new TextBuffer();
        var command = new AppendCommand(receiver, "again");

        command.Execute();
        command.Execute();

        Assert.Equal("againagain", receiver.Text);
    }

    /// <summary>
    /// Verifies that receiver exceptions reach the invoker without being wrapped or swallowed.
    /// </summary>
    [Fact]
    public void Execute_PropagatesOriginalReceiverException()
    {
        var expected = new InvalidOperationException("Receiver failed.");
        var command = new AppendCommand(new FailingBuffer(expected), "text");

        var actual = Assert.Throws<InvalidOperationException>(() => command.Execute());

        Assert.Same(expected, actual);
    }

    /// <summary>
    /// Verifies that a reversible command also fulfils the ordinary execution contract.
    /// </summary>
    [Fact]
    public void IUndoableCommand_IsAnICommand_AndCanReapplyAfterUndo()
    {
        var receiver = new TextBuffer();
        IUndoableCommand command = new ReplaceCommand(receiver, "replacement");
        ICommand request = command;

        request.Execute();
        Assert.Equal("replacement", receiver.Text);

        command.Undo();
        Assert.Equal(string.Empty, receiver.Text);

        request.Execute();
        Assert.Equal("replacement", receiver.Text);
    }

    private interface ITextBuffer
    {
        void Append(string text);
    }

    private sealed class TextBuffer : ITextBuffer
    {
        public string Text { get; set; } = string.Empty;

        public void Append(string text)
        {
            Text += text;
        }
    }

    private sealed class FailingBuffer : ITextBuffer
    {
        private readonly Exception _exception;

        public FailingBuffer(Exception exception)
        {
            _exception = exception;
        }

        public void Append(string text)
        {
            throw _exception;
        }
    }

    private sealed class AppendCommand : Command<ITextBuffer>
    {
        private readonly string _text;

        public AppendCommand(ITextBuffer receiver, string text) : base(receiver)
        {
            _text = text;
        }

        public ITextBuffer CurrentReceiver
        {
            get { return Receiver; }
        }

        public override void Execute()
        {
            Receiver.Append(_text);
        }
    }

    private sealed class ReplaceCommand : IUndoableCommand
    {
        private readonly TextBuffer _receiver;
        private readonly string _text;
        private string _previousText = string.Empty;

        public ReplaceCommand(TextBuffer receiver, string text)
        {
            _receiver = receiver;
            _text = text;
        }

        public void Execute()
        {
            _previousText = _receiver.Text;
            _receiver.Text = _text;
        }

        public void Undo()
        {
            _receiver.Text = _previousText;
        }
    }
}
