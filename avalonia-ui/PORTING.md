# Руководство по порту WinUI 3 → Avalonia 11

Проект: `avalonia-ui/` (Avalonia-версия приложения Music M, до этого — WinUI 3, см. `winui3/`).
Исходники для справки всегда лежат в `winui3/` (та же структура папок).

## Общие правила

1. **Имена файлов XAML**: `.xaml` → `.axaml` (переименовать и файл, и ссылки в csproj при необходимости; csproj использует `EnableDefaultAvaloniaItems=false` + `AvaloniaResource`, поэтому `.axaml` нужно включать явно: `<AvaloniaXaml Include="..." />` — НЕ нужно, при `EnableDefaultAvaloniaItems=false` добавляйте `<AvaloniaXaml Include="**\*.axaml" />` один раз в csproj).
2. **Code-behind**: класс остается тем же, `partial class X : UserControl/Window/Page` (в Avalonia: `Avalonia.Controls.UserControl`, `Avalonia.Controls.Window`; **Page и Frame в Avalonia нет** — заменять на `UserControl` + `ContentControl` c навигацией вручную).
3. **`x:Name`** работает, `InitializeComponent()` генерируется автоматически для `.axaml` (AvaloniaNameGenerator). В code-behind оставить `InitializeComponent();`.
4. **Не менять** логику/бизнес-код: DB, Services, VKs, DownloadTrack, StatSly, DiscordRPC — они уже скопированы и должны остаться идентичными.

## Маппинг пространств имён (using в code-behind)

| WinUI | Avalonia |
|---|---|
| `Microsoft.UI.Xaml` | `Avalonia` |
| `Microsoft.UI.Xaml.Controls` | `Avalonia.Controls` |
| `Microsoft.UI.Xaml.Media` | `Avalonia.Media` |
| `Microsoft.UI.Xaml.Media.Animation` | `Avalonia.Animation` |
| `Microsoft.UI.Xaml.Input` | `Avalonia.Input` |
| `Microsoft.UI.Xaml.Navigation` | *(нет — убрать, навигацию писать вручную)* |
| `Microsoft.UI.Xaml` (Input/Windowing/Composition/Dispatching/Interop) | *(WinUI-only — убрать; для Win32/interop использовать `Avalonia.Platform.Interops` или P/Invoke как есть)* |
| `Windows.UI.Xaml.*` | как выше |
| `Windows.Win32`, `WinRT.Interop`, `Windows.Media`, `Windows.Storage`, `Windows.ApplicationModel` | **оставить как есть** (проект целится в `net8.0-windows10.0.x`) |
| `Microsoft.UI.Dispatching.DispatcherQueue` | `Avalonia.Threading.Dispatcher.UIThread` |
| `Microsoft.UI.Xaml.DispatcherTimer` | `Avalonia.Threading.DispatcherTimer` |
| `DevWinUI`, `WinUICommunity`, `CommunityToolkit.WinUI.*` | *(нет аналогов — убрать, заменить ручной реализацией/заглушкой)* |

## Маппинг типов в code-behind

