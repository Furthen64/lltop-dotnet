using System.Drawing;
using System.Text;
using Terminal.Gui.Drawing;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using TuiAttribute = Terminal.Gui.Drawing.Attribute;

internal sealed class AppTabStrip : View
{
    private static readonly string[] Tabs = ["Main", "Edit llama.cpp", "Crashes", "Diagnostics", "About"];
    private int selectedIndex;

    internal AppTabStrip()
    {
        Height = 1;
        CanFocus = true;
    }

    internal event Action<int>? SelectedIndexChanged;

    internal int SelectedIndex
    {
        get => selectedIndex;
        set
        {
            var next = Math.Clamp(value, 0, Tabs.Length - 1);
            if (selectedIndex == next) return;
            selectedIndex = next;
            SetNeedsDraw();
            SelectedIndexChanged?.Invoke(selectedIndex);
        }
    }

    protected override bool OnDrawingContent(DrawContext? context)
    {
        var normal = GetScheme().Normal;
        SetAttribute(normal);
        FillRect(new Rectangle(0, 0, Viewport.Width, 1), new Rune(' '));

        var x = 0;
        for (var index = 0; index < Tabs.Length; index++)
        {
            var label = $" {Tabs[index]} ";
            if (x + label.Length > Viewport.Width) break;
            SetAttribute(index == selectedIndex
                ? new TuiAttribute(LltopTheme.SelectedText, LltopTheme.SelectedBackground, TextStyle.Bold)
                : new TuiAttribute(LltopTheme.Muted, normal.Background));
            Move(x, 0);
            AddStr(label);
            x += label.Length + 1;
        }
        return true;
    }

    protected override bool OnMouseEvent(Mouse mouse)
    {
        if (!mouse.Flags.HasFlag(MouseFlags.LeftButtonClicked) || mouse.Position is not { } position) return false;
        var x = 0;
        for (var index = 0; index < Tabs.Length; index++)
        {
            var width = Tabs[index].Length + 2;
            if (position.X >= x && position.X < x + width)
            {
                SetFocus();
                SelectedIndex = index;
                return true;
            }
            x += width + 1;
        }
        return false;
    }
}
