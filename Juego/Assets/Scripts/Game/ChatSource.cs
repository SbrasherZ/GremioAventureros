using System.Collections.Generic;

// Where viewer chat comes from and where the guild's answers go. The game polls it once per frame on the main thread.
// A real stream chat (e.g. Twitch) implements this: buffer incoming messages from its own thread, hand them out in TryRead,
// and send Reply as a chat message. userId must be stable across sessions (it binds the viewer to their saved adventurer).
public interface IChatSource
{
    bool TryRead(out (string userId, string userName, string text) message);
    void Reply(string text);
    bool IsModerator(string userId);
    bool IsSubscriber(string userId);
}

// A live connection to a stream platform's chat (Twitch, Kick): what the options status line and the reply feed need.
// TwitchStatus is shared by every platform.
public interface IChatLink : IChatSource, System.IDisposable
{
    string Platform { get; }
    string Channel { get; }
    TwitchStatus Status { get; }
    string LastError { get; }
    List<(string text, float time)> RecentReplies { get; }
}

// Chat typed by the developer in the F2 panel or fed by the tests. The user id is the lower-cased name.
public class SimulatedChat : IChatSource
{
    public const string DefaultUser = "prueba";
    const string PanelBossUser = "jefe";
    const string PanelModUser = "mod";
    const string PanelSubUser = "sub";
    const int MaxLines = 100;
    readonly Queue<(string, string, string)> incoming = new Queue<(string, string, string)>();
    public readonly HashSet<string> Subscribers = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
    public readonly HashSet<string> Moderators = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
    public readonly List<string> Lines = new List<string>(); // what viewers said and what the guild answered, for the panel
    // shortcut: unbounded, for the tests; the simulated chat only lives in development sessions.
    public readonly List<string> Replies = new List<string>();

    public bool IsModerator(string userId) => !string.IsNullOrEmpty(userId) && Moderators.Contains(userId);

    public bool IsSubscriber(string userId) => !string.IsNullOrEmpty(userId) && Subscribers.Contains(userId);

    public void Send(string userName, string text)
    {
        incoming.Enqueue((userName.ToLowerInvariant(), userName, text));
        Add($"{userName}: {text}");
    }

    // "pepe: !invocar guerrero" speaks as pepe; a line without a user before the colon speaks as DefaultUser.
    // Lines typed from "jefe" or "mod" in the F2 panel count as channel moderators, from "sub" as a subscriber.
    public void SendLine(string line)
    {
        int colon = line.IndexOf(':');
        string user = colon > 0 ? line.Substring(0, colon).Trim() : "";
        bool named = user.Length > 0 && !user.StartsWith("!");
        string sender = named ? user : DefaultUser;
        if (named && (sender.Equals(PanelBossUser, System.StringComparison.OrdinalIgnoreCase)
            || sender.Equals(PanelModUser, System.StringComparison.OrdinalIgnoreCase)))
            Moderators.Add(sender.ToLowerInvariant());
        if (named && sender.Equals(PanelSubUser, System.StringComparison.OrdinalIgnoreCase)) Subscribers.Add(sender);
        Send(sender, (named ? line.Substring(colon + 1) : line).Trim());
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
