---
name: render-preview
description: Look at a dialog or tab page of ed-min-launcher-gui without running the app, by drawing it to a PNG from a throwaway xUnit test. Use to check layout after UI changes (overlaps, clipping, controls added in code, display scaling), or when the owner asks for a screenshot or to "see" a form.
---

# Render preview

Claude can't run the app (denied in settings) and can't click through it. It can create a form inside a test process,
draw it to a PNG with `DrawToBitmap` and look at the image with the Read tool. That shows layout only: no clicks, no
launches, no real data.

## Rules

- **Never render `MainForm`.** Its constructor and startup code make network calls (server status) and read real
  machine state (`%LOCALAPPDATA%`, ED-UP, game folders). Render dialogs (`EditProfile`, `EditCompanionApp`,
  `NamePrompt`, ...) and single tab pages (a `TabPage` hosted in a bare `Form` you build).
- **No real machine state**, the same rule as the unit tests: a temp data folder for `AppStore`, made-up paths, no
  registry, Steam, Program Files or `%LOCALAPPDATA%` lookups, no started processes. Before rendering a class, read its
  constructor and refresh methods for anything that reaches the machine (for example `CompanionAppsPage.RefreshList`
  calls `KnownApps.DetectReal()` unless you pass `detectApps`, and that reads the real `%LOCALAPPDATA%`, Program
  Files and the Steam registry keys; the setup takes the found apps as a parameter). If it does, add a parameterised overload
  first or render something else, and say so to the owner.
- **Nothing on the owner's screen.** Don't call `Show()`. Create the handle and draw without showing (below). If a
  form really must be shown, set `StartPosition = Manual`, the off-screen `Location`, `ShowInTaskbar = false` and
  `Opacity = 0` before `Show()`. A form with a `TabControl` must: unshown, its tab page's children have no handles and
  draw nothing (v0.7). Give a tab page its designer `Location` and `Size` too; an unshown `TabControl` leaves it 200x100.
- **Throwaway.** Put the test in `ed-min-launcher-gui.Tests/RenderPreviewTests.cs`, write the PNGs to the scratchpad,
  delete the test file afterwards and never commit it. Check `git status` is clean of it before any commit.
- Never touch `%LOCALAPPDATA%\min-ed-launcher`, as everywhere.

## How

```csharp
public class RenderPreviewTests
{
    [StaFact] // or a plain [Fact] that runs the body on an STA thread, see below
    public void Render()
    {
        string data = Path.Combine(Path.GetTempPath(), "edmlg-render-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(data);
        try
        {
            var store = new AppStore(data);
            using var form = new EditCompanionApp(/* made-up values */);
            Save(form, @"<scratchpad>\edit-companion.png");
        }
        finally
        {
            Directory.Delete(data, recursive: true);
        }
    }

    private static void Save(Control control, string path)
    {
        control.CreateControl();            // handles and layout without showing
        control.PerformLayout();
        using var bitmap = new Bitmap(control.Width, control.Height);
        control.DrawToBitmap(bitmap, new Rectangle(Point.Empty, control.Size));
        bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }
}
```

- WinForms needs an STA thread. xUnit has no `[StaFact]` without a package (don't add one): in a plain `[Fact]`, run
  the body on `new Thread(...)` with `SetApartmentState(ApartmentState.STA)`, `Start()`, `Join()`, and rethrow any
  exception it caught.
- To render a tab page, build a bare `Form` with a `TabControl` sized like the real one, add the `TabPage`, construct
  the page class on it, then save the form.
- The render uses the dev machine's display scaling, which is what catches scaling bugs. Mention the scaling when
  you show the result.
- Run only this test: `dotnet test ed-min-launcher-gui.sln --filter "FullyQualifiedName~RenderPreviewTests"`, then
  Read the PNGs. Send the owner any image they asked for.
- Controls that draw themselves natively (some list views, themed buttons) can come out blank or partial in
  `DrawToBitmap`. Treat a blank area as "unknown", not as a bug, and say so.
- A `Label` with `AutoEllipsis = true` draws blank in `DrawToBitmap` (v0.9.1), though it shows in the app. To check its
  text and fit, set `AutoEllipsis = false` on it in the throwaway test before saving.
