# Issue 24: TextBox in an ItemsRepeater row throws "Cannot run layout in the middle of a collection change" on `Children.Clear()`

Reported as [unoplatform/uno#27430](https://github.com/unoplatform/uno/issues/27430).

A `TextBox` with a bound `Text`, inside an `ItemsRepeater` row, logs
`InvalidOperationException: Cannot run layout in the middle of a collection change.`
when the panel holding the repeater is measure-dirty and its `Children` are cleared.

**Standalone project.** This issue is a regression in Uno 7.0, and the main app in this repo is pinned to
Uno.Sdk 6.7.30, where it does not reproduce. This folder has its own `global.json` (Uno.Sdk 7.0.5,
Uno.WinUI 7.0.32) and its own empty `Directory.*.props` so it does not inherit the repo root.

## Run

From this folder:

```
dotnet build TextBoxRepeaterUnload.csproj -f net11.0-desktop
bin\Debug\net11.0-desktop\TextBoxRepeaterUnload.exe --auto --clear
```

`--auto` performs one action after the page renders, prints `REPRO RESULT: <n> ... error(s) logged`
(counted from the Error-level log entries) and exits. Without `--auto`, use the buttons; the page shows the count.

| Mode | What it does | Uno 7.0.5 | Uno 6.7.30 |
|---|---|---|---|
| `--clear` | `HostPanel.InvalidateMeasure(); HostPanel.Children.Clear();` | **1** | 0 |
| `--clear-in-loaded` | `Children.Clear()` from a new element's `Loaded` handler, panel not dirty | 0 | |
| `--remove` | `ContentControl.Content = null` | 0 | |
| `--move` | Move the repeater to another `ContentControl` | 0 | |
| `--replace` | Replace `ItemsSource` while rows are realized | 0 | |

After `--clear` the run re-adds the same repeater with a fresh list; it lays out its 3 rows normally.

## Why 7.0 and not 6.7

Both versions have `TextBoxView.UpdateDisplayBlockText` calling `UpdateLayout()` on every text change, both
reset the repeater on `Unloaded`, and in both `UIElementCollection.Clear()` raises `Unloaded` while the
parent's children list still holds the child. What 7.0 adds is `ViewManager.ClearElementToElementFactory`
setting a recycled element's `DataContext` to null (`MustClearDataContext`, as WinUI does). The bound
`TextBox` then falls back to an empty `Text` in the middle of the repeater's Reset, and the forced
`UpdateLayout()` measures the repeater while `IsProcessingCollectionChange` is true.

## Workaround

Give the TextBoxes their row as a local `DataContext`, so the repeater's `DataContext = null` does not reach
their bindings (set it in the row control's `DataContextChanged` when the new value is a row; compare with
`ReadLocalValue(DataContextProperty)`, since the inherited value is already the row).
