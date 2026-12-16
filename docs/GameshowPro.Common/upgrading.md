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

If your application gets Common only through another package, it stays on the Common version that package declares and on MahApps.Metro 2.4.11. Keep the `Controls.FlatButton.xaml` line until that package is updated or your application references `GameshowPro.Common.Windows` 1.7 directly.

Make the following change when you upgrade to 1.7, because the flat button style is now included in `Styles/Controls.xaml`.

```xml
<ResourceDictionary.MergedDictionaries>
    <ResourceDictionary Source="pack://application:,,,/GameshowPro.Common;component/View/MahAppsHost.xaml" />
    <ResourceDictionary Source="pack://application:,,,/MahApps.Metro;component/Styles/Themes/Light.Blue.xaml" />
</ResourceDictionary.MergedDictionaries>
```

A reference to the removed dictionary can cause `IOException: Cannot locate resource 'styles/controls.flatbutton.xaml'` at startup. The Windows package reports `GSPCOMMON001` at build time when it finds a removed dictionary URI in a WPF `Page` or `ApplicationDefinition` item.

### Build check

The check comes from the NuGet package and only scans those XAML items. It reads the XAML text, so it also reports a merge inside an XML comment. A project reference to Common and URIs in C# test strings are outside its scope. Set `GameshowProCommonSkipMahAppsDictionaryCheck` to `true` in the consuming project to skip the check.

### ControlzEx dependency

If a project directly references ControlzEx below 7.0.4 alongside Common 1.7, restore fails with `NU1605`. Remove the direct reference if it is unnecessary or raise it to at least 7.0.4.

An older dependency declared by another package does not cause the same failure. `GameshowPro.Mdns.Windows` 1.1.4 declares ControlzEx 5.0.2, and NuGet resolves 7.0.4 without a warning. If restore does report `NU1605` or `NU1608`, try a direct reference to ControlzEx 7.0.4.

### Libraries that ship compiled XAML

The application's build check cannot inspect compiled XAML. Update removed dictionary references in the library and rebuild it before upgrading the application.

`GameshowPro.Soundling.Client.Wpf` 0.5.5 and earlier merge `Styles/Controls.TextBox.xaml` in the `EditableLabel` theme dictionary. The application starts, then throws `IOException` when it opens the first Soundling sound panel. If your application uses Soundling, upgrade to a Soundling release built for Common 1.7 before taking Common 1.7.

### Custom control default styles

A custom control's default style is the one in `Themes/Generic.xaml` or in a dictionary merged there. It must not be based on a MahApps style that sets `OverridesDefaultStyle`, because WPF rejects that setter in a default style, including one inherited through `BasedOn`. The project builds and passes the build check, then every instance of the control throws at run time:

```text
InvalidOperationException: Cannot set OverridesDefaultStyle property in the default Style.
```

When the control is created from XAML, this is the inner exception of a `XamlParseException`.

MahApps.Metro 3.0.0 adds the setter to `MahApps.Styles.TextBox`, `MahApps.Styles.RichTextBox`, `MahApps.Styles.CalendarButton`, `MahApps.Styles.CalendarDayButton`, and the styles based on them. A default style based on one of these worked with 2.4.11 and fails now, so replacing a merge of `Styles/Controls.TextBox.xaml` with `Styles/Controls.xaml` is not enough for such a control. The MahApps `CheckBox`, `RadioButton`, `ListView`, `ContextMenu`, `ScrollBar`, and `ToolBar` styles already set it in 2.4.11. `MahApps.Styles.Button` does not set it.

Remove `BasedOn` from the default style and set what the control needs in the style itself, with `DynamicResource` for MahApps resources so that no merged dictionary is needed:

