<#
.SYNOPSIS
  Instala ou remove o patch de bateria do servico Hands-Free, em Mass Storage.
.DESCRIPTION
  Substitui somente Windows\System32\BTAGService.dll na particao MainOS.
  Guarda o original e suas permissoes no PC e ao lado do arquivo no telefone.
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
$OriginalSha256 = '66730EA3AAF0FF90F90462F191F3F5FA9F6F4B5DA3A3D2D03E312F93BCD8F4C2'
$PatchedSha256 = '5DBC4BBBD5074BF7FA08B3E72EDD57958AA1393ADED5817ACE1CFA8E51C10CB1'
$MailboxRelative = 'SharedData\OEM\Public\Nokia\DeviceHub\NokiaGadgets'
$PackageSid = 'S-1-15-2-796020402-4208920268-1048302014-368276342-1612880267-4068739556-448304667'
$HandsFreeServiceSid = 'S-1-5-80-3316959809-2577409367-488518535-1805171532-1438653141'
$CiOriginalSha1 = '2a6790613c64fbc5a1fe876dc35f272652e0228f'
$CiWpInternalsSha1 = '7f28e5b37eaba758d56865d334d0420d1c33a228'
$LiveRelative = 'SharedData\OEM\Public\Nokia\DeviceHub\Service\update2\NokCgSvc.dll'
$Patcher = Join-Path $KitDir 'patch_btagservice.py'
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
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;

