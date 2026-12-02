using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class MediatorSample
{
    public static void Run()
    {
        var dialog = new LoginDialog();

        Console.WriteLine("-- Coordinate form controls through a mediator --");
        PrintState("Initial", dialog);
        dialog.UserName.SetText("alice");
        PrintState("User name entered", dialog);
        dialog.Password.SetText("demo-password");
        PrintState("Password entered", dialog);

        Console.WriteLine("-- A button reports an event without knowing the text fields --");
        dialog.Submit.Click();
        PrintState("Submitted", dialog);
        dialog.Password.SetText(string.Empty);
        PrintState("Password cleared", dialog);

        Console.WriteLine("-- Another dialog has independent colleagues and coordination state --");
        PrintState("Second dialog", new LoginDialog());
    }

    private static void PrintState(string step, LoginDialog dialog)
    {
        Console.WriteLine($"{step}: submit enabled = {dialog.Submit.IsEnabled}; status = {dialog.Status}");
    }

    private enum DialogEvent
    {
        Changed,
        Clicked,
    }

    private sealed class LoginDialog : Mediator<DialogEvent>
    {
        public LoginDialog()
        {
            UserName = new TextField(this);
            Password = new TextField(this);
            Submit = new Button(this);
        }

        public TextField UserName { get; }

        public TextField Password { get; }

        public Button Submit { get; }

        public string Status { get; private set; } = "Waiting for credentials";

        protected override void OnNotify(object sender, DialogEvent notification)
        {
            if (notification == DialogEvent.Changed
                && (ReferenceEquals(sender, UserName) || ReferenceEquals(sender, Password)))
            {
                Submit.IsEnabled = !string.IsNullOrWhiteSpace(UserName.Text)
                                   && !string.IsNullOrWhiteSpace(Password.Text);
                Status = Submit.IsEnabled ? "Ready to submit" : "Waiting for credentials";
            }
            else if (notification == DialogEvent.Clicked && ReferenceEquals(sender, Submit))
            {
                Status = $"Submitted for {UserName.Text}";
            }
            else
            {
                throw new InvalidOperationException("The dialog does not support this sender and notification.");
            }
        }
    }

    private sealed class TextField : Colleague<DialogEvent>
    {
        public TextField(IMediator<DialogEvent> mediator) : base(mediator)
        {
        }

        public string Text { get; private set; } = string.Empty;

        public void SetText(string text)
        {
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Notify(DialogEvent.Changed);
        }
    }

    private sealed class Button : Colleague<DialogEvent>
    {
        public Button(IMediator<DialogEvent> mediator) : base(mediator)
        {
        }

        public bool IsEnabled { get; set; }

        public void Click()
        {
            if (!IsEnabled)
            {
                throw new InvalidOperationException("A disabled button cannot be clicked.");
            }

            Notify(DialogEvent.Clicked);
        }
    }
}
