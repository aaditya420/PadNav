using System.Collections.Generic;
using System.Windows.Controls;

namespace PadNav.Views.Menu;

/// <summary>A tab of the menu: its scrollable content, selectable tiles and current selection.</summary>
internal sealed class MenuTab
{
    public MenuTab(string name, ScrollViewer scroll)
    {
        Name = name;
        Scroll = scroll;
    }

    public string Name { get; }

    public ScrollViewer Scroll { get; }

    public List<Button> Items { get; } = [];

    public Button? Selected { get; set; }

    public TextBlock? Label { get; set; }

    public Border? Underline { get; set; }
}
