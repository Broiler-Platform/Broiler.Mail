// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   7
// Annotated:        0/7
// Exempt:           4
// Human-reviewed:   0/7
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       7
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Graphics.Geometry;
using Broiler.Graphics.Text;
using Broiler.Input.Keyboard;
using Broiler.Input.Mouse;
using Broiler.UI;
using Broiler.UI.Menu;
using Broiler.UI.Menu.Standard;

namespace Broiler.Mail.Application.Views;

internal sealed class MailContextMenu : UiElement
{
    internal StandardMenu Menu { get; } = new()
    {
        PresentationMode = UiMenuPresentationMode.ContextMenu,
        PopupWidth = 240,
    };

    internal MailContextMenu(string name)
    {
        Menu.AccessibleName = name;
        AddChild(Menu);
        Menu.ItemInvoked += UiAsync.Handler<UiMenuItemInvokedEventArgs>(async (_, e) =>
        {
            var invoke = _invoke;
            if (Session is not { } session || invoke is null) return;
            // StandardMenu restores focus after raising ItemInvoked.
            await Task.Yield();
            if (!IsDisposed && Session == session) await invoke(e.Item.Id);
        });
    }

    private Func<string, Task>? _invoke;
    private BRect _anchor;

    internal bool Open(UiElement owner, BRect anchor, IEnumerable<UiMenuItem> items, Func<string, Task> invoke)
    {
        if (Menu.IsOpen || !owner.CanFocus || owner.Session != Session) return false;
        Menu.SetItems(items);
        _invoke = invoke;
        Menu.ItemHeight = Math.Max(26, BTextMeasurer.GetLineHeight(Menu.Font) + 6);
        _anchor = anchor;
        Menu.PopupAnchorBounds = anchor;
        ArrangeMenu();
        Session!.SetFocus(owner);
        return Menu.OpenPopup();
    }

    internal static bool IsPointer(UiInputEvent input) => input.Kind == UiInputEventKind.PointerButton &&
        input.MouseButton == MouseButton.Right && input.MouseButtonTransition == MouseButtonTransition.Down;

    internal static bool IsKeyboard(UiInputEvent input) => input.Kind == UiInputEventKind.KeyboardKey &&
        input.KeyTransition == KeyboardKeyTransition.Down &&
        (input.KeyModifiers == KeyboardModifierState.None && input.NativeKeyCode == 0x5D ||
         input.KeyModifiers.HasFlag(KeyboardModifierState.Shift) &&
         !input.KeyModifiers.HasFlag(KeyboardModifierState.Control) && !input.KeyModifiers.HasFlag(KeyboardModifierState.Alt) &&
         input.NativeKeyCode == 0x79);

    protected override void ArrangeCore(BRect finalRect) => ArrangeMenu();

    private void ArrangeMenu() => Menu.Arrange(new BRect(_anchor.Left, _anchor.Bottom, 0, 0));

    protected override void Dispose(bool disposing)
    {
        if (disposing && Menu.IsOpen) Menu.ClosePopup();
        base.Dispose(disposing);
    }
}