public static class NgHandsFreeIo {
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr p, uint acc, out IntPtr tok);
    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool LookupPrivilegeValueW(string sys, string name, out long luid);
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct TP { public uint Count; public long Luid; public uint Attr; }
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool AdjustTokenPrivileges(IntPtr tok, bool all, ref TP s, uint len, IntPtr prev, IntPtr rlen);
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(IntPtr h);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern uint GetNamedSecurityInfoW(string name, int type, uint info, out IntPtr owner, out IntPtr group, out IntPtr dacl, out IntPtr sacl, out IntPtr sd);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern uint SetNamedSecurityInfoW(string name, int type, uint info, byte[] owner, byte[] group, byte[] dacl, byte[] sacl);
    [DllImport("advapi32.dll")] static extern uint GetSecurityDescriptorLength(IntPtr sd);
    [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);

    const uint OwnerInfo = 1, GroupInfo = 2, DaclInfo = 4;
    const uint ProtectedDacl = 0x80000000, UnprotectedDacl = 0x20000000;

    static void Enable(string[] names, bool required) {
        IntPtr tok;
        if (!OpenProcessToken(GetCurrentProcess(), 0x28, out tok)) throw new Win32Exception();
        try {
            foreach (string name in names) {
                long luid;
                if (!LookupPrivilegeValueW(null, name, out luid)) throw new Win32Exception();
                TP tp = new TP(); tp.Count = 1; tp.Luid = luid; tp.Attr = 2;
                if (!AdjustTokenPrivileges(tok, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero)) throw new Win32Exception();
                if (required && Marshal.GetLastWin32Error() == 1300) throw new Exception("faltam direitos de administrador");
            }
        } finally { CloseHandle(tok); }
    }
    public static void EnablePrivileges() {
        Enable(new string[] { "SeBackupPrivilege", "SeRestorePrivilege", "SeTakeOwnershipPrivilege" }, true);
    }
    static string Hash(string path, HashAlgorithm a) {
        using (a)
        using (FileStream s = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            return BitConverter.ToString(a.ComputeHash(s)).Replace("-", "");
    }
    public static string Sha256(string path) { return Hash(path, SHA256.Create()).ToUpperInvariant(); }
    public static string Sha1(string path) { return Hash(path, SHA1.Create()).ToLowerInvariant(); }

    static RawSecurityDescriptor Read(string path) {
        IntPtr owner, group, dacl, sacl, sd;
        uint result = GetNamedSecurityInfoW(path, 1, OwnerInfo | GroupInfo | DaclInfo, out owner, out group, out dacl, out sacl, out sd);
        if (result != 0) throw new Win32Exception((int)result, "nao foi possivel ler as permissoes de " + path);
        try {
            byte[] bytes = new byte[GetSecurityDescriptorLength(sd)];
            Marshal.Copy(sd, bytes, 0, bytes.Length);
            return new RawSecurityDescriptor(bytes, 0);
        } finally { LocalFree(sd); }
    }
    public static string ReadSecurity(string path) {
        return Read(path).GetSddlForm(AccessControlSections.Owner | AccessControlSections.Group | AccessControlSections.Access);
    }
    static byte[] Bytes(SecurityIdentifier sid) {
        if (sid == null) return null;
        byte[] b = new byte[sid.BinaryLength];
        sid.GetBinaryForm(b, 0);
        return b;
    }
    static void Set(string path, uint info, byte[] owner, byte[] group, byte[] dacl) {
        uint result = SetNamedSecurityInfoW(path, 1, info, owner, group, dacl, null);
        if (result != 0) throw new Win32Exception((int)result, "nao foi possivel alterar as permissoes de " + path);
    }
    static byte[] AclBytes(RawAcl acl) {
        if (acl == null) return null;
        byte[] b = new byte[acl.BinaryLength];
        acl.GetBinaryForm(b, 0);
        return b;
    }
    public static void Unlock(string path) {
        SecurityIdentifier admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        Set(path, OwnerInfo, Bytes(admins), null, null);
        RawSecurityDescriptor sd = Read(path);
        RawAcl acl = sd.DiscretionaryAcl;
        if (acl == null) throw new Exception("a DLL nao tem uma lista de permissoes");
        acl.InsertAce(acl.Count, new CommonAce(AceFlags.None, AceQualifier.AccessAllowed, 0x1F01FF, admins, false, null));
        uint protection = (sd.ControlFlags & ControlFlags.DiscretionaryAclProtected) != 0 ? ProtectedDacl : UnprotectedDacl;
        Set(path, DaclInfo | protection, null, null, AclBytes(acl));
    }
    public static void RestoreSecurity(string path, string sddl) {
        RawSecurityDescriptor sd = new RawSecurityDescriptor(sddl);
        uint protection = (sd.ControlFlags & ControlFlags.DiscretionaryAclProtected) != 0 ? ProtectedDacl : UnprotectedDacl;
        Set(path, OwnerInfo | GroupInfo | DaclInfo | protection, Bytes(sd.Owner), Bytes(sd.Group), AclBytes(sd.DiscretionaryAcl));
    }
    public static void WriteContent(string from, string to) {
        byte[] content = File.ReadAllBytes(from);
        using (FileStream s = new FileStream(to, FileMode.Open, FileAccess.Write, FileShare.None)) {
            s.Write(content, 0, content.Length);
            s.SetLength(content.Length);
            s.Flush(true);
        }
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
    if (Test-Path -LiteralPath $path) { [NgHandsFreeIo]::Sha256($path) } else { '' }
}
function FindPython {
    foreach ($name in @('py', 'python', 'python3')) {
        $cmd = Get-Command $name -ErrorAction SilentlyContinue
        if ($cmd) { return $cmd.Source }
    }
    throw 'Python 3 nao foi encontrado. Instale o Python e o pacote pefile.'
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


function Copy-Checked([string]$from, [string]$to, [string]$expectedHash) {
    $folder = Split-Path -Parent $to
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    if ((HashOf $to) -eq $expectedHash) { return }
    if (Test-Path -LiteralPath $to) {
        throw "Ja existe outro arquivo em $to. Ele nao foi sobrescrito."
    }
    Copy-Item -LiteralPath $from -Destination $to
    if ((HashOf $to) -ne $expectedHash) {
        throw "A copia $to nao conferiu o hash."
    }
}

function Grant([string]$path, [string]$sid, [string]$rights) {
    & icacls $path /grant "*${sid}:$rights" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Nao foi possivel conceder permissao a $sid em $path." }
}

function Revoke([string]$path, [string]$sid) {
    if (-not (Test-Path -LiteralPath $path)) { return }
    & icacls $path /remove:g "*$sid" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Nao foi possivel remover a permissao de $sid em $path." }
}

function Ensure-Mailbox {
    $mailbox = Join-Path $Data $MailboxRelative
    $folder = Join-Path $mailbox 'handsfree'
    New-Item -ItemType Directory -Force -Path $folder | Out-Null

    $toggle = Join-Path $mailbox 'modern-gadgets.txt'
    if (-not (Test-Path -LiteralPath $toggle)) {
        $localToggle = Join-Path $Data 'Users\DefApps\APPDATA\Local\Packages\NokiaGadgets.Uwp_x0pjpdht0k6c4\LocalState\modern-gadgets.txt'
        if (Test-Path -LiteralPath $localToggle) {
            Copy-Item -LiteralPath $localToggle -Destination $toggle
        } else {
            [IO.File]::WriteAllText($toggle, 'false', [Text.Encoding]::ASCII)
            Say 'A preferencia do app nao foi encontrada. Abra o Nokia Gadgets e confira "Usar Gadgets moderno".' 'Yellow'
        }
    }

    if (-not $TestRoot) {
        foreach ($sid in @('SY', 'BA')) { Grant $folder $sid '(OI)(CI)F' }
        Grant $folder $PackageSid '(OI)(CI)M'
        Grant $folder $HandsFreeServiceSid '(OI)(CI)M'
        # The app may recreate the toggle file; inheritable read access keeps it readable.
        Grant $mailbox $PackageSid '(OI)(CI)M'
        Grant $mailbox $HandsFreeServiceSid '(OI)R'
        Grant $toggle $HandsFreeServiceSid 'R'
    }
    Say "Pasta de bateria pronta em $folder"
}

function Get-SavedSecurity {
    foreach ($path in @($script:sideSecurity, $script:backupSecurity)) {
        if (Test-Path -LiteralPath $path) {
            $value = [IO.File]::ReadAllText($path).Trim()
            if ($value) { return $value }
        }
    }
    throw 'Falta a copia das permissoes originais do BTAGService.dll.'
}

function Save-Security([string]$live) {
    $pending = Test-Path -LiteralPath $script:pendingSecurity
    if ($pending) {
        $saved = [IO.File]::ReadAllText($script:pendingSecurity).Trim()
    } elseif ((HashOf $live) -eq $OriginalSha256) {
        $saved = [NgHandsFreeIo]::ReadSecurity($live)
    } else {
        $saved = Get-SavedSecurity
    }
    [IO.File]::WriteAllText($script:backupSecurity, $saved, [Text.Encoding]::ASCII)
    [IO.File]::WriteAllText($script:sideSecurity, $saved, [Text.Encoding]::ASCII)
    return $saved
}

function Write-Protected([string]$from, [string]$live, [string]$expectedHash, [string]$security) {
    if ($TestRoot) {
        [NgHandsFreeIo]::WriteContent($from, $live)
    } else {
        [IO.File]::WriteAllText($script:pendingSecurity, $security, [Text.Encoding]::ASCII)
        $failure = $null
        try {
            [NgHandsFreeIo]::Unlock($live)
            [NgHandsFreeIo]::WriteContent($from, $live)
        } catch {
            $failure = $_
        }
        try {
            [NgHandsFreeIo]::RestoreSecurity($live, $security)
            Remove-Item -LiteralPath $script:pendingSecurity -Force
        } catch {
            throw "Nao foi possivel restaurar as permissoes originais de $live. Rode o instalador novamente. $($_.Exception.Message)"
        }
        if ($failure) { throw $failure }
    }
    if ((HashOf $live) -ne $expectedHash) {
        throw "A escrita de $live nao conferiu o hash."
    }
}

function Remove-BatteryData {
    $mailbox = Join-Path $Data $MailboxRelative
    $folder = Join-Path $mailbox 'handsfree'
    if (Test-Path -LiteralPath $folder) {
        Get-ChildItem -LiteralPath $folder -Filter 'handsfree-battery-*.txt' -File -Force | Remove-Item -Force
        if (@(Get-ChildItem -LiteralPath $folder -Force).Count -eq 0) {
            Remove-Item -LiteralPath $folder -Force
        }
    }
    if (-not $TestRoot) {
        Revoke (Join-Path $mailbox 'modern-gadgets.txt') $HandsFreeServiceSid
        Revoke $mailbox $HandsFreeServiceSid
    }
}

try {
    New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
    Say $(if ($Uninstall) { 'Removendo o patch do Hands-Free' } else { 'Instalando o patch do Hands-Free' }) 'Cyan'

    if ($TestRoot) {
        $root = (Resolve-Path -LiteralPath $TestRoot).Path.TrimEnd('\') + '\'
        if (-not $TestData) { throw 'O ensaio precisa de -TestData.' }
        $Data = (Resolve-Path -LiteralPath $TestData).Path.TrimEnd('\') + '\'
    } else {
        $phone = FindPhone
        Say "Telefone encontrado: $($phone.Disk.FriendlyName), disco $($phone.Disk.Number)"
        [NgHandsFreeIo]::EnablePrivileges()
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

    $live = Join-Path $sys 'BTAGService.dll'
    $side = Join-Path $sys 'BTAGService.original.dll'
    $backupDir = Join-Path $OutDir 'backup'
    $backup = Join-Path $backupDir 'BTAGService.dll'
    $script:sideSecurity = Join-Path $sys 'BTAGService.original.sddl'
    $script:backupSecurity = Join-Path $backupDir 'BTAGService.original.sddl'
    $script:pendingSecurity = Join-Path $sys 'BTAGService.pending.sddl'

    $liveHash = HashOf $live
    $sideHash = HashOf $side
    $backupHash = HashOf $backup
    if (-not $liveHash) { throw "Nao achei $live. Nada foi alterado." }

    $isOriginal = $liveHash -eq $OriginalSha256
    $isPatched = $liveHash -eq $PatchedSha256
    $pending = Test-Path -LiteralPath $script:pendingSecurity
    # An interrupted write can leave a partial file. Only the pending marker
    # created by this installer allows recovering such a file.
    if (-not $isOriginal -and -not $isPatched -and -not $pending) {
        throw "O BTAGService.dll do telefone nao e a versao verificada ($liveHash). Nada foi alterado."
    }

    Say "Windows\System32\BTAGService.dll: $(if ($isOriginal) { 'original' } elseif ($isPatched) { 'com patch' } else { 'gravacao interrompida' })"

    if (-not $Uninstall) {
        if (-not (Test-Path -LiteralPath $Patcher)) { throw "Falta o patcher: $Patcher" }
        if (-not $TestRoot) {
            $ci = [NgHandsFreeIo]::Sha1((Join-Path $sys 'ci.dll'))
            if ($ci -eq $CiOriginalSha1) {
                throw 'Root Access nao esta ligado. No Lumia, ligue Enable Root Access no WPInternals. Nada foi alterado.'
            }
            if ($ci -ne $CiWpInternalsSha1) {
                throw "ci.dll nao e o arquivo do WPInternals ($ci). Nada foi alterado."
            }
            Say 'Root Access ligado.' 'Green'
        }

        $source = $null
        if ($isOriginal) { $source = $live }
        elseif ($sideHash -eq $OriginalSha256) { $source = $side }
        elseif ($backupHash -eq $OriginalSha256) { $source = $backup }
        if (-not $source) { throw 'Falta o backup original do BTAGService.dll. Nada foi alterado.' }

        $patched = Join-Path $OutDir 'BTAGService.patched.dll'
        InvokePatcher $source $patched
        if ((HashOf $patched) -ne $PatchedSha256) {
            throw 'O patch gerado nao confere com a versao esperada pelo instalador. Nada foi alterado no telefone.'
        }

        if (-not $Yes) {
            [void](Read-Host 'Nao desconecte o telefone ate o fim. Enter para gravar, ou feche a janela')
        }

        New-Item -ItemType Directory -Force -Path $backupDir | Out-Null
        Copy-Checked $source $backup $OriginalSha256
        Copy-Checked $backup $side $OriginalSha256

        $security = ''
        if (-not $TestRoot) { $security = Save-Security $live }

        # Prepare permissions before replacing the service, so a permission
        # failure leaves the original service in place.
        Ensure-Mailbox

        if (-not $isPatched) {
            $touched = $true
            Write-Protected $patched $live $PatchedSha256 $security
        } elseif ($pending -and -not $TestRoot) {
            [NgHandsFreeIo]::RestoreSecurity($live, $security)
            Remove-Item -LiteralPath $script:pendingSecurity -Force
        }
        if (-not $TestRoot) { Write-VolumeCache -DriveLetter $root[0] }
        Say 'Pronto: o BTAGService.dll recebeu o patch. O original ficou no backup do PC e em BTAGService.original.dll no telefone.' 'Green'
    } else {
        if ($isOriginal) {
            if ($pending -and -not $TestRoot) {
                [NgHandsFreeIo]::RestoreSecurity($live, (Get-SavedSecurity))
                Remove-Item -LiteralPath $script:pendingSecurity -Force
            }
            Say 'O telefone ja tem o BTAGService.dll original.' 'Green'
        } else {
            $restore = $null
            if ($sideHash -eq $OriginalSha256) { $restore = $side }
            elseif ($backupHash -eq $OriginalSha256) { $restore = $backup }
            if (-not $restore) {
                throw 'Nao ha copia original no telefone nem na pasta backup deste kit. Nada foi alterado.'
            }
            $security = ''
            if (-not $TestRoot) { $security = Get-SavedSecurity }
            if (-not $Yes) {
                [void](Read-Host 'Nao desconecte o telefone ate o fim. Enter para restaurar, ou feche a janela')
            }
            $touched = $true
            Write-Protected $restore $live $OriginalSha256 $security
            Say 'Pronto: o BTAGService.dll original foi restaurado.' 'Green'
        }

        Remove-BatteryData
        foreach ($path in @($side, $script:sideSecurity)) {
            if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force }
        }
        if (-not $TestRoot) { Write-VolumeCache -DriveLetter $root[0] }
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
