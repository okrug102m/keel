# Background session

**Use when** a call, sync or upload must survive the screen being hidden on a phone, or the code starts a
foreground service by hand.

**README:** `#background-session`, `#android-the-manifest`.

## Replace

```csharp
if (!await _session.StartAsync(
      new BackgroundSessionRequest("upload", "Sending photos", "Tap to return"), token))
    return;                                    // refusal is not an error

try { await _queue.FlushAsync(token); }
finally { await _session.StopAsync(CancellationToken.None); }
```

| Member | Meaning |
|---|---|
| `IsSupported` | whether the platform can keep the process alive; `false` makes calls no-ops |
| `IsRunning` | whether a session is running now |
| `StartAsync` | asks; `false` when unsupported or refused |
| `StopAsync` | ends; safe without a start |
| `Stopped` | the platform ended a running session (not raised for your own `StopAsync`), on the UI thread |

- One session at a time: a second `StartAsync` updates the request and reports success.
- `KeelOptions.RaisePortEventsOnUiThread = false` keeps the platform thread for a head with no UI.
- Android: the framework owns the service, the **foreground service type belongs to the application** — declare the
  service and `foregroundServiceType` plus its permissions in `AndroidManifest.xml`.
- The system may end the service for memory, an update, a removed task: handle `Stopped` and resume in the
  foreground.

**Platforms:** Android ✅, Desktop ◐, iOS ◐, Web ◐ (no-op).

**Sample:** none in the gallery; the README example and the headless tests are the reference.

**Traps:** starting a session and not stopping it in `finally`; expecting `Stopped` for your own stop; forgetting
the manifest type (the service is killed); assuming iOS works (no implementation in 5.3.0).

**Verify:** a headless test of the state machine; a device test that the notification stays and `Stopped` arrives.
