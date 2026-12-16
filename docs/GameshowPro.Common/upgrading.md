# Upgrading GameshowPro.Common

## 1.7

`GameshowPro.Common.Windows` moves to MahApps.Metro 3.0.0 and ControlzEx 7.0.4. The cross-platform packages are unaffected.

### Merged XAML dictionaries

MahApps.Metro 3 no longer ships individual style dictionaries such as `Styles/Controls.FlatButton.xaml`. Replace the individual dictionary and the separate controls and fonts dictionaries with `MahAppsHost.xaml`, then load your theme after it.

Before upgrading, the merged dictionaries might look like this.

```xml
<ResourceDictionary.MergedDictionaries>
    <ResourceDictionary Source="pack://application:,,,/MahApps.Metro;component/Styles/Controls.xaml" />
    <ResourceDictionary Source="pack://application:,,,/MahApps.Metro;component/Styles/Fonts.xaml" />
    <ResourceDictionary Source="pack://application:,,,/MahApps.Metro;component/Styles/Controls.FlatButton.xaml" />
    <ResourceDictionary Source="pack://application:,,,/MahApps.Metro;component/Styles/Themes/Light.Blue.xaml" />
</ResourceDictionary.MergedDictionaries>
```

Keep the `Controls.FlatButton.xaml` line while using Common versions earlier than 1.7. Make the following change when you upgrade to 1.7, because the flat button style is now included in `Styles/Controls.xaml`.

```xml
<ResourceDictionary.MergedDictionaries>
    <ResourceDictionary Source="pack://application:,,,/GameshowPro.Common;component/View/MahAppsHost.xaml" />
    <ResourceDictionary Source="pack://application:,,,/MahApps.Metro;component/Styles/Themes/Light.Blue.xaml" />
</ResourceDictionary.MergedDictionaries>
```

A reference to the removed dictionary can cause `IOException: Cannot locate resource 'styles/controls.flatbutton.xaml'` at startup. The Windows package reports `GSPCOMMON001` at build time when it finds a removed dictionary URI in a WPF `Page` or `ApplicationDefinition` item.

### Build check

The check comes from the NuGet package and only scans those XAML items. A project reference to Common and URIs in C# test strings are outside its scope. Set `GameshowProCommonSkipMahAppsDictionaryCheck` to `true` in the consuming project to skip the check.

### ControlzEx dependency

If restore reports `NU1605` because a direct ControlzEx reference pins a version below 7.0.4, remove the pin if the project can use the transitive dependency or raise it to at least 7.0.4. If an older package still brings in a lower ControlzEx version, a direct 7.0.4 reference can resolve the downgrade until that package is updated.

### Libraries that ship compiled XAML

Update removed dictionary references in any library that ships compiled XAML. Rebuild and release the library before the application upgrade or ship both updates together, because the application's build check cannot inspect those references in compiled XAML.

### Kiosk windows

If you use `SetAsKiosk` directly or through `AppBase`, no kiosk changes are needed. If you manage kiosk chrome yourself, set `WindowStyle` to `None`, set both `GlowColor` and `NonActiveGlowColor` to `null`, set `ResizeMode` to `NoResize`, and set `Padding` to zero. Hiding the title bar alone leaves the native frame and glow in MahApps.Metro 3.

### Normal windows

Window bounds now include the invisible native resize frame. At 100% scaling, a window of the same size shows about 8 fewer pixels on the left, right, and bottom, so restored windows may appear slightly shifted.

The default `BorderThickness` changes from 1 to 0, and Windows 11 rounds the corners. Neither change requires an application update.

### MahApps.Metro API changes

- `GlowBrush` and `NonActiveGlowBrush` were removed. Use the nullable `Color` properties `GlowColor` and `NonActiveGlowColor` on `ControlzEx.WindowChromeWindow`.
- `TryToBeFlickerFree` and `UseNoneWindowStyle` were removed.
- `ClipBorder` and `ControlsHelper.FocusBorderThickness` are obsolete.
- Dialog titles now accept `object`.
- MahApps.Metro 3.0.0 targets .NET Framework 4.6.2, .NET 6, and .NET 8 only.

See the [MahApps.Metro 3.0.0 release notes](https://github.com/MahApps/MahApps.Metro/releases/tag/3.0.0) for additional changes.
