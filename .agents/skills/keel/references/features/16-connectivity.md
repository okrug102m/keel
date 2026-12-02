# Connectivity

**Use when** the UI shows an offline bar, the code polls a network state, or a request failure is the only signal
that the network is gone.

**README:** `#connectivity`.

## Replace

```csharp
public OfflineBarViewModel(IConnectivityService network)
{
    _network = network;
    _network.ConnectivityChanged += OnConnectivityChanged;
}

public bool IsVisible => _network.IsSupported && !_network.IsOnline;

public override void OnDestroy()
{
    _network.ConnectivityChanged -= OnConnectivityChanged;
    base.OnDestroy();
}
```

| Member | Meaning |
|---|---|
| `IsSupported` | whether the platform has a notion of a network; `false` makes the rest meaningless |
| `IsOnline` | the last reported state, a snapshot — not a request |
| `ConnectivityChanged` | one event per real change, on the UI thread |

- What "online" means differs: desktop = an up interface with a non-loopback address; Android = the validated
  default network (`NET_CAPABILITY_VALIDATED`, so a captive portal is offline); Web = `navigator.onLine` and the
  `online`/`offline` events; iOS = the desktop implementation.
- "Online" never means "the server is reachable": a captive portal, a down API or a blocked request are online.
- Core registers `NoopConnectivityService`: `IsSupported` = `false`, `IsOnline` = `true`, so a screen that ignores
  the flag does not block itself.

**Platforms:** Desktop ✅, Android ✅, iOS ✅, Web ✅, Core ◐.

**Sample:** none in the gallery; the headless tests of the shared state machine and the README example.

**Traps:** polling on a timer; treating `IsOnline` as a reachability check; forgetting to unsubscribe in
`OnDestroy` (the port is a singleton); blocking requests when `IsSupported` is `false`.

**Verify:** a headless test of the state machine; a Web check of the `online`/`offline` events.
