# Crashday Bitmap FileType
A Paint.NET file type plugin that adds support for opening Crashday Self-Playing Demo and Pre-Alpha 0.6x `.cbm` textures

<img src="https://github.com/fxkCD/Crashday-Bitmap-FileType/blob/main/scr/1.png"/>
<img src="https://github.com/fxkCD/Crashday-Bitmap-FileType/blob/main/scr/2.png"/>

## Compatibility
This plugin is built with the Paint.NET 5.2.0 API and tested on Paint.NET 5.2.0

Required version: Paint.NET 5.2.0 or newer

## Installation
Build or download `.dll` from the releases and put it into:

**\paint.net\FileTypes** - for default version and installation for all users

**C:\Users\username\Documents\paint.net App Files** - for Microsoft Store version or installation for local user

**Crashday Bitmap (`*.cbm`)** will appear in the Open and Save dialogs. You can also open them directly

## Limitations
- CBM images use an indexed palette with a maximum of 256 colors
- Saving may slightly change colors because the image is converted to the CBM palette format
- Dimensions must be `4`, `8`, `16`, `32`, `64`, `128`, `256` (for FlyDemo) or `512` (for Pre-Alpha) pixels

## Build
Install the .NET 11 SDK, then run from `source`:

```powershell
dotnet restore
dotnet build -c Release
```

The output DLL is in `bin/Release/net11.0-windows/`.

Install the DLL in Paint.NET's FileTypes plugin folder and restart Paint.NET.