```xml
<Style TargetType="{x:Type local:MyTextBox}">
    <Setter Property="Background" Value="{DynamicResource MahApps.Brushes.Control.Background}" />
    <Setter Property="BorderBrush" Value="{DynamicResource MahApps.Brushes.TextBox.Border}" />
    <Setter Property="CaretBrush" Value="{DynamicResource MahApps.Brushes.Text}" />
    <Setter Property="SelectionBrush" Value="{DynamicResource MahApps.Brushes.Highlight}" />
    <Setter Property="ContextMenu" Value="{DynamicResource MahApps.TextBox.ContextMenu}" />
    <Setter Property="Validation.ErrorTemplate" Value="{DynamicResource MahApps.Templates.ValidationError}" />
    <Setter Property="Template">
        <!-- The control's own template. -->
    </Setter>
</Style>
```

The style must set `Template` if it took the template from the MahApps style. A control with its own default style key and no `Template` setter has no template and draws nothing.

This applies only to default styles. An implicit style in application resources, or a style applied with `Style=`, can still be based on these MahApps styles.

### Kiosk windows

If you use `SetAsKiosk` directly or through `AppBase`, no kiosk changes are needed. If you manage kiosk chrome yourself, set `WindowStyle` to `None`, set both `GlowColor` and `NonActiveGlowColor` to `null`, set `ResizeMode` to `NoResize`, and set `Padding` to zero. Hiding the title bar alone leaves the native frame and glow in MahApps.Metro 3.

Set these values locally because a theme change can override `SetCurrentValue` and bring back the glow. Set `UseNativeCaptionButtons` to `false` to prevent top padding when maximized.

### Normal windows

Window bounds now include the invisible native resize frame. At 100% scaling, a window of the same size shows about 8 fewer pixels on the left, right, and bottom, so restored windows may appear slightly shifted.

The default `BorderThickness` changes from 1 to 0, and Windows 11 rounds the corners. Neither change requires an application update.

### MahApps.Metro API changes

- `IgnoreTaskbarOnMaximize`, `KeepBorderOnMaximize`, `ResizeBorderThickness`, `ShowMinButton`, and `ShowMaxRestoreButton` moved from `MetroWindow` to `ControlzEx.WindowChromeWindow`. Existing XAML and C# usage is unaffected. The default `MetroWindow.WindowStyle` changed from `None` to `SingleBorderWindow`.
- `NumericUpDown` members moved to `NumericUpDownBase` and `NumericUpDownBase<T>`. Template part names are unchanged, and `NumericUpDown.ChangeValueOnTextChanged` was removed.
- `ShowDialogExternally` and `ShowModalDialogExternally` were removed. `IDialogCoordinator` gained members that its implementers must add.
- `TextBoxHelper.IsWaitingForData`, `TextBoxHelper.TextButton`, `TextBoxHelper.IsClearTextButtonBehaviorEnabled`, and `FlyoutTheme.Accent` were removed. `RangeSlider.MinRangeWidth` and the `Utils` class are obsolete.
- `IsNullConverter.Instance` changed from a property to a field, and `{x:Static}` still resolves it. The `BindableResourceBehavior`, `BorderlessWindowBehavior`, `WinApiHelper`, and `MetroTabItemCloseButtonWidthConverter` types were removed.
- The `MahApps.Styles.Button.MetroSquare`, `MahApps.Styles.Button.MetroSquare.Accent`, `MahApps.Styles.ContentControl.PathIcon`, `MahApps.Styles.TextBox.Button`, `MahApps.Styles.PasswordBox.Button`, `MahApps.Styles.PasswordBox.Button.Revealed`, and `MahApps.Styles.RichTextBox.Button` style keys were removed.
- `GlowBrush` and `NonActiveGlowBrush` were removed. Use the nullable `Color` properties `GlowColor` and `NonActiveGlowColor` on `ControlzEx.WindowChromeWindow`.
- `TryToBeFlickerFree` and `UseNoneWindowStyle` were removed.
- `ClipBorder` and `ControlsHelper.FocusBorderThickness` are obsolete.
- Dialog titles now accept `object`.
- MahApps.Metro 3.0.0 targets .NET Framework 4.6.2, .NET 6, and .NET 8 only.

See the [MahApps.Metro 3.0.0 release notes](https://github.com/MahApps/MahApps.Metro/releases/tag/3.0.0) for additional changes.
