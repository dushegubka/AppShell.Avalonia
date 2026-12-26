namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using Examples;
using Overlays.Hosting;

internal static class PanelActions
{
    internal static void Verify(RecipeId id, DemoProbe ui)
    {
        var host = ui.All<AppShellOverlayHost>().Single();
        switch (id)
        {
            case RecipeId.AdaptiveAddress:
            case RecipeId.Shortcut:
            case RecipeId.GestureSet:
                VerifyEditor(id, ui, host);
                break;
            case RecipeId.Filters:
            case RecipeId.SheetWidth:
                VerifyFilters(id, ui, host);
                break;
            case RecipeId.Grip:
            case RecipeId.SheetStops:
                VerifyStops(id, ui, host);
                break;
            default:
                VerifyPopup(id, ui, host);
                break;
        }
    }

    private static void VerifyFilters(RecipeId id, DemoProbe ui, AppShellOverlayHost host)
    {
        if (id == RecipeId.SheetWidth)
        {
            ui.All<NumericUpDown>().Single().Value = 320;
            ui.Click("Right");
            ui.Click("Filters");
            ui.Wait(() => host.BottomSheet is not null, "Width example did not present a sheet.");
            ui.Expect(host.BottomSheetHorizontalAlignment == global::Avalonia.Layout.HorizontalAlignment.Right,
                "The sheet alignment did not change.");
            ui.Wait(() => ui.Button("Apply").Bounds.Width is > 220 and <= 320, "Width limit did not reach the form.");
            ui.Pump(250);
            var apply = ui.Button("Apply");
            ui.Expect(apply.TranslatePoint(default, host)?.X >= host.Bounds.Width - 320,
                "The form must be on the right edge of the host.");
        }
        else
        {
            ui.Wait(() => host.BottomSheet is not null, "Filters did not open.");
            var slider = ui.All<Slider>().Single();
            var drawer = ui.All<DrawerPage>()
                .Single(drawer => drawer.Name == AppShellOverlayHost.BottomSheetDrawerPart);
            var height = drawer.DrawerLength;
            ui.Expect(slider.Focus(), "Height slider should accept keyboard input.");
            SendKey(ui, Key.Right, PhysicalKey.ArrowRight);
            ui.Wait(() => slider.Value > 55 && drawer.DrawerLength > height + 10,
                "The height control did not resize the sheet.");
        }

        ui.Click("Favorites");
        ui.Click("Apply");
        ui.Wait(() => !host.HasModal && ui.Has("2 of 6"), "Applying favorites should show two active folders.");
        ui.Expect(ui.Has("Documents") && ui.Has("Music") && !ui.Has("Pictures"), "Wrong active favorites.");
        ui.Click("Filters");
        ui.Wait(() => host.BottomSheet is not null, "Could not reopen filters.");
        ui.All<ToggleSwitch>().Single(control => host.IsVisualAncestorOf(control)).IsChecked = false;
        ui.Click("Apply");
        ui.Wait(() => !host.HasModal && ui.Has("3 of 6") && ui.Has("Archive"),
            "The archive should reappear when active-only is off.");
    }

    private static void VerifyStops(RecipeId id, DemoProbe ui, AppShellOverlayHost host)
    {
        ui.Click("Show route");
        ui.Wait(() => host.BottomSheet is not null, "The route picker did not open.");
        ui.Pump(250);
        var drawer = ui.All<DrawerPage>().Single(drawer => drawer.Name == AppShellOverlayHost.BottomSheetDrawerPart);
        var initial = drawer.DrawerLength;
        if (id == RecipeId.Grip)
        {
            var thumb = ui.All<Thumb>().Single(AppShellOverlayHost.GetIsBottomSheetResizeHandle);
            ui.Expect(thumb.Focus(), "The sheet handle must be focusable.");
            SendKey(ui, Key.Up, PhysicalKey.ArrowUp);
        }
        else
        {
            ui.Click("25%");
            ui.Wait(() => drawer.DrawerLength < initial - 10, "The 25% stop should reduce sheet height.");
            ui.Click("90%");
        }

        ui.Wait(() => drawer.DrawerLength > initial + 10, "The sheet did not expand to its upper stop.");
        ui.Click("Museum");
        ui.Wait(() => !host.HasModal && ui.Has("Stop  ·  Museum"), "The selected stop was not displayed.");
    }

    private static void SendKey(DemoProbe ui, Key key, PhysicalKey physical,
        RawInputModifiers modifiers = RawInputModifiers.None)
    {
        ui.Window.KeyPress(key, modifiers, physical, null);
        ui.Window.KeyRelease(key, modifiers, physical, null);
        ui.Pump(80);
    }

