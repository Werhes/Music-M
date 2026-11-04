$ErrorActionPreference = 'Stop'
$p = 'c:\Users\WerhesDev\Documents\GitHub\Music-M\.github\workflows\new.yml'

# Explicit UTF-8 (no BOM) read/write to preserve Cyrillic in the file
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$lines = [System.IO.File]::ReadAllLines($p, [System.Text.Encoding]::UTF8)

$idx = -1
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match '^\s*# =+ JOB 6:') { $idx = $i; break }
}
if ($idx -lt 0) { throw 'JOB 6 marker not found' }

$jobBlock = @(
'  # ============ JOB: Build MSIX (x64) ============',
'  build_msix_x64:',
'    needs: prepare',
'    runs-on: windows-latest',
'    steps:',
'      - name: Checkout',
'        uses: actions/checkout@v4',
'        with:',
'          fetch-depth: 0',
'',
'      - name: Update TOKEN_STAT_SLY',
'        run: |',
'          $repoName = "${{ github.repository }}".Split(''/'')[1]',
'          $content = Get-Content -Path "D:\a\$repoName\$repoName\winui3\StaticParams.cs"',
'          $updatedContent = $content -replace ''Environment.GetEnvironmentVariable\("TOKEN_STAT_SLY"\)'', ''"${{ secrets.TOKEN_STAT_SLY }}"''',
'          Set-Content -Path "D:\a\$repoName\$repoName\winui3\StaticParams.cs" -Value $updatedContent',
'',
'      - name: Install .NET Core',
'        uses: actions/setup-dotnet@v4',
'        with:',
'          dotnet-version: 8.0.x',
'',
'      - name: Setup MSBuild.exe',
'        uses: microsoft/setup-msbuild@v2',
'',
'      - name: Build MSIX (x64)',
'        run: |',
'          msbuild "VK UI3 (Package)\VK UI3 (Package).wapproj" `',
'            /restore `',
'            "/p:Configuration=Release" `',
'            "/p:Platform=x64" `',
'            "/p:AppxPackageSigningEnabled=false" `',
'            "/p:WarningLevel=0" `',
'            /p:TreatWarningsAsErrors=false `',
'            /clp:ErrorsOnly',
'',
'      - name: Find and copy MSIX',
'        shell: pwsh',
'        run: |',
'          $msix = Get-ChildItem -Path "VK UI3 (Package)" -Recurse -Filter *.msix -File | Select-Object -First 1',
'          if ($null -eq $msix) { throw "MSIX not found" }',
'          Copy-Item $msix.FullName -Destination "VK_M_MSIX_x64.msix" -Force',
'',
'      - name: Upload MSIX',
'        uses: actions/upload-artifact@v4',
'        with:',
'          name: VK_M_MSIX_x64',
'          path: VK_M_MSIX_x64.msix',
'          retention-days: 30',
''
)

$newLines = New-Object System.Collections.Generic.List[string]
for ($i = 0; $i -lt $idx; $i++) { $newLines.Add($lines[$i]) }
foreach ($l in $jobBlock) { $newLines.Add($l) }

for ($i = $idx; $i -lt $lines.Count; $i++) {
    $ln = $lines[$i]
    if ($ln -match '^\s*needs: \[.*build_inno_installer\]') {
        $ln = '    needs: [prepare, build_exe_x64, build_exe_x86, build_exe_arm64, build_installer, build_portable_x64, build_inno_installer, build_msix_x64]'
    }
    $newLines.Add($ln)
}

[System.IO.File]::WriteAllLines($p, $newLines, $utf8NoBom)
Write-Host 'Done. MSIX CI job inserted.'