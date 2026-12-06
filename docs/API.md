# Optional input ownership API

Plugin GUID: `com.bamex.strandeddeep.betterlabels`.
Assembly: `StrandedDeepBetterLabels`.
Type: `Bamex.StrandedDeep.BetterLabels.BetterLabelsPlugin`.

```csharp
public static bool IsInputCaptured(Rewired.Player input)
```

The query is player-specific and includes the release frame. A raw-input client should resolve this optional method via the plugin registry, cache it and check the actual Rewired.Player before consuming controller input. Reset incomplete gestures and wait for release before resuming. If the plugin/API is absent, keep normal client behavior. No hard dependency is necessary.

The optional item display identity contract is `Bamex.StrandedDeep.BetterLabels.IBetterLabelsItemIdentityProvider.TryIdentify(Beam.IPickupable item, string languageCode, out string stableItemId, out string localizedName)`. See source for registration/discovery. It is not a storage mutation API.
