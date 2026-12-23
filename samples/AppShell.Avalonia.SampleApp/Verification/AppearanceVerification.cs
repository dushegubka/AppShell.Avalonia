namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class AppearanceVerification
{
    private const string Missing = "Choose a system appearance or one of four distinct sample palettes.";
    private const string StateLost = "Changing the palette must preserve the open page and its stack.";
    private const string Clipped = "The appearance picker must fit inside the toolbar and accept touch input.";
    private const string MissingArt = "The document illustration must fit beside the document action.";
    private const string UnknownTheme = "The current theme must be identified by name, including in compact mode.";
    private const string ContactError = "The palette list must open on contact, not when the pen hovers.";

    internal static void VerifyThemes(MainWindow window)
    {
        var shell = window.ShellControl;
        var section = shell.SelectedSection!;
        var page = section.CurrentPage;
        var depth = section.StackDepth;
        var picker = ((Control)shell.Header!).GetVisualDescendants().OfType<ComboBox>()
            .SingleOrDefault(c => c.Name == "ThemePicker") ?? throw new InvalidOperationException(Missing);
        var variants = picker.Items.OfType<ComboBoxItem>().ToArray();
        SampleVerification.Require(variants.Length == 5 && Equals(variants[0].Tag, ThemeVariant.Default), Missing);
        var backgrounds = new HashSet<Color>();
        var accents = new HashSet<Color>();
        var previousWidth = window.Width;

        foreach (var width in new[] { 320, 379, 380, 390, 420, 489, 590, 720, 880, 980, 1240 })
        {
            window.Width = width;
            Layout(window);
            var position = picker.TranslatePoint(default, window);
            SampleVerification.Require(picker.IsEffectivelyVisible &&
                                       picker.Bounds is { Width: >= 44, Height: >= 44 } &&
                                       position is { X: >= 0, Y: >= 0 } p &&
                                       p.X + picker.Bounds.Width <= window.ClientSize.Width + 1, Clipped);
            if (width == 320)
            {
                VerifyContact(window, picker);
            }

            if (width >= 380)
            {
                SampleVerification.Require(picker.GetVisualDescendants().OfType<TextBlock>()
                    .Any(text => text.IsEffectivelyVisible && Equals(text.Text, variants[0].Content)), UnknownTheme);
            }
        }

        foreach (var variant in variants.Skip(1))
        {
            picker.SelectedItem = variant;
            Layout(window);
            SampleVerification.Require(variant.Content is string title &&
                                       AutomationProperties.GetName(picker)
                                           ?.Contains(title, StringComparison.Ordinal) == true,
                UnknownTheme);
            SampleVerification.Require(Equals(shell.ActualThemeVariant, variant.Tag) &&
                                       shell.FindResource(shell.ActualThemeVariant, "Shell.Surface") is ISolidColorBrush
                                           surface &&
                                       backgrounds.Add(surface.Color) &&
                                       shell.FindResource(shell.ActualThemeVariant, "Shell.Accent") is ISolidColorBrush
                                           accent &&
                                       accents.Add(accent.Color), Missing);
            SampleVerification.Require(ReferenceEquals(shell.SelectedSection, section) &&
                                       ReferenceEquals(section.CurrentPage, page) && section.StackDepth == depth,
                StateLost);
        }

        picker.SelectedIndex = 0;
        window.Width = previousWidth;
        Layout(window);
        SampleVerification.Require(window.RequestedThemeVariant == ThemeVariant.Default, Missing);
    }

    private static void VerifyContact(MainWindow window, ComboBox picker)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var point = picker.TranslatePoint(new Rect(picker.Bounds.Size).Center, window)!.Value;
        using (var touch = window.TouchBegin(point))
        {
            window.TouchEnd(touch, point);
        }

        Layout(window);
        SampleVerification.Require(picker.IsDropDownOpen, ContactError);
        picker.IsDropDownOpen = false;
        Layout(window);

        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var hit = window.InputHitTest(point) ?? throw new InvalidOperationException(ContactError);
        using var pen = new Pointer(Pointer.GetNextFreeId(), PointerType.Pen, true);
        var hover = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other);
        hit.RaiseEvent(new PointerEventArgs(InputElement.PointerMovedEvent, hit, pen, window, point, 1, hover,
            KeyModifiers.None));
        SampleVerification.Require(!picker.IsDropDownOpen, ContactError);
        var down = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
        var up = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);
        hit.RaiseEvent(new PointerPressedEventArgs(hit, pen, window, point, 2, down, KeyModifiers.None));
        hit.RaiseEvent(
            new PointerReleasedEventArgs(hit, pen, window, point, 3, up, KeyModifiers.None, MouseButton.Left));
        Layout(window);
        SampleVerification.Require(picker.IsDropDownOpen, ContactError);
        picker.IsDropDownOpen = false;
        Layout(window);
    }

    internal static void VerifyCover(MainWindow window)
    {
        Layout(window);
        var page = window.ShellControl.SelectedSection!.CurrentPage!;
        var art = page.GetVisualDescendants().OfType<Control>().SingleOrDefault(c => c.Name == "DocumentArt");
        var action = NavigationVerification.VisibleButton(window, "Open document");
        SampleVerification.Require(art is { IsEffectivelyVisible: true, Bounds.Width: > 100 } &&
                                   art.TranslatePoint(default, action) is { } p && p.X >= action.Bounds.Width,
            MissingArt);
    }

    private static void Layout(MainWindow window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }
}
