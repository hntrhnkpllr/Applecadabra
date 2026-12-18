# Applecadabra one-click setup (dev/test builds).
# Double-click Setup-Applecadabra.bat. This script does the boring parts:
# trusts the bundled test certificate, turns on Windows test-signing mode,
# and installs the drivers. It cannot turn off Secure Boot for you --
# that one step lives in your PC's UEFI/BIOS settings.
param([switch]$Phase2, [switch]$Undo)

$ErrorActionPreference = 'Continue'
$AppDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$Cer = Join-Path $AppDir 'Applecadabra-TestSigning.cer'
$Families = @('Mouse', 'Trackpad', 'Keyboard')

function Say($msg) { Write-Host $msg }
function Pause-End {
    Say ''
    Read-Host 'Press Enter to close this window'
}

# --- Self-elevate -------------------------------------------------------
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object Security.Principal.WindowsPrincipal($identity)
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Say 'Asking Windows for administrator permission...'
    $args = "-NoProfile -ExecutionPolicy Bypass -File `"$($MyInvocation.MyCommand.Path)`""
    if ($Phase2) { $args += ' -Phase2' }
    if ($Undo)   { $args += ' -Undo' }
    Start-Process powershell.exe -Verb RunAs -ArgumentList $args
    exit
}

function Install-Drivers {
    foreach ($fam in $Families) {
        $inf = Join-Path $AppDir "drivers\$fam\Applecadabra$fam.inf"
        if (Test-Path $inf) {
            Say "Installing the $fam driver..."
            pnputil /add-driver $inf /install | Out-Host
        } else {
            Say "Skipping $fam (driver file not found - that part may not be installed)."
        }
    }
}

# --- Undo ---------------------------------------------------------------
if ($Undo) {
    Say '=== Undoing Applecadabra test setup ==='
    Say 'Turning Windows test-signing mode OFF...'
    bcdedit /set testsigning off | Out-Host
    if (Test-Path $Cer) {
        Say 'Removing the Applecadabra test certificate...'
        certutil -delstore Root 'Applecadabra Test Signing (dev only)' | Out-Host
        certutil -delstore TrustedPublisher 'Applecadabra Test Signing (dev only)' | Out-Host
    }
    Say ''
    Say 'Done. To finish undoing:'
    Say '  1. Uninstall Applecadabra in Settings > Apps (if you have not already).'
    Say '  2. Restart the PC.'
    Say '  3. Turn Secure Boot back ON in UEFI/BIOS settings.'
    Pause-End
    exit
}

# --- Phase 2: runs once automatically after the restart -----------------
if ($Phase2) {
    Say '=== Applecadabra setup, part 2 (after restart) ==='
    Say 'Test-signing mode should now be on. Installing the drivers for real...'
    Install-Drivers
    Say ''
    Say 'All done! Pair your Magic device in Windows Bluetooth settings'
    Say '(or plug it in with a cable), then look for the Applecadabra'
    Say 'icon by the clock.'
    Pause-End
    exit
}

# --- Phase 1 ------------------------------------------------------------
Say '=== Applecadabra one-click setup ==='
Say ''
Say 'IMPORTANT, before anything changes:'
Say 'If this PC uses BitLocker disk encryption, make sure you know your'
Say 'BitLocker recovery key first. Changing Secure Boot or test-signing'
Say 'can make Windows ask for it. (Settings > Privacy & security >'
Say 'Device encryption, or search "BitLocker".)'
Say ''
$go = Read-Host 'Type YES to continue'
if ($go -ne 'YES') { Say 'Okay, nothing changed.'; Pause-End; exit }

# Secure Boot check
$secureBoot = $null
try { $secureBoot = Confirm-SecureBootUEFI -ErrorAction Stop } catch { $secureBoot = $null }
if ($secureBoot -eq $true) {
    Say ''
    Say 'STOP: Secure Boot is ON, and Windows will not allow test-signing'
    Say 'mode while it is on. This is the one step only you can do:'
    Say ''
    Say '  1. Restart the PC and open UEFI/BIOS settings'
    Say '     (usually tap Del, F2, F10, or F12 while it starts; or in'
    Say '     Windows: Settings > System > Recovery > Advanced startup'
    Say '     > Restart now > Troubleshoot > Advanced options >'
    Say '     UEFI Firmware Settings).'
    Say '  2. Find "Secure Boot" (often under Security or Boot) and set'
    Say '     it to Disabled/Off. Save and exit.'
    Say '  3. Back in Windows, double-click Setup-Applecadabra again.'
    Say ''
    Say 'Nothing was changed yet. See you in a minute!'
    Pause-End
    exit
} elseif ($secureBoot -eq $false) {
    Say 'Secure Boot is off. Good, we can continue.'
} else {
    Say 'Could not read the Secure Boot setting (older BIOS?). Continuing;'
    Say 'if test-signing refuses to turn on, check Secure Boot in BIOS.'
}

# Was test-signing already on?
$bcd = bcdedit /enum '{current}' 2>$null | Out-String
$testSigningWasOn = $bcd -match 'testsigning\s+Yes'

# Trust the certificate
if (Test-Path $Cer) {
    Say 'Trusting the Applecadabra test certificate (this build only)...'
    certutil -addstore Root $Cer | Out-Host
    certutil -addstore TrustedPublisher $Cer | Out-Host
} else {
    Say 'WARNING: Applecadabra-TestSigning.cer not found next to this script.'
    Say 'Drivers will not load without it. Reinstall Applecadabra, then retry.'
}

# Enable test-signing
Say 'Turning on Windows test-signing mode...'
bcdedit /set testsigning on | Out-Host

# Try installing drivers now (works if test-signing was already active)
Install-Drivers

if ($testSigningWasOn) {
    Say ''
    Say 'Test-signing was already on, so no restart is needed.'
    Say 'Pair your Magic device in Windows Bluetooth settings (or plug'
    Say 'it in), then look for the Applecadabra icon by the clock.'
    Pause-End
    exit
}

# Register phase 2 to run once after restart, so he runs nothing twice.
$runOnce = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce'
$cmd = "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$($MyInvocation.MyCommand.Path)`" -Phase2"
try {
    Set-ItemProperty -Path $runOnce -Name 'ApplecadabraSetupPhase2' -Value $cmd
    Say ''
    Say 'One restart is needed to switch test-signing mode on.'
    Say 'After you log back in, setup part 2 runs by itself and'
    Say 'finishes installing the drivers. You do not need to run'
    Say 'anything again. (You may see a "Test Mode" watermark on the'
    Say 'desktop afterwards - that is normal for test builds.)'
} catch {
    Say ''
    Say 'One restart is needed. After restarting, double-click'
    Say 'Setup-Applecadabra one more time to finish.'
}

$restart = Read-Host 'Restart now? Type YES to restart, anything else to restart later'
if ($restart -eq 'YES') {
    Restart-Computer -Force
} else {
    Say 'Okay - restart when you are ready, then setup finishes itself.'
    Pause-End
}
