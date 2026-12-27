<#
.SYNOPSIS
  Instala ou remove o patch do Device Hub no telefone, em Mass Storage.

.DESCRIPTION
  Substitui somente o NokCgSvc.dll de Update2 na particao Data.
  O host de System32 nao e tocado.
  Antes de qualquer escrita, o original vai para backup\ no PC e uma copia
  NokCgSvc.nokia.dll fica ao lado do arquivo no telefone.
  -TestRoot / -TestData / -OutDir / -Yes existem para o ensaio em pasta falsa.
#>
[CmdletBinding()]
param(
    [switch]$Uninstall,
    [string]$TestRoot,
    [string]$TestData,
    [string]$OutDir,
    [switch]$Yes
)

Set-StrictMode -Version 2
$ErrorActionPreference = 'Stop'

$KitDir = if ($PSScriptRoot) { $PSScriptRoot } else { Split-Path -Parent $MyInvocation.MyCommand.Path }
if (-not $OutDir) { $OutDir = $KitDir }

$MainOsGuid = 'a76b8ce2-0187-4c13-8fca-8651c9b0620a'
$OriginalSha256 = 'A90231434C5EAE880AF27B6D08B41D59FB01A17481329FBC1927FA495D1125C1'
$PreviousPatchedSha256 = @(
    'E9B1C58CAF9AFAF545B33D2DE307F808BA495E9B22119EF48A721B7E5081CFBB',
    '0CFB5ACD02F5E60979142DAFB00A7B6F742E7FDAB22EA151FB12DEFD9851A9A9',
    'CE7C2A9BEA69F0BD38C0489861E074979818407846EB5B688CA342E2216B39FE',
    '44CA0A87C8EDB8B240184DB262A2F6C6C31B0A9F3E578973324EA130C10C7B67',
    '4B9D5D5E1F5A2ECAB6C6187A68373C117520D61C82AF470C1C088A20D4884E0D',
    'CCB0C959A821C9E0701CCD4B13B69B1B54959B6161FA60026B8BE0BA61F14D2A',
    'BCA611FF51AC409383A58CBDD6A5CE7D30AA6829AFB1FACB121AAF3DEF053CA7',
    '95B52AB49BE5212D5E3243B4AA90D1998CFED3D396E9088CA0E413CEDEB0A5E6',
    'CBAE5B09D8BF0302DAA8E5944E8540DA5494EBCFA9E3F495D21D750F0D4248B1'
)
$MailboxRelative = 'SharedData\OEM\Public\Nokia\DeviceHub\NokiaGadgets'
$PackageSid = 'S-1-15-2-796020402-4208920268-1048302014-368276342-1612880267-4068739556-448304667'
$DeviceHubServiceSid = 'S-1-5-80-4043472911-3208990720-2811499495-3419928881-3870544269'
$HostSha256 = '5B93CD373BB6DB110B927F304BCBED4AF9558E393A45133D4CF95E0621AD172F'
$CiOriginalSha1 = '2a6790613c64fbc5a1fe876dc35f272652e0228f'
$CiWpInternalsSha1 = '7f28e5b37eaba758d56865d334d0420d1c33a228'
$LiveRelative = 'SharedData\OEM\Public\Nokia\DeviceHub\Service\update2\NokCgSvc.dll'
$SideCopyName = 'NokCgSvc.nokia.dll'
$Patcher = Join-Path $KitDir 'patch_nokcgsvc.py'
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$log = Join-Path $OutDir "log_$stamp.txt"
$exit = 0
$touched = $false
$tempLetter = $null
$root = $null
$Data = ''

Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
public static class NgIo {
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr p, uint acc, out IntPtr tok);
    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool LookupPrivilegeValueW(string sys, string name, out long luid);
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct TP { public uint Count; public long Luid; public uint Attr; }
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool AdjustTokenPrivileges(IntPtr tok, bool all, ref TP s, uint len, IntPtr prev, IntPtr rl);
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(IntPtr h);
    public static void EnablePrivileges() {
        foreach (string name in new string[] { "SeBackupPrivilege", "SeRestorePrivilege" }) {
            IntPtr tok;
            if (!OpenProcessToken(GetCurrentProcess(), 0x28, out tok)) throw new Win32Exception();
            try {
                long luid;
                if (!LookupPrivilegeValueW(null, name, out luid)) throw new Win32Exception();
                TP tp = new TP(); tp.Count = 1; tp.Luid = luid; tp.Attr = 2;
                if (!AdjustTokenPrivileges(tok, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero)) throw new Win32Exception();
                if (Marshal.GetLastWin32Error() == 1300) throw new Exception("faltam direitos de administrador");
            } finally { CloseHandle(tok); }
        }
    }
    public static string Sha256(string path) {
        using (SHA256 a = SHA256.Create())
        using (FileStream s = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            return BitConverter.ToString(a.ComputeHash(s)).Replace("-", "").ToUpperInvariant();
    }
    public static string Sha1(string path) {
        using (SHA1 a = SHA1.Create())
        using (FileStream s = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            return BitConverter.ToString(a.ComputeHash(s)).Replace("-", "").ToLowerInvariant();
    }
}
'@

function Note([string]$text) {
    New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
    [IO.File]::AppendAllText($log, ($text -replace '\r?\n', "`r`n") + "`r`n", [Text.Encoding]::UTF8)
}
function Say([string]$text, [string]$color = 'Gray') {
    Write-Host $text -ForegroundColor $color
    Note $text
}
function HashOf([string]$path) {
    if (Test-Path -LiteralPath $path) { [NgIo]::Sha256($path) } else { '' }
}
function FindPython {
    foreach ($name in @('py', 'python', 'python3')) {
        $cmd = Get-Command $name -ErrorAction SilentlyContinue
        if ($cmd) { return $cmd.Source }
    }
    throw 'Python 3 nao foi encontrado. Instale o Python e os pacotes pefile e keystone-engine.'
}
function InvokePatcher([string]$source, [string]$destination) {
    $python = FindPython
    $args = @()
    if ((Split-Path -Leaf $python) -eq 'py.exe') { $args += '-3' }
    $args += @($Patcher, '--source', $source, '--out', $destination)
    & $python @args
    if ($LASTEXITCODE -ne 0) { throw "O patcher falhou ao gerar $destination." }
    if (-not (Test-Path -LiteralPath $destination)) { throw "O patcher nao gravou $destination." }
}
function FindPhone {
    $found = @()
    foreach ($part in @(Get-Partition | Where-Object { ("$($_.Guid)" -replace '[{}]', '') -eq $MainOsGuid })) {
        $disk = Get-Disk -Number $part.DiskNumber
        if ($disk.IsSystem -or $disk.IsBoot) { continue }
        if ("$($disk.Path)" -notmatch 'prod_(phone_)?mmc_stor') { continue }
        $found += [pscustomobject]@{ Part = $part; Disk = $disk }
    }
    if ($found.Count -eq 0) {
        throw "Telefone nao encontrado.`nConecte o cabo e coloque o aparelho em Mass Storage (no Lumia, pelo WPInternals). No Este Computador deve aparecer o disco MainOS."
    }
    if ($found.Count -gt 1) { throw 'Ha mais de um telefone conectado. Deixe so um e rode de novo.' }
    $phone = $found[0]
    if ($phone.Disk.IsOffline -or $phone.Disk.IsReadOnly) {
        throw 'O disco do telefone esta offline ou somente leitura. Reconecte e rode de novo.'
    }
    $phone
}
function Test-DataRoot([string]$volume) {
    $apps = Join-Path $volume 'Programs\WindowsApps'
    $live = Join-Path $volume $LiveRelative
    return (Test-Path -LiteralPath $apps) -or (Test-Path -LiteralPath $live)
}
function FindData($part) {
    foreach ($candidate in @(Get-Partition -DiskNumber $part.DiskNumber | Where-Object { $_.PartitionNumber -ne $part.PartitionNumber -and $_.Size -gt 256MB } | Sort-Object Size -Descending)) {
        $volume = @($candidate.AccessPaths | Where-Object { $_ -like '\\?\Volume*' })[0]
        if (-not $volume) { continue }
        try { if (Test-DataRoot $volume) { return $volume } } catch { }
    }
    ''
}
function Write-Replacement([string]$from, [string]$to, [string]$expectedHash) {
    $folder = Split-Path -Parent $to
    if (-not (Test-Path -LiteralPath $folder)) { New-Item -ItemType Directory -Force -Path $folder | Out-Null }
    if (Test-Path -LiteralPath $to) {
        $item = Get-Item -LiteralPath $to -Force
        if ($item.Attributes -band [IO.FileAttributes]::ReadOnly) {
            $item.Attributes = $item.Attributes -band (-bnot [IO.FileAttributes]::ReadOnly)
        }
    }
    Copy-Item -LiteralPath $from -Destination $to -Force
    if ((HashOf $to) -ne $expectedHash) {
        throw "A escrita de $to nao conferiu o hash. Rode de novo; se repetir, confira o cabo."
    }
}
function Ensure-Mailbox {
    $mailbox = Join-Path $Data $MailboxRelative
    $drop = Join-Path $mailbox 'devicehub-drop'
    New-Item -ItemType Directory -Force -Path $drop | Out-Null
    $toggleSrc = Join-Path $Data 'Users\DefApps\APPDATA\Local\Packages\NokiaGadgets.Uwp_x0pjpdht0k6c4\LocalState\modern-gadgets.txt'
    $toggleDst = Join-Path $mailbox 'modern-gadgets.txt'
    $copied = $false
    try {
        if (Test-Path -LiteralPath $toggleSrc) {
            Copy-Item -LiteralPath $toggleSrc -Destination $toggleDst -Force
            $copied = $true
        }
    } catch {
        $copied = $false
    }
    if (-not $copied) {
        $srcDir = Split-Path -Parent $toggleSrc
        if (Test-Path -LiteralPath $srcDir) {
            & robocopy $srcDir $mailbox 'modern-gadgets.txt' /B /NFL /NDL /NJH /NJS /NC /NS | Out-Null
            if ($LASTEXITCODE -ge 8) {
                Say 'Nao copiei o toggle do LocalState para a mailbox. O app 1.0.12 grava de novo ao abrir.' 'Yellow'
            }
        }
    }
    if (-not $TestRoot) {
        foreach ($sid in @('SY', 'BA', $PackageSid, $DeviceHubServiceSid)) {
            & icacls $mailbox /grant "*${sid}:(OI)(CI)F" | Out-Null
        }
    }
    Say "Mailbox pronta em $mailbox"
}
function Copy-Checked([string]$from, [string]$to, [string]$expectedHash) {
    $folder = Split-Path -Parent $to
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    if ((HashOf $to) -eq $expectedHash) { return }
    if (Test-Path -LiteralPath $to) { Remove-Item -LiteralPath $to -Force }
    Copy-Item -LiteralPath $from -Destination $to -Force
    if ((HashOf $to) -ne $expectedHash) {
        throw "A copia $to nao conferiu o hash. Nada mais sera escrito no telefone."
    }
}

try {
    New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
    if (-not (Test-Path -LiteralPath $Patcher)) { throw "Falta o patcher: $Patcher" }

    Say $(if ($Uninstall) { 'Removendo o patch do Device Hub' } else { 'Instalando o patch do Device Hub' }) 'Cyan'
    Say 'Conferindo o kit...'

    if ($TestRoot) {
        $root = (Resolve-Path -LiteralPath $TestRoot).Path.TrimEnd('\') + '\'
        if (-not $TestData) { throw 'O ensaio precisa de -TestData.' }
        $Data = (Resolve-Path -LiteralPath $TestData).Path.TrimEnd('\') + '\'
        try { [NgIo]::EnablePrivileges() } catch { }
    } else {
        $phone = FindPhone
        Say "Telefone encontrado: $($phone.Disk.FriendlyName), disco $($phone.Disk.Number)"
        [NgIo]::EnablePrivileges()
        $part = $phone.Part
        if ([int][char]$part.DriveLetter -ne 0) {
            $root = "$($part.DriveLetter):\"
        } else {
            $used = @(Get-PSDrive -PSProvider FileSystem | ForEach-Object { $_.Name.ToUpperInvariant() })
            $letter = @([char[]](90..68) | ForEach-Object { [string]$_ } | Where-Object { $used -notcontains $_ })[0]
            Add-PartitionAccessPath -DiskNumber $part.DiskNumber -PartitionNumber $part.PartitionNumber -AccessPath "${letter}:\"
            $tempLetter = [pscustomobject]@{ Part = $part; Path = "${letter}:\" }
            for ($i = 0; $i -lt 30 -and -not (Test-Path -LiteralPath "${letter}:\"); $i++) { Start-Sleep -Milliseconds 500 }
            $root = "${letter}:\"
        }
        $Data = FindData $part
    }

    $sys = Join-Path $root 'Windows\System32'
    if (-not (Test-Path -LiteralPath (Join-Path $sys 'ntoskrnl.exe'))) {
        throw "O disco $root nao tem o Windows do telefone. Nada foi alterado."
    }
    if (Test-Path -LiteralPath (Join-Path $root 'Windows\SysArm32')) {
        throw 'Este telefone tem Windows 64 bits. O patch e so para ARM32. Nada foi alterado.'
    }
    if (-not $Data) { throw 'Nao achei a particao Data do telefone. Nada foi alterado.' }

    $hostDll = Join-Path $sys 'NokCgSvc.dll'
    $hostHash = HashOf $hostDll
    if ($hostHash -ne $HostSha256) {
        throw "O NokCgSvc.dll de System32 nao e o host esperado ($hostHash). Nada foi alterado."
    }

    $live = Join-Path $Data $LiveRelative
    $side = Join-Path (Split-Path -Parent $live) $SideCopyName
    $backup = Join-Path (Join-Path $OutDir 'backup') 'NokCgSvc.dll'
    $liveHash = HashOf $live
    $sideHash = HashOf $side
    $backupHash = HashOf $backup

    if (-not $liveHash) { throw "Nao achei $live. Nada foi alterado." }

    $originalOnPhone = $liveHash -eq $OriginalSha256
    $previousPatchOnPhone = $PreviousPatchedSha256 -contains $liveHash
    $patchedOnPhone = $false
    $probeSource = $null
    if ($sideHash -eq $OriginalSha256) { $probeSource = $side }
    elseif ($backupHash -eq $OriginalSha256) { $probeSource = $backup }
    elseif ($originalOnPhone) { $probeSource = $live }

    $expectedPatched = ''
    if ($probeSource) {
        $probe = Join-Path $OutDir 'NokCgSvc.probe.dll'
        InvokePatcher $probeSource $probe
        $expectedPatched = HashOf $probe
        Remove-Item -LiteralPath $probe -Force
        $patchedOnPhone = $liveHash -eq $expectedPatched
    }

    Say "System32\NokCgSvc.dll: host intacto"
    Say "Update2\NokCgSvc.dll: $(if ($originalOnPhone) { 'original Nokia' } elseif ($patchedOnPhone) { 'ja patchado' } elseif ($previousPatchOnPhone) { 'patch anterior' } else { "desconhecido ($liveHash)" })"

    if (-not $Uninstall) {
        if (-not $TestRoot) {
            $ci = [NgIo]::Sha1((Join-Path $sys 'ci.dll'))
            if ($ci -eq $CiOriginalSha1) {
                throw 'Root Access nao esta ligado. Sem isso o telefone nao carrega a DLL patchada. No Lumia, ligue Enable Root Access no WPInternals. Nada foi alterado.'
            }
            if ($ci -ne $CiWpInternalsSha1) {
                throw "ci.dll nao e o arquivo do WPInternals ($ci). Nada foi alterado."
            }
            Say 'Root Access ligado.' 'Green'
        }

        if (-not $originalOnPhone -and -not $patchedOnPhone -and -not $previousPatchOnPhone) {
            throw 'O NokCgSvc.dll de Update2 ja foi alterado por outra coisa. Nada foi alterado.'
        }
        if ($patchedOnPhone) {
            Say 'O patch ja esta no telefone. Nada a gravar.' 'Green'
            Ensure-Mailbox
        } else {
            if (-not $Yes) {
                [void](Read-Host 'Nao desconecte o telefone ate o fim. Enter para gravar, ou feche a janela')
            }
            if ($originalOnPhone) {
                Copy-Checked $live $backup $OriginalSha256
                Copy-Checked $live $side $OriginalSha256
            } else {
                if ($backupHash -ne $OriginalSha256) {
                    if ($sideHash -ne $OriginalSha256) {
                        throw 'O patch anterior esta no telefone, mas falta a copia original em backup ou em NokCgSvc.nokia.dll. Nada foi alterado.'
                    }
                    Copy-Checked $side $backup $OriginalSha256
                }
                if ($sideHash -ne $OriginalSha256) {
                    Copy-Checked $backup $side $OriginalSha256
                }
            }
            $patched = Join-Path $OutDir 'NokCgSvc.patched.dll'
            InvokePatcher $backup $patched
            $patchedHash = HashOf $patched
            $touched = $true
            Write-Replacement $patched $live $patchedHash
            if ((HashOf $live) -ne $patchedHash) { throw 'O arquivo no telefone nao ficou com o hash patchado.' }
            if ((HashOf $hostDll) -ne $HostSha256) { throw 'O host de System32 mudou. Isso nao deveria acontecer.' }
            if (-not $TestRoot) { Write-VolumeCache -DriveLetter $root[0] }
            Ensure-Mailbox
            Say 'Pronto: Update2 recebeu o patch, o original ficou no backup do PC e em NokCgSvc.nokia.dll.' 'Green'
        }
    } else {
        if ($originalOnPhone) {
            Say 'O telefone ja tem o NokCgSvc.dll original. Nada a remover.' 'Green'
        } else {
            $restore = $null
            if ($sideHash -eq $OriginalSha256) { $restore = $side }
            elseif ($backupHash -eq $OriginalSha256) { $restore = $backup }
            if (-not $restore) {
                throw 'Nao ha copia original no telefone nem na pasta backup deste kit. Rode o uninstall a partir da mesma pasta em que instalou. Nada foi alterado.'
            }
            if (-not $originalOnPhone -and -not $patchedOnPhone -and -not $previousPatchOnPhone) {
                throw 'O NokCgSvc.dll de Update2 ja foi alterado por outra coisa. Nada foi alterado.'
            }
            if (-not $Yes) {
                [void](Read-Host 'Nao desconecte o telefone ate o fim. Enter para restaurar, ou feche a janela')
            }
            $touched = $true
            Write-Replacement $restore $live $OriginalSha256
            if (Test-Path -LiteralPath $side) { Remove-Item -LiteralPath $side -Force }
            if ((HashOf $hostDll) -ne $HostSha256) { throw 'O host de System32 mudou. Isso nao deveria acontecer.' }
            $soundLocal = Join-Path $Data 'Users\DefApps\APPDATA\Local\Packages\NokiaGadgets.Uwp_x0pjpdht0k6c4\LocalState'
            foreach ($soundFile in @('treasure-tag-sound-service.txt', 'treasure-tag-sound-request.txt', 'treasure-tag-sound-response.txt')) {
                $soundPath = Join-Path $soundLocal $soundFile
                if (Test-Path -LiteralPath $soundPath) {
                    try {
                        Remove-Item -LiteralPath $soundPath -Force
                    } catch {
                        Say "Nao removi $soundPath : $($_.Exception.Message)" 'Yellow'
                    }
                }
            }
            if (-not $TestRoot) { Write-VolumeCache -DriveLetter $root[0] }
            Say 'Pronto: o NokCgSvc.dll original voltou para Update2.' 'Green'
        }
    }

    Say 'Ejecte o disco do telefone com Remover hardware com seguranca e segure o botao de energia ate reiniciar.'
} catch {
    $exit = 1
    Say "ERRO: $($_.Exception.Message)" 'Red'
    if ($touched) {
        Say 'A gravacao parou no meio. Com o telefone ainda em Mass Storage, rode install.cmd ou uninstall.cmd de novo.' 'Yellow'
    }
    Note "$($_.Exception.GetType().FullName), line $($_.InvocationInfo.ScriptLineNumber)"
} finally {
    if ($tempLetter) {
        try { Remove-PartitionAccessPath -DiskNumber $tempLetter.Part.DiskNumber -PartitionNumber $tempLetter.Part.PartitionNumber -AccessPath $tempLetter.Path } catch { }
    }
    if (Test-Path -LiteralPath $OutDir) { Write-Host "Log: $log" }
}
exit $exit
