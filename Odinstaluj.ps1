# Usuwa pozycję "Nowy -> Dowolny plik…", wpis w Aplikacjach i wszystkie pliki programu.
# Uruchamiany przez przycisk "Odinstaluj" w Ustawienia -> Aplikacje.

$ErrorActionPreference = 'SilentlyContinue'
Set-Location -LiteralPath $env:TEMP   # nie blokuj usuwanego folderu
Stop-Process -Name NowyPlik -Force

$hkcu = [Microsoft.Win32.Registry]::CurrentUser
foreach ($key in 'Software\Classes\.nowyplik',
                 'Software\Classes\NowyPlik.Dowolny',
                 'Software\NowyPlik',
                 'Software\Microsoft\Windows\CurrentVersion\Uninstall\NowyPlik') {
    try { $hkcu.DeleteSubKeyTree($key, $false) } catch { }
}

Remove-Item -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Discardable\PostSetup\ShellNew' `
            -Recurse -Force
Remove-Item -LiteralPath (Join-Path $env:LOCALAPPDATA 'NowyPlik') -Recurse -Force

Add-Type -Namespace NowyPlik -Name Shell -MemberDefinition @'
[DllImport("shell32.dll")] public static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);
'@
[NowyPlik.Shell]::SHChangeNotify(0x08000000, 0, [IntPtr]::Zero, [IntPtr]::Zero)

Add-Type -AssemblyName System.Windows.Forms
[void][System.Windows.Forms.MessageBox]::Show(
    'Odinstalowano. Pozycja "Dowolny plik…" zniknie z menu Nowy po odświeżeniu Eksploratora (lub po restarcie komputera).',
    'Nowy plik', 'OK', 'Information')
