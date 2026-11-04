$ErrorActionPreference = 'Stop'
$p = 'c:\Users\WerhesDev\Documents\GitHub\Music-M\winui3\App.xaml.cs'
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$text = [System.IO.File]::ReadAllText($p, [System.Text.Encoding]::UTF8)
$crlf = "`r`n"

# Build the Cyrillic message from Unicode code points (keeps this .ps1 ASCII-only)
$codes = @(
0x041F,0x0440,0x043E,0x0446,0x0435,0x0441,0x0441,0x0020, # Процесс 
0x004D,0x0075,0x0073,0x0069,0x0063,0x0020,0x004D,0x0020,   # Music M 
0x0443,0x0436,0x0435,0x0020,                               # уже 
0x0441,0x0443,0x0449,0x0435,0x0441,0x0442,0x0432,0x0443,0x0435,0x0442,0x002E,0x0020, # существует. 
0x041F,0x043E,0x043F,0x0440,0x043E,0x0431,0x0443,0x0439,0x0442,0x0435,0x0020,       # Попробуйте 
0x043F,0x043E,0x0434,0x043E,0x0436,0x0434,0x0430,0x0442,0x044C,0x002E              # подождать.
)
$msg = -join ($codes | ForEach-Object { [char]$_ })

# 1) Insert MessageBoxW P/Invoke declaration after GetWindowThreadProcessId
$old1 = '        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);'
$new1 = $old1 + $crlf + $crlf +
        '        [DllImport("user32.dll", CharSet = CharSet.Unicode)]' + $crlf +
        '        private static extern int MessageBoxW(IntPtr hWnd, string lpText, string lpCaption, uint uType);'

if (-not $text.Contains($old1)) { throw 'Anchor 1 (GetWindowThreadProcessId) not found' }
$text = $text.Replace($old1, $new1)

# 2) Add MessageBox call inside the single-instance close branch
$old2 = '            if (close)' + $crlf +
        '            {' + $crlf +
        '                Application.Current.Exit();' + $crlf +
        '                return;' + $crlf +
        '            }'
$new2 = '            if (close)' + $crlf +
        '            {' + $crlf +
        '                MessageBoxW(IntPtr.Zero, "' + $msg + '", "Music M", 0x10);' + $crlf +
        '                Application.Current.Exit();' + $crlf +
        '                return;' + $crlf +
        '            }'

if (-not $text.Contains($old2)) { throw 'Anchor 2 (if (close)) not found' }
$text = $text.Replace($old2, $new2)

[System.IO.File]::WriteAllText($p, $text, $utf8NoBom)
Write-Host 'Done. Single-instance message box added.'