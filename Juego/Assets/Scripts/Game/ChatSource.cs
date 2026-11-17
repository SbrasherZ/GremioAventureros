using System.Collections.Generic;

// Where viewer chat comes from and where the guild's answers go. The game polls it once per frame on the main thread.
// A real stream chat (e.g. Twitch) implements this: buffer incoming messages from its own thread, hand them out in TryRead,
// and send Reply as a chat message. userId must be stable across sessions (it binds the viewer to their saved adventurer).
public interface IChatSource
{
    bool TryRead(out (string userId, string userName, string text) message);
    void Reply(string text);
}

// Chat typed by the developer in the F2 panel or fed by the tests. The user id is the lower-cased name.
public class SimulatedChat : IChatSource
{
    public const string DefaultUser = "prueba";
    const int MaxLines = 100;
    readonly Queue<(string, string, string)> incoming = new Queue<(string, string, string)>();
    public readonly List<string> Lines = new List<string>(); // what viewers said and what the guild answered, for the panel
    // shortcut: unbounded, for the tests; the simulated chat only lives in development sessions.
    public readonly List<string> Replies = new List<string>();

    public void Send(string userName, string text)
    {
        incoming.Enqueue((userName.ToLowerInvariant(), userName, text));
        Add($"{userName}: {text}");
    }

    // "pepe: !invocar guerrero" speaks as pepe; a line without a user before the colon speaks as DefaultUser.
    public void SendLine(string line)
    {
        int colon = line.IndexOf(':');
        string user = colon > 0 ? line.Substring(0, colon).Trim() : "";
        bool named = user.Length > 0 && !user.StartsWith("!");
        Send(named ? user : DefaultUser, (named ? line.Substring(colon + 1) : line).Trim());
    }

    public bool TryRead(out (string userId, string userName, string text) message) => incoming.TryDequeue(out message);

    public void Reply(string text)
    {
        Replies.Add(text);
        Add("» " + text);
    }

    void Add(string line)
    {
        Lines.Add(line);
        if (Lines.Count > MaxLines) Lines.RemoveAt(0);
    }
}
