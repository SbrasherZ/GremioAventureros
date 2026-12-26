using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// One panel of the hall, with its own state. What it takes from the hall is listed here and nowhere else.
public abstract class GuildPanel
{
    protected readonly GuildBootstrap hall;
    protected GuildPanel(GuildBootstrap hall) { this.hall = hall; }

    protected Guild guild => hall.Guild;
    protected System.Random rng => hall.Rng;
    protected void Save() => hall.Save();
    protected void ClosePanel() => hall.ClosePanel();
    protected void Promote() => hall.Promote();

    public virtual void Opened() { }
    public virtual void Tick(Keyboard k) { } // every frame, open or not; k is null without a keyboard
    public virtual void DrawAlways() { }     // notices shown over the hall, open or not
    public abstract void Draw();
}
