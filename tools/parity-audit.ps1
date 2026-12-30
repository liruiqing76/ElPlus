# Parity audit: find public members present on a WPF control but absent from the
# WinForms side (the control itself, or the matching Options/Config model class).
# Rules are documented in docs/PARITY-AUDIT.md. Keep this file ASCII-only so that
# Windows PowerShell 5.1 can parse it regardless of the active code page.
param(
    [string]$Root = "",
    [switch]$Detail,
    [switch]$Json
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($Root)) {
    $Root = Split-Path -Parent $PSScriptRoot
}

$wpfDir = Join-Path $Root "src/ElPlus.Wpf/Controls"
$winDir = Join-Path $Root "src/ElPlus.WinForms/Controls"

# A public member declaration: property, field, method or event.
# The opening brace may sit on the following line, so it is optional here.
# Type declarations (enum/class/record/struct/interface/delegate) are skipped: the
# goal counts Element Plus *properties and events*, and a WPF file that declares
# "public enum ElButtonType" is not a property gap -- WinForms declares its enums
# in its own files and the name simply differs.
$memberPattern = '^\s*public\s+(?!static\s+class\b|const\b|static\s+readonly\b|override\b|abstract\b|enum\b|class\b|record\b|struct\b|interface\b|delegate\b|sealed\b|readonly\s+struct\b)[\w\<\>\?\[\]\.\, ]+\s+(\w+)\s*($|\{|=>|\()'
$eventPattern = '^\s*public\s+event\s+[\w\<\>\?\.]+\s+(\w+)'

# Excluded: WPF-only infrastructure (scroll host, commands, lifecycle hooks,
# dependency-property plumbing) and styling/template surfaces WinForms does not have.
$excluded = @(
    '^On\w+$',
    'Command$', 'Commands$', '^CanExecute$', '^CanExecuteChanged$', '^Execute$',
    '^PropertyChanged$', '^Model$', '^Item$', '^Timer$', '^Handles$', '^Handle$',
    '^IsClosed$', '^Closed$', '^Add$', '^Remove$', '^Change$', '^Changed$',
    # System.Windows.Forms.Control already declares these; a WinForms control inherits them
    # and cannot (and need not) redeclare them, so they are not a real gap.
    '^TextChanged$', '^FontChanged$', '^BackColorChanged$', '^ForeColorChanged$',
    # WinForms Control.Text (button caption) and Control.Controls (child collection)
    # collide with WPF ElButton.Text (bool text button) and ElInputNumber.Controls
    # (bool show steppers). WinForms exposes TextButton / ShowControls instead;
    # documented as intentional breaking renames in STANDARDS.md.
    '^Text$', '^Controls$',
    '^ScrollOwner$', '^VerticalOffset$', '^HorizontalOffset$',
    '^ExtentHeight$', '^ExtentWidth$', '^ViewportHeight$', '^ViewportWidth$',
    '^CanVerticallyScroll$', '^CanHorizontallyScroll$', '^MouseWheel\w+$',
    '^Line(Up|Down|Left|Right)$', '^Page(Up|Down|Left|Right)$',
    '^Set\w*Offset$', '^ApplyHorizontalOffset$', '^SetScroll\w+$', '^MakeVisible$', '^DoLayout$',
    'Template$', '^ClassName$', '^ElPopupEffect$', '^PopperClass$', '^Teleported$', '^AppendToBody$',
    '^Size$', '^ItemHeight$', '^ItemPadding$', '^ButtonHeight$', '^NodeHeight$', '^StepSpacing$',
    # CSS / style surfaces: Element Plus exposes these as CSS class names (row-class-name,
    # cell-class-name, ...) or WPF Style objects. WinForms self-draws with no CSS layer and
    # no Style type, so there is no honest counterpart; the visual semantics live in the
    # WinForms theme service instead. Documented in docs/PARITY-AUDIT.md.
    'ClassName$', 'Style$'
)
$excludedRegex = ($excluded | ForEach-Object { "($_)" }) -join '|'

# Any type declaration, at any visibility: used only to track which type encloses a
# member, so that members of nested private helper classes are not counted.
$typePattern = '^\s*(public|internal|private|protected)?\s*(static\s+|sealed\s+|abstract\s+|partial\s+|readonly\s+)*\b(class|record|struct|interface|enum)\s+(\w+)'

