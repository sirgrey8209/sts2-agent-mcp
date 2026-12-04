using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using Sts2AgentMcp.Game;
using Sts2AgentMcp.View;

namespace Sts2AgentMcp.Screens;

/// <summary>
/// The game's own "choose a card" screen (e.g. Neow's Lead Paperweight, a potion's "choose 1 of 3"). It shows when the
/// card selector is not taking selections (the in-game chat lets the player pick on the game's screens).
/// </summary>
internal sealed class NativeChooseCardHandler : IScreenHandler
{
    public string Kind => "choose_card";

    public bool Matches(GameCtx ctx) => ctx.Screen is NChooseACardSelectionScreen;

    private static List<NCardHolder> Cards(NChooseACardSelectionScreen screen) =>
        Ui.FindAllByPosition<NCardHolder>(screen).Where(h => h.CardModel != null && Ui.IsVisible(h)).ToList();

    private static NClickableControl? Skip(NChooseACardSelectionScreen screen) =>
        Ui.GetField(screen, "_skipButton") is NClickableControl skip && Ui.IsActionable(skip) ? skip : null;

    public ScreenView Render(GameCtx ctx, bool full)
    {
        var view = new ScreenView(Kind);
        var screen = (NChooseACardSelectionScreen)ctx.Screen!;
        var cards = Cards(screen);
        view.Add("choose 1 card (the game's own selection screen)");
        for (int i = 0; i < cards.Count; i++)
            view.Add($"  {i} {Fmt.PlainCard(cards[i].CardModel!)}");
        view.Actions = "choose <i>" + (Skip(screen) != null ? " · skip" : "");
        return view;
    }

    public Godot.Control? Target(GameCtx ctx, int index) =>
        ctx.Screen is NChooseACardSelectionScreen s && Cards(s) is var c && index >= 0 && index < c.Count ? c[index] : null;

    public ExecResult Execute(GameCtx ctx, ActionSpec action)
    {
        var screen = (NChooseACardSelectionScreen)ctx.Screen!;
        switch (action.Verb)
        {
            case "choose":
            {
                var cards = Cards(screen);
                int? i = action.IntArg(0);
                if (i == null || i < 0 || i >= cards.Count) return ExecResult.Fail($"choose 0-{cards.Count - 1}");
                var holder = cards[i.Value];
                holder.EmitSignal(NCardHolder.SignalName.Pressed, holder);
                return ExecResult.Ok(SettleMode.ScreenChange);
            }
            case "skip":
            {
                if (Skip(screen) is not { } skip) return ExecResult.Fail("this selection cannot be skipped");
                skip.ForceClick();
                return ExecResult.Ok(SettleMode.ScreenChange);
            }
            default:
                return ExecResult.Fail($"unknown choose-card action '{action.Verb}'");
        }
    }
}

/// <summary>
/// The game's own card grid selection (pick cards from the deck to upgrade, remove, transform, ...). Shown so an agent
/// sees what the player is choosing from; the player picks and confirms on the screen.
/// </summary>
internal sealed class NativeCardGridHandler : IScreenHandler
{
    public string Kind => "card_grid";

    public bool Matches(GameCtx ctx) => ctx.Screen is NCardGridSelectionScreen;

    public ScreenView Render(GameCtx ctx, bool full)
    {
        var view = new ScreenView(Kind);
        var screen = (NCardGridSelectionScreen)ctx.Screen!;
        var cards = Ui.FindAllByPosition<NCardHolder>(screen).Where(h => h.CardModel != null).Select(h => h.CardModel!).ToList();
        view.Add($"card selection on the game's screen ({screen.GetType().Name.Replace("Screen", "")}), {cards.Count} cards:");
        foreach (var group in cards.GroupBy(c => Fmt.PlainCard(c)))
            view.Add($"  {group.Key}" + (group.Count() > 1 ? $" x{group.Count()}" : ""));
        view.Actions = "(the player picks and confirms on the game's screen)";
        return view;
    }

    public ExecResult Execute(GameCtx ctx, ActionSpec action) =>
        ExecResult.Fail("this selection is made by the player on the game's screen; say which card to pick and why");
}
