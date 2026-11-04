# Mechanical WinUI XAML → Avalonia AXAML converter (best-effort).
param(
    [string[]]$Paths,
    [switch]$WriteCodeBehindStub
)

function Convert-Content([string]$text) {
    $text = $text -replace 'http://schemas\.microsoft\.com/winfx/2006/xaml/presentation', 'https://github.com/avaloniaui'
    $text = $text -replace '(?s)\s*xmlns:d="[^"]*"', ''
    $text = $text -replace '(?s)\s*xmlns:mc="[^"]*"', ''
    $text = $text -replace '\s*mc:Ignorable="d"', ''
    $text = $text -replace '<Page(\s)', '<UserControl$1'
    $text = $text -replace '</Page>', '</UserControl>'
    $text = $text -replace '\{ThemeResource ', '{DynamicResource '
    $text = $text -replace '\{x:Bind ', '{Binding '
    $text = $text -replace 'ToolTipService\.ToolTip', 'ToolTip.Tip'
    $text = $text -replace 'ms-appx:///', '/'
    $text = $text -replace 'Visibility="Collapsed"', 'IsVisible="False"'
    $text = $text -replace 'Visibility="Visible"', 'IsVisible="True"'
    # Inject compat xmlns if FontIcon/SymbolIcon used and not present
    if ($text -match '<FontIcon|<SymbolIcon|<PathIcon' -and $text -notmatch 'xmlns:compat=') {
        $text = $text -replace '(xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml")', "`$1`n             xmlns:compat=`"using:VK_UI3.Compat`""
        $text = $text -replace '<FontIcon(\s)', '<compat:FontIcon$1'
        $text = $text -replace '</FontIcon>', '</compat:FontIcon>'
        $text = $text -replace '<SymbolIcon(\s)', '<compat:SymbolIcon$1'
        $text = $text -replace '</SymbolIcon>', '</compat:SymbolIcon>'
        $text = $text -replace '<PathIcon(\s)', '<compat:PathIcon$1'
        $text = $text -replace '</PathIcon>', '</compat:PathIcon>'
    }
    return $text
}

function Get-ClassName([string]$axaml) {
    if ($axaml -match 'x:Class="([^"]+)"') { return $Matches[1] }
    return $null
}

foreach ($path in $Paths) {
    if (-not (Test-Path $path)) { Write-Warning "Missing $path"; continue }
    $src = Get-Content $path -Raw -Encoding UTF8
    $converted = Convert-Content $src
    $out = [IO.Path]::ChangeExtension($path, '.axaml')
    # If path is Foo.xaml and Foo.axaml exists, skip unless forced — overwrite for batch
    Set-Content -Path $out -Value $converted -Encoding UTF8
    Write-Host "Wrote $out"

    if ($WriteCodeBehindStub) {
        $full = Get-ClassName $converted
        if (-not $full) { continue }
        $ns = $full.Substring(0, $full.LastIndexOf('.'))
        $cls = $full.Substring($full.LastIndexOf('.') + 1)
        $cs = [IO.Path]::ChangeExtension($out, '.axaml.cs')
        if (Test-Path $cs) { Write-Host "Skip existing $cs"; continue }
        @"
using Avalonia.Controls;

namespace $ns
{
    public partial class $cls : UserControl
    {
        public $cls()
        {
            InitializeComponent();
        }
    }
}
"@ | Set-Content -Path $cs -Encoding UTF8
        Write-Host "Wrote $cs"
    }
}
