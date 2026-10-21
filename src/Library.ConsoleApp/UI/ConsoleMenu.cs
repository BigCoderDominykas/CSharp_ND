namespace Library.ConsoleApp.UI;

internal sealed class ConsoleMenu(string title)
{
    private readonly Dictionary<char, (string Label, Action Handler)> _entries = new();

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
                try
                {
                    chosen.Handler();
                }
                catch (Exception ex) when (ex is ArgumentException or FormatException or InvalidOperationException)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                }
            }
        }
        catch (InputEndedException)
        {
            // ivestis baigesi - tiesiog iseiname
        }
    }
}
