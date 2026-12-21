// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0

using Broiler.UI;
using Broiler.UI.TabView;
using Broiler.UI.TabView.Standard;

namespace Broiler.Mail.Application.Views;

internal static class MailTabs
{
    internal static StandardTabView Create(string name, double headerPadding = 12)
    {
        var tabs = new StandardTabView
        {
            AccessibleName = name,
            HeaderPaddingX = headerPadding,
            PreferredSize = default,
            InactiveContentPolicy = UiTabContentLifetimePolicy.CollapseInactive,
        };
        // Apply visibility before the next measure pass. StandardTabView applies
        // its lifetime policy during arrangement, after a scrolling form measures.
        tabs.SelectionChanged += (_, e) =>
        {
            if (e.OldIndex < 0 || tabs.Tabs[e.OldIndex].Content is not { } previous) return;
            var session = tabs.Session;
            bool hadFocus = session?.FocusedElement is { } focused && focused.IsDescendantOf(previous);
            previous.Visibility = UiVisibility.Collapsed;
            if (tabs.SelectedTab?.Content is { } selected) selected.Visibility = UiVisibility.Visible;
            if (hadFocus && session is not null) FocusNavigation.FocusAndReveal(session, tabs);
        };
        return tabs;
    }

    internal static UiTabItem AddPage(this StandardTabView tabs, string id, string header, UiElement content)
    {
        content.Visibility = tabs.Tabs.Count == 0 ? UiVisibility.Visible : UiVisibility.Collapsed;
        return tabs.AddTab(id, header, content);
    }
}
