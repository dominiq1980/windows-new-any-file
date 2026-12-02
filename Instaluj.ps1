# Instaluje pozycję "Nowy -> Dowolny plik…" w menu kontekstowym Eksploratora
# i dodaje program do listy Ustawienia -> Aplikacje -> Zainstalowane aplikacje.
# Tylko dla bieżącego użytkownika – nie wymaga uprawnień administratora.

$ErrorActionPreference = 'Stop'

$ext     = '.nowyplik'
$progId  = 'NowyPlik.Dowolny'
$label   = 'Dowolny plik…'
$version = '1.3'

try {
    # 1. Skompiluj program do %LOCALAPPDATA%\NowyPlik (wbudowany kompilator .NET Framework)
    $destDir = Join-Path $env:LOCALAPPDATA 'NowyPlik'
    $exe     = Join-Path $destDir 'NowyPlik.exe'
    $uninst  = Join-Path $destDir 'Odinstaluj.ps1'
    [void](New-Item -ItemType Directory -Path $destDir -Force)
    Stop-Process -Name NowyPlik -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath (Join-Path $destDir 'NowyPlik.ps1') -Force -ErrorAction SilentlyContinue   # stara wersja

    $csc = @("$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
             "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe") |
           Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $csc) { throw 'Nie znaleziono kompilatora .NET Framework (csc.exe).' }

    $src = Join-Path $PSScriptRoot 'NowyPlik.cs'
    $out = & $csc /nologo /target:winexe /optimize+ /codepage:65001 "/out:$exe" `
                  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:Microsoft.CSharp.dll `
                  $src 2>&1
    if ($LASTEXITCODE -ne 0) { throw ("Kompilacja nie powiodła się:`n" + ($out | Out-String)) }

    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Odinstaluj.ps1') -Destination $uninst -Force
    Unblock-File -LiteralPath $uninst

    # 2. Polecenia
    $conhost = Join-Path $env:SystemRoot 'System32\conhost.exe'
    $ps      = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
    $runApp    = "`"$exe`" `"%1`""
    $runUninst = "`"$conhost`" --headless `"$ps`" -NoProfile -ExecutionPolicy Bypass -STA -File `"$uninst`""
    $iconPath  = (Join-Path $env:SystemRoot 'System32\shell32.dll') + ',0'

    $hkcu = [Microsoft.Win32.Registry]::CurrentUser

    # 3. Pozycja w menu "Nowy"
    $k = $hkcu.CreateSubKey("Software\Classes\$ext")
    $k.SetValue('', $progId)
    $sn = $k.CreateSubKey('ShellNew')
    $sn.SetValue('Command', $runApp)
    $sn.Close(); $k.Close()

    $p = $hkcu.CreateSubKey("Software\Classes\$progId")
    $p.SetValue('', $label)
    $icon = $p.CreateSubKey('DefaultIcon')
    $icon.SetValue('', $iconPath)
    $icon.Close(); $p.Close()

    # 4. Wpis w Ustawienia -> Aplikacje (z przyciskiem "Odinstaluj")
    $u = $hkcu.CreateSubKey('Software\Microsoft\Windows\CurrentVersion\Uninstall\NowyPlik')
    $u.SetValue('DisplayName',     'Nowy plik (Dowolny plik… w menu Nowy)')
    $u.SetValue('DisplayVersion',  $version)
    $u.SetValue('Publisher',       'NowyPlik (skrypt lokalny)')
    $u.SetValue('DisplayIcon',     $iconPath)
    $u.SetValue('InstallLocation', $destDir)
    $u.SetValue('InstallDate',     (Get-Date -Format 'yyyyMMdd'))
    $u.SetValue('UninstallString', $runUninst)
    $u.SetValue('EstimatedSize',   20, [Microsoft.Win32.RegistryValueKind]::DWord)
    $u.SetValue('NoModify',        1,  [Microsoft.Win32.RegistryValueKind]::DWord)
    $u.SetValue('NoRepair',        1,  [Microsoft.Win32.RegistryValueKind]::DWord)
    $u.Close()

    # 5. Wyczyść pamięć podręczną menu "Nowy" i powiadom Eksplorator
    Remove-Item -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Discardable\PostSetup\ShellNew' `
                -Recurse -Force -ErrorAction SilentlyContinue
    Add-Type -Namespace NowyPlik -Name Shell -MemberDefinition @'
[DllImport("shell32.dll")] public static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);
'@
    [NowyPlik.Shell]::SHChangeNotify(0x08000000, 0, [IntPtr]::Zero, [IntPtr]::Zero)   # SHCNE_ASSOCCHANGED

    Write-Host ''
    Write-Host '  Gotowe!' -ForegroundColor Green
    Write-Host '  Kliknij prawym przyciskiem w folderze -> Nowy -> Dowolny plik…'
    Write-Host '  Odinstalujesz w: Ustawienia -> Aplikacje -> Zainstalowane aplikacje.'
    Write-Host '  Pobrany folder możesz teraz usunąć – nie jest już potrzebny.'
    Write-Host ''
    Write-Host '  Jeśli pozycji jeszcze nie widać w menu, trzeba odświeżyć Eksplorator'
    Write-Host '  (zamknie to otwarte okna folderów, pulpit wróci sam).'
    $answer = Read-Host '  Zrestartować Eksplorator teraz? [t/N]'
    if ($answer -match '^[tTyY]') {
        Stop-Process -Name explorer -Force
        Start-Sleep -Seconds 2
        if (-not (Get-Process explorer -ErrorAction SilentlyContinue)) { Start-Process explorer.exe }
    }
}
catch {
    Write-Host ''
    Write-Host "  Błąd instalacji: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