| WinUI | Avalonia |
|---|---|
| `Visibility.Visible` / `Collapsed` (свойство `Visibility`) | `IsVisible = true/false` |
| `element.Visibility = Visibility.Visible` | `element.IsVisible = true` |
| `Grid`/`StackPanel`/`Canvas`/`Border`/`Image`/`TextBlock`/`Button`/`TextBox`/`PasswordBox`/`ComboBox`/`CheckBox`/`RadioButton`/`Slider`/`ScrollViewer`/`ToggleButton`/`ProgressBar`/`ListBox`/`ListView` | те же имена в `Avalonia.Controls` |
| `FontIcon` | `TextBlock` c `FontFamily="Segoe Fluent Icons"` и `Text="&#xE72B;"` |
| `ImageIcon` | `Image` |
| `Ellipse` | `Avalonia.Controls.Shapes.Ellipse` |
| `Rectangle` | `Avalonia.Controls.Shapes.Rectangle` |
| `Path` | `Avalonia.Controls.Shapes.Path` |
| `GridView` | `ItemsControl` или `ListBox` |
| `Frame` (навигация) | `ContentControl` + свой `Navigate(Type)` хелпер (см. `Helpers/Animations/NavigateFrame.cs`) |
| `InfoBar` | `Border` + `TextBlock` (вручную) |
| `NumberBox` | `Avalonia.Controls.NumericUpDown` |
| `AutoSuggestBox` | `AutoCompleteBox` (`Avalonia.Controls` ) |
| `PasswordBox` | есть |
| `ToggleSwitch` | `ToggleSwitch` есть в Avalonia |
| `Expander` | `Avalonia.Controls.Expander` |
| `TabView` | `TabControl` |
| `CommandBar` | `ToolBar`/`StackPanel` (вручную) |
| `Flyout`/`MenuFlyout` | есть (`Avalonia.Controls.Flyout`, `MenuFlyout`) |
| `ContentDialog` | `Avalonia.Controls.Window` (модальное окно) или `MessageBox` — вручную |
| `TeachingTip` | убрать/заменить ToolTip |
| `ProgressBar` (Indeterminate) | `ProgressBar IsIndeterminate="True"` |
| `ProgressRing` | `ProgressBar IsIndeterminate="True"` |
| `AcrylicBrush`/`Backdrop` | `SolidColorBrush` (или `Avalonia.Media.MediaBlurBrush` — нет; просто цвет) |
| `WeakEventManager` (WinUI) | `VK_UI3.Helpers.WeakEvent` (уже есть в проекте) |
| `Microsoft.UI.Xaml.RoutedEventArgs` | `Avalonia.Interactivity.RoutedEventArgs` |
| `Tapped`/`PointerPressed` | `PointerPressed` (событие `Tapped` тоже есть в Avalonia) |
| `DoubleTapped` | `DoubleTapped` есть |
| `KeyDown`/`KeyUp` | есть (`Avalonia.Input`) |
| `SizeChanged` | `SizeChanged` есть |
| `Loaded`/`Unloaded` | `AttachedToVisualTree`/`DetachedFromVisualTree` |
| `ResourceDictionary` | есть |
| `x:Bind` | заменить на `{Binding ...}` (в code-behind поля остаются) |
| `Command`/`ICommand` | `Avalonia.Input.ICommand` / `RelayCommand` проекта |
| `Microsoft.UI.Xaml.Controls.SelectionChangedEventArgs` | `Avalonia.Controls.SelectionChangedEventArgs` |

## Маппинг XAML

1. Корневой xmlns: `http://schemas.microsoft.com/winfx/2006/xaml/presentation` → `https://github.com/avaloniaui`.
2. `xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"` — оставить.
3. `xmlns:local="using:VK_UI3"` — синтаксис `using:` поддерживается и в Avalonia, оставить.
4. `xmlns:d`/`xmlns:mc` + `mc:Ignorable="d"` — **убрать** (в Avalonia нет дизайнерской разметки mc).
5. `<Page ...>` → `<UserControl ...>`; `<Window>` остаётся `Window`.
6. `{ThemeResource X}` → `{DynamicResource X}`; если ресурс локальный — `{StaticResource X}`.
7. `x:Bind` → `{Binding ...}`.
8. `Storyboard`/`DoubleAnimation`/`ColorAnimation` → либо `<Animation>`/`<KeyFrame>` Avalonia, либо анимация в code-behind через `Avalonia.Animation`.
9. `VisualStateManager.VisualStateGroups` → в Avalonia есть `VisualStateManager`, но проще: классы (`Classes="hover"`) + `<Style Selector="...">`.
10. `CornerRadius` — есть у `Border` и `Button`.
11. `Spacing` у StackPanel — есть.
12. `Orientation` — есть.
13. `HorizontalAlignment`/`VerticalAlignment` — есть.
14. `TextWrapping`, `TextTrimming`, `FontWeight`, `FontSize` — есть.
15. `RowDefinition Height="Auto/*"` — есть.
16. `Grid.Row`/`Grid.Column`/`Grid.RowSpan` — есть.
17. `Panel.ZIndex` — есть.
18. `Opacity` — есть.
19. `RenderTransform`/`TranslateTransform`/`ScaleTransform`/`RotateTransform`/`TransformGroup` — есть (`Avalonia.Media`).
20. `RenderTransformOrigin` — есть.
21. `<FontIcon Glyph="&#xE72B;" FontSize="16"/>` → `<TextBlock Text="&#xE72B;" FontFamily="Segoe Fluent Icons" FontSize="16"/>`.
22. `Source="ms-appx:///Assets/x.png"` → `Source="/Assets/x.png"` (Avalonia AvaloniaResource) или `avares://VK M/Assets/x.png`.
23. `Command` на Button — есть.
24. `ToolTip.Tip` вместо `ToolTipService.ToolTip` (в Avalonia есть и то, и другое — использовать `ToolTip.Tip`).
25. `<Interaction.Behaviors>` (WinUI) — убрать, реализовать в code-behind.
26. `ItemsWrapGrid`/`ItemsStackPanel` → `ItemsPanelTemplate` c `<WrapPanel/>` или `<StackPanel/>`.
27. `x:DataType`/`x:Bind` у ItemsRepeater → `ItemsControl.ItemTemplate` + `{Binding}`.
28. `RequestedThemeVariant` задаётся в App.axaml (уже сделано).

## Навигация (Frame → ContentControl)

В WinUI: `ContentFrame.Navigate(typeof(View))`, `ContentFrame.GoBack()`.
В Avalonia: создать `Helpers/Navigation/NavHost` (или адаптировать существующий `Helpers/Animations/NavigateFrame.cs`):

```csharp
public static class Navigator
{
    public static void Navigate(this ContentControl host, Type viewType, object param = null)
    {
        var page = (Control)Activator.CreateInstance(viewType);
        if (param != null && page is IWithParameter p) p.SetParameter(param);
        host.Content = page;
    }
}
```

В code-behind заменить `Frame.Navigate(...)` на `ContentFrame.Navigate(...)` (расширение), `Frame.GoBack()` — на `ContentFrame.Content = _backStack.Pop()` (хранить стек).

## Анимации (Storyboard → Avalonia)

```csharp
// было: storyboard.Begin();
await control.Animate().ScaleX(0.8f).Duration(TimeSpan.FromMilliseconds(100)).RunAsync();
```
Или в XAML:
```xml
<Animation Duration="0:0:0.1">
  <KeyFrame Selector="^" Setter="ScaleTransform.ScaleX" Value="0.8"/>
</Animation>
```

## Порядок порта (по слоям)

1. ✅ Program.cs, App.axaml(.cs), csproj, Themes.
2. ✅ Helpers плеера (AnimationsChange*), Converters, Compat (FontIcon/SymbolIcon/DispatcherQueue), NavHost.
3. ✅ MainWindow.axaml + MainView.axaml (SplitView + оба плеера + Lyrics/EQ).
4. ✅ Controllers плеера: AudioPlayer, BetterPlayer + MediaPlayerService.
5. ✅ Каркас UI в сборке (~33 axaml). Остальные ~82 axaml временно `AvaloniaXaml Remove` (см. конец csproj) — файлы лежат, ждут ручного порта WinUI-контролов (ListView/GridView/…).
6. ⏳ Дописать бизнес-логику: навигация SectionView, Settings, Login flow, TrackControl, Blocks.
7. ⏳ SnowFlake, NotifyIcon/Tray, Win32-хуки MainWindow.

Сборка: `dotnet build "avalonia-ui\VK M Avalonia.csproj"` — clean build должен быть с 0 ошибок.

## Сборка

```
dotnet build "avalonia-ui\VK M Avalonia.csproj"
```
После каждого слоя — сборка и исправление ошибок этого слоя.
