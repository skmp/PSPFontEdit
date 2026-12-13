# PSPFontEdit

![PSPFontEdit screenshot](docs/screenshot.png)

A Windows Forms editor for PSP system fonts (`.pgf`, e.g. `jpn0.pgf`), written in C# in 2008–2009.

## Features

- Loads a `.pgf` font and lists every glyph by Unicode id.
- Shows each glyph's bitmap and metrics: bitmap size, top/left offset, advance, dimensions and X adjust.
- **VisualEdit** (double-click the glyph preview) is a pixel editor with the 16-level grayscale palette. Its edge buttons add a row or column to the bitmap, on any side.
- Saves the edited font back to `.pgf`.

## Notes

- This is old code, recovered from a backup. The first SVN commit says it "doesn't work (yet)", and r2 fixed parts of it.
- On load the font is re-saved straight away as `<file>.editor.0`, which checks that load and save round-trip.
- **Save** writes to the hardcoded path `c:\jpn0_new.pgf`.
- These menu items are stubbed out (their code is commented out): *Fix Space*, *Edit Unicode -> Char id map*, *Edit Char id info* and *Duplicate characters*.

## Building

Open `PSPFont.sln` in Visual Studio 2008 or later. It is a .NET Framework WinForms project and needs unsafe code, which the project already enables.

## History

Imported from the original SVN repository (`svn://www.emudev.org/PSPFontEdit`, r1–r2).
