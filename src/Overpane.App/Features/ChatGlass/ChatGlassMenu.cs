using System.Windows.Controls;
using Overpane.Core.Hotkeys;
using Overpane.Core.Settings;

namespace Overpane.App.Features.ChatGlass;

/// <summary>The "More options" menu of the ChatGPT Glass window, rebuilt on each open so its checks are current.</summary>
internal static class ChatGlassMenu
{
    /// <summary>Background tint choices offered in the menu (CGG-007).</summary>
    private static readonly int[] DimChoices = [0, 15, 30, 50, 70];

    public static ContextMenu Build(ChatGlassController controller, OverpaneSettings settings)
    {
        var chat = settings.ChatGlass;
        var menu = new ContextMenu();

        menu.Items.Add(Check("_Glass", chat.GlassEnabled, controller.ToggleGlass, Gesture(settings.Hotkeys.ToggleGlass)));

        var dim = new MenuItem { Header = "_Background tint" };
        foreach (var percent in DimChoices)
        {
            var header = percent == 0 ? "None (fully clear)" : $"{percent}%";
            dim.Items.Add(Check(header, chat.BackgroundDimPercent == percent, () => controller.Update(c => c.BackgroundDimPercent = percent)));
        }

        menu.Items.Add(dim);
        menu.Items.Add(Check("Text _halo", chat.TextHalo, () => controller.Update(c => c.TextHalo = !c.TextHalo)));

        var theme = new MenuItem { Header = "_Page theme" };
        theme.Items.Add(Check("Dark", chat.Theme == ChatGlassTheme.Dark, () => controller.Update(c => c.Theme = ChatGlassTheme.Dark)));
        theme.Items.Add(Check("Follow Windows", chat.Theme == ChatGlassTheme.System, () => controller.Update(c => c.Theme = ChatGlassTheme.System)));
        theme.Items.Add(Check("Light", chat.Theme == ChatGlassTheme.Light, () => controller.Update(c => c.Theme = ChatGlassTheme.Light)));
        menu.Items.Add(theme);

        menu.Items.Add(Check("Keep on _top", chat.KeepOnTop, () => controller.Update(c => c.KeepOnTop = !c.KeepOnTop)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("_Reload", controller.Reload, "F5"));
        menu.Items.Add(Item("ChatGPT _home", controller.GoHome));
        menu.Items.Add(Item("Open in _browser", controller.OpenCurrentPageInBrowser));
        menu.Items.Add(Item("Edit _custom style…", controller.EditUserStyleSheet));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("_Settings…", controller.ShowSettings));
        menu.Items.Add(Item("E_xit", controller.ExitApp));
        return menu;
    }

    private static string? Gesture(KeyChord chord) => chord.IsNone ? null : chord.ToString();

    private static MenuItem Item(string header, Action onClick, string? gesture = null)
    {
        var item = new MenuItem { Header = header, InputGestureText = gesture ?? string.Empty };
        item.Click += (_, _) => onClick();
        return item;
    }

    private static MenuItem Check(string header, bool isChecked, Action onClick, string? gesture = null)
    {
        var item = Item(header, onClick, gesture);
        item.IsChecked = isChecked;
        return item;
    }
}
