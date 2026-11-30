using Library.Core.Exceptions;

namespace Library.ConsoleApp.UI;

internal sealed class MenuCommandEventArgs(char key, string label, bool failed) : EventArgs
{
    public char Key { get; } = key;
    public string Label { get; } = label;
    public bool Failed { get; } = failed;
}

internal sealed class ConsoleMenu(string title)
{
    private readonly Dictionary<char, (string Label, Action Handler)> _entries = new();

    // Kyla po kiekvieno ivykdyto meniu punkto (net jei jis baigesi klaida)
    public event EventHandler<MenuCommandEventArgs>? CommandExecuted;

    public ConsoleMenu Add(char key, string label, Action handler)
    {
        _entries.Add(key, (label, handler));
        return this;
    }

    public void Run(Func<string>? statusLine = null)
    {
        try
        {
            while (true)
            {
                Console.WriteLine($"\n===== {title} =====");
                Console.WriteLine(statusLine?.Invoke());
                foreach (var (key, entry) in _entries)
                    Console.WriteLine($" {key}) {entry.Label}");
                Console.WriteLine(" q) Quit");

                var input = Input.ReadLine("> ");
                if (input is "q" or "Q")
                    return;
                if (input.Length == 0 || !_entries.TryGetValue(input[0], out var chosen))
                {
                    Console.WriteLine($"Unknown option '{input}'.");
                    continue;
                }

                Console.WriteLine($"\n--- {chosen.Label} ---");
                bool failed = false;
                try
                {
                    chosen.Handler();
                }
                catch (LibraryException ex)
                {
                    failed = true;
                    Console.WriteLine($"Error: {ex.Message}");
                }
                catch (Exception ex) when (ex is ArgumentException or FormatException or InvalidOperationException)
                {
                    failed = true;
                    Console.WriteLine($"Error: {ex.Message}");
                }

                CommandExecuted?.Invoke(this, new MenuCommandEventArgs(input[0], chosen.Label, failed));
            }
        }
        catch (InputEndedException)
        {
            // ivestis baigesi - tiesiog iseiname
        }
    }
}
