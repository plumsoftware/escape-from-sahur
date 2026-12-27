# Run from the project root with the five original GLBs in one directory.
param([string]$InputDirectory=(Join-Path $HOME 'Downloads'),[switch]$MaterialsOnly,[switch]$Courtyard,[switch]$Brick,[switch]$Table,[switch]$Wardrobe,[switch]$Hall,[switch]$Kitchen,[switch]$Yard,[switch]$Night)
$ErrorActionPreference='Stop'
$stage=Join-Path ([IO.Path]::GetTempPath()) ("Swamp-"+[guid]::NewGuid().ToString("N"))
$options=@()
if($Courtyard){$options+='--courtyard'}
if($Brick){$options+='--brick'}
if($Table){$options+='--table'}
if($Wardrobe){$options+='--wardrobe'}
if($Hall){$options+='--hall'}
if($Kitchen){$options+='--kitchen'}
if($Yard){$options+='--yard'}
if($Night){$options+='--night'}
if($MaterialsOnly){$options+='--materials-only'}
node Tools/PackSwamp.cjs $InputDirectory $stage @options
if($LASTEXITCODE){throw 'Could not extract Swamp models'}
Add-Type -AssemblyName System.Drawing
Get-ChildItem $stage -Filter '*_Mask.png' | ForEach-Object {
    $source=[Drawing.Bitmap]::new($_.FullName)
    $rect=[Drawing.Rectangle]::new(0,0,$source.Width,$source.Height)
    $format=[Drawing.Imaging.PixelFormat]::Format32bppArgb
    $bitmap=[Drawing.Bitmap]::new($source.Width,$source.Height,$format)
    try {
        $raw=$_.FullName+'.bgra'
        $inputData=$source.LockBits($rect,'ReadOnly',$format)
        $pixels=[byte[]]::new($inputData.Stride*$source.Height)
        [Runtime.InteropServices.Marshal]::Copy($inputData.Scan0,$pixels,0,$pixels.Length)
        $source.UnlockBits($inputData)
        [IO.File]::WriteAllBytes($raw,$pixels)
        $factor=Get-Content (Join-Path $stage ($_.BaseName.Replace('_Mask','.factor')))
        node Tools/SwampMask.cjs $raw $factor
        if($LASTEXITCODE){throw 'Could not convert material channels'}
        $pixels=[IO.File]::ReadAllBytes($raw)
        $dest=$bitmap.LockBits($rect,'WriteOnly',$format)
        [Runtime.InteropServices.Marshal]::Copy($pixels,0,$dest.Scan0,$pixels.Length)
        $bitmap.UnlockBits($dest)
        $bitmap.Save("$pwd/Assets/EscapeFromSahur/SwampTextures/$($_.Name)",[Drawing.Imaging.ImageFormat]::Png)
    } finally { $bitmap.Dispose();$source.Dispose() }
}
node Tools/OptimizeSwamp.cjs
if($LASTEXITCODE){throw 'Could not apply Android texture settings'}