    private static void VerifyEditor(RecipeId id, DemoProbe ui, AppShellOverlayHost host)
    {
        if (id == RecipeId.AdaptiveAddress)
        {
            ui.Click("Edit address");
            ui.Wait(() => host.HasModal, "The address editor did not open.");
            ui.Expect(host.Bounds.Width >= 700 ? host.Dialog is not null : host.BottomSheet is not null,
                "The editor should follow the host breakpoint.");
        }
        else if (id == RecipeId.Shortcut)
        {
            ui.Click("Rename");
            ui.Wait(() => host.Dialog is not null, "The rename dialog did not open.");
            SendKey(ui, Key.Escape, PhysicalKey.Escape);
            ui.Expect(host.HasModal, "Escape should leave the editor open.");
            SendKey(ui, Key.W, PhysicalKey.W, RawInputModifiers.Control);
            ui.Wait(() => !host.HasModal, "Ctrl+W should close the rename editor.");
            ui.Click("Rename");
            SendKey(ui, Key.Enter, PhysicalKey.Enter, RawInputModifiers.Control);
            ui.Wait(() => !host.HasModal, "The alternate shortcut did not close the rename editor.");
            ui.Click("Rename");
        }
        else
        {
            ui.Click("Open dialog");
            ui.Wait(() => host.Dialog is not null, "The dialog did not open.");
            SendKey(ui, Key.Escape, PhysicalKey.Escape);
            ui.Wait(() => !host.HasModal, "Escape should close the dialog.");
            ui.Click("Open sheet");
            ui.Wait(() => host.BottomSheet is not null, "The sheet did not open.");
            SendKey(ui, Key.Escape, PhysicalKey.Escape);
            ui.Expect(host.BottomSheet is not null, "Escape should leave the sheet open.");
            SendKey(ui, Key.F, PhysicalKey.F, RawInputModifiers.Control | RawInputModifiers.Shift);
            ui.Wait(() => !host.HasModal, "The sheet shortcut did not close the sheet.");
            ui.Click("Open sheet");
        }

        ui.Wait(() => host.HasModal, "The editor did not reopen.");
        ui.Enter(ui.All<TextBox>().Single(), "North");
        ui.Click("Save");
        ui.Wait(() => !host.HasModal && ui.Has("North"), "Saving did not update the page.");
        if (id == RecipeId.AdaptiveAddress && host.Bounds.Width >= 700)
        {
            ui.All<CheckBox>().Single().IsChecked = true;
            ui.Wait(() => host.Bounds.Width < 700, "The narrow preview did not resize the host.");
            ui.Click("Edit address");
            ui.Wait(() => host.BottomSheet is not null, "A narrow preview should open a sheet.");
            ui.Expect(ui.All<TextBox>().Single().Text == "North", "The saved address was lost on resize.");
            ui.Click("Cancel");
            ui.Wait(() => !host.HasModal, "The sheet did not close.");
        }
    }

    private static void VerifyPopup(RecipeId id, DemoProbe ui, AppShellOverlayHost host)
    {
        switch (id)
        {
            case RecipeId.Anchor:
                var anchor = ui.Button("Choose color");
                var original = anchor.Bounds.X;
                ui.Click("Move button");
                ui.Expect(anchor.Bounds.X > original, "Moving the anchor did not change its position.");
                ui.Click("Choose color");
                ui.Click("Mint");
                ui.Wait(() => ui.Has("#0F927C"), "The selected color was not applied.");
                break;
            case RecipeId.PopupSwap:
                var visible = ui.All<CheckBox>().Single();
                visible.IsChecked = false;
                ui.Click("Edit title");
                ui.Enter(ui.All<TextBox>().Single(), "Keep me");
                ui.Click("Switch to color");
                ui.Wait(() => ui.Has("palette has no anchor"), "A missing palette anchor needs an explanation.");
                ui.Expect(ui.All<TextBox>().Single().Text == "Keep me", "Missing palette anchor lost the open editor.");
                ui.Click("Cancel");
                visible.IsChecked = true;
                ui.Click("Edit title");
                ui.Enter(ui.All<TextBox>().Single(), "Evening outing");
                ui.Click("Switch to color");
                ui.Click("Coral");
                ui.Wait(() => ui.Has("#DA5367") && ui.All<TextBlock>().Any(label => label.Text == "Route") &&
                              !ui.Has("Evening outing"),
                    "Switching popups must discard the draft and apply the color.");
                break;
            case RecipeId.RowPopup:
                var originalPrice = ui.Button("1290 ₽");
                var originalY = originalPrice.TranslatePoint(default, host)?.Y;
                ui.Click("Sort by price");
                ui.Expect(originalPrice.TranslatePoint(default, host)?.Y > originalY,
                    "Sorting should move the thermos.");
                ui.Click(originalPrice);
                var price = ui.All<NumericUpDown>().Single();
                price.Value = 980;
                ui.Click("Save");
                ui.Wait(() => Equals(originalPrice.Content, "980 ₽") && ui.Has("Thermos  ·  980 ₽"),
                    "Wrong price row after sorting.");
                break;
            case RecipeId.LostAnchor:
                ui.Click("Edit filter");
                ui.Enter(ui.All<TextBox>().Single(), "Parks");
                ui.Expect(host.BottomSheet is null, "A wide editor should initially be anchored by the filter button.");
                ui.Click("Hide filter button");
                ui.Wait(() => host.BottomSheet is not null, "The editor did not fall back to a sheet.");
                ui.Expect(ui.All<TextBox>().Single().Text == "Parks", "The draft must survive anchor loss.");
                ui.Click("Save");
                ui.Wait(() => !host.HasModal && ui.Has("Parks"), "The filter was not saved.");
                break;
        }
    }
}
