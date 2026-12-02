# Share, photo and capabilities

**Use when** the application hands a link or a file to another app, takes a photo, or hides a control the platform
cannot provide.

**README:** `#sharing-and-a-photo`, `#what-the-application-can-do`.

## Replace

```csharp
var result = await _share.ShareAsync(
    new ShareRequest(Text: "Look at this note", Title: "A note",
                     Link: new Uri("https://example.test/notes/42")), token);

switch (result)
{
    case ShareResult.Shared: break;
    case ShareResult.Cancelled: break;      // the user closed the sheet
    case ShareResult.Declined: break;       // no target, no secure context or no user gesture
}

var photo = await _photo.TakePhotoAsync(token);
if (photo is { } p) { var bytes = p.Bytes; var type = p.ContentType; }
```

| Port | Members |
|---|---|
| `IShareService` | `IsSupported`, `ShareAsync` → `Shared` / `Cancelled` / `Declined`; never throws |
| `IPhotoService` | `IsSupported`, `TakePhotoAsync` → `PhotoResult(Bytes, ContentType)` or `null` |
| `ShareRequest` | `Text`, `Title`, `Link`, `File`; at least one of text, link, file |
| `ShareFile` | `Name`, `ContentType`, `Bytes`; the bytes are copied, no folder is shared |
| `ICapabilityService` | `IsAvailable(Capability.Share / TakePhoto / Camera / Microphone / Clipboard / OpenLink / PickFiles / Notifications)` and `Supported`; drives `VisibleWhen.Capability` |

```xml
<Button Content="Share" keel:VisibleWhen.Capability="Share" Command="{Binding ShareCommand}" />
```

**Platforms:** Share — Android ✅, Web ✅ (secure context + user gesture), Desktop ◐, iOS ◐. Photo — Android ✅,
Web ✅, Desktop ◐, iOS ◐.

**Sample:** no gallery screen; the README example is the reference. Mobile and Web ports live in
`src/Keel.Avalonia.Android`, `src/Keel.Avalonia.Web/Services/Sharing`.

**Traps:** calling without checking `IsSupported` (safe, but the UI promises something absent); treating
`Declined` as an error; sharing a file path instead of `ShareFile` bytes; expecting `PhotoResult` on cancel;
showing the button unconditionally instead of `VisibleWhen.Capability`.

**Verify:** a test of the no-op head (`Declined`, `null`); a device check of the Android sheet and camera.