# Members of the file's PRIMARY type only. A file such as ElMessage.cs declares a
# public facade plus private helpers (MessageHost, MessageEntry, ...) whose public
# members are implementation detail, not Element Plus API; counting them inflated
# the gap list. Depth tracking keeps the innermost enclosing type.
function Get-PublicMembers {
    param([string]$Path, [string]$PrimaryType)
    $names = @{}
    if (-not (Test-Path $Path)) { return $names }

    # UTF8 is required: Windows PowerShell 5.1 defaults to the ANSI code page, which
    # mangles the Chinese XML doc comments in these files. A truncated multi-byte
    # character swallows the following CR/LF, two lines merge, and the brace depth
    # tracker desyncs -- which silently under-reports gaps.
    $lines = Get-Content $Path -Encoding UTF8
    $depth = 0
    $stack = New-Object System.Collections.ArrayList

    foreach ($line in $lines) {
        # A type's body opens on a later line, so remember its brace depth and only
        # treat it as entered once the depth actually grows past that point.
        $typeMatch = [regex]::Match($line, $typePattern)
        if ($typeMatch.Success) {
            [void]$stack.Add(@{ Name = $typeMatch.Groups[4].Value; Depth = $depth; Entered = $false })
        }

        if ($stack.Count -gt 0 -and $stack[$stack.Count - 1].Name -eq $PrimaryType) {
            $m = [regex]::Match($line, $memberPattern)
            if (-not $m.Success) { $m = [regex]::Match($line, $eventPattern) }
            if ($m.Success) { $names[$m.Groups[1].Value] = $true }
        }

        $depth += ([regex]::Matches($line, '\{')).Count
        $depth -= ([regex]::Matches($line, '\}')).Count

        while ($stack.Count -gt 0) {
            $top = $stack[$stack.Count - 1]
            if ($depth -gt $top.Depth) { $top.Entered = $true }
            if ($top.Entered -and $depth -le $top.Depth) { $stack.RemoveAt($stack.Count - 1) } else { break }
        }
    }
    return $names
}

# WinForms carries per-instance configuration on Options/Config objects, so those
# members count as aligned even though they are not on the control itself.
function Get-OptionsMembers {
    param([string]$Dir)
    $names = @{}
    Get-ChildItem $Dir -Recurse -Filter '*.cs' | ForEach-Object {
        $text = Get-Content $_.FullName -Raw -Encoding UTF8
        if ($text -match '(class|record)\s+El\w+(Options|Config|Props|Settings|Models?)\b') {
            [regex]::Matches($text, '(?m)^\s*public\s+[\w\<\>\?\[\]\.]+\s+(\w+)\s*(\{|=>)') |
                ForEach-Object { $names[$_.Groups[1].Value] = $true }
        }
    }
    return $names
}

$optionsMembers = Get-OptionsMembers (Join-Path $Root "src/ElPlus.WinForms")

$rows = @()
$total = 0

Get-ChildItem $wpfDir -Filter 'El*.cs' | ForEach-Object {
    $control = $_.BaseName
    $winPath = Join-Path $winDir "$control.cs"
    if (-not (Test-Path $winPath)) { return }

    $wpfMembers = Get-PublicMembers -Path $_.FullName -PrimaryType $control
    $winMembers = Get-PublicMembers -Path $winPath -PrimaryType $control

    $missing = @($wpfMembers.Keys | Where-Object {
        -not $winMembers.ContainsKey($_) -and
        -not $optionsMembers.ContainsKey($_) -and
        $_ -notmatch $excludedRegex
    } | Sort-Object)

    if ($missing.Count -gt 0) {
        $total += $missing.Count
        $rows += [pscustomobject]@{
            Control = $control
            Missing = $missing.Count
            Members = ($missing -join ',')
        }
    }
}

$rows = $rows | Sort-Object Missing -Descending

if ($Json) {
    [pscustomobject]@{
        Total    = $total
        Controls = $rows.Count
        Rows     = $rows
    } | ConvertTo-Json -Depth 4
    exit 0
}

Write-Output ("MISSING_TOTAL={0} CONTROLS={1}" -f $total, $rows.Count)
if ($Detail) {
    $rows | ForEach-Object { "{0,-18} {1,3}  {2}" -f $_.Control, $_.Missing, $_.Members }
}
