[CmdletBinding()]
param(
    [string]$OutputDirectory = ''
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $repositoryRoot 'web\public\icons'
}

New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null

$background = [System.Drawing.ColorTranslator]::FromHtml('#15803D')
$pale = [System.Drawing.ColorTranslator]::FromHtml('#DCFCE7')
$mint = [System.Drawing.ColorTranslator]::FromHtml('#86EFAC')
$glass = [System.Drawing.ColorTranslator]::FromHtml('#D1FAE5')
$white = [System.Drawing.Color]::White

function New-SolidBrush([System.Drawing.Color]$color) {
    return New-Object System.Drawing.SolidBrush($color)
}

function Draw-Sparkle($graphics, [float]$cx, [float]$cy, [float]$outer, [float]$inner, [System.Drawing.Color]$color) {
    $points = [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF($cx, ($cy - $outer))),
        (New-Object System.Drawing.PointF(($cx + $inner), ($cy - $inner))),
        (New-Object System.Drawing.PointF(($cx + $outer), $cy)),
        (New-Object System.Drawing.PointF(($cx + $inner), ($cy + $inner))),
        (New-Object System.Drawing.PointF($cx, ($cy + $outer))),
        (New-Object System.Drawing.PointF(($cx - $inner), ($cy + $inner))),
        (New-Object System.Drawing.PointF(($cx - $outer), $cy)),
        (New-Object System.Drawing.PointF(($cx - $inner), ($cy - $inner)))
    )
    $brush = New-SolidBrush $color
    try {
        $graphics.FillPolygon($brush, $points)
    }
    finally {
        $brush.Dispose()
    }
}

function Draw-House($graphics) {
    $whiteBrush = New-SolidBrush $white
    $backgroundBrush = New-SolidBrush $background
    $glassBrush = New-SolidBrush $glass
    $windowPen = New-Object System.Drawing.Pen($background, [float]5.6)
    $windowPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $shinePen = New-Object System.Drawing.Pen($white, [float]5.6)
    $shinePen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $shinePen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $thinShinePen = New-Object System.Drawing.Pen($white, [float]2.8)
    $thinShinePen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $thinShinePen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

    try {
        # Roof and body, scaled to 80% of the 512px design space.
        $roof = [System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF(256, 153.6)),
            (New-Object System.Drawing.PointF(374.4, 248)),
            (New-Object System.Drawing.PointF(137.6, 248))
        )
        $graphics.FillPolygon($whiteBrush, $roof)
        $graphics.FillRectangle($whiteBrush, [float]179.2, [float]240, [float]153.6, [float]124.8)

        # Door opening with a white handle.
        $graphics.FillRectangle($backgroundBrush, [float]235.2, [float]297.6, [float]41.6, [float]67.2)
        $graphics.FillEllipse($whiteBrush, [float]264.4, [float]326.8, [float]8.8, [float]8.8)

        # Window: larger, higher, with a light glass pane and solar reflection.
        $windowX = [float]220.8
        $windowY = [float]217.6
        $windowWidth = [float]70.4
        $windowHeight = [float]54.4
        $graphics.FillRectangle($glassBrush, $windowX, $windowY, $windowWidth, $windowHeight)

        $state = $graphics.Save()
        try {
            $innerRect = New-Object System.Drawing.RectangleF(
                [float]($windowX + 2), [float]($windowY + 2),
                [float]($windowWidth - 4), [float]($windowHeight - 4)
            )
            $graphics.SetClip($innerRect)
            $graphics.DrawLine(
                $shinePen,
                [float]($windowX + $windowWidth * 0.18), [float]($windowY + $windowHeight + 6),
                [float]($windowX + $windowWidth * 0.72), [float]($windowY - 6)
            )
            $graphics.DrawLine(
                $thinShinePen,
                [float]($windowX + $windowWidth * 0.52), [float]($windowY + $windowHeight + 6),
                [float]($windowX + $windowWidth * 0.98), [float]($windowY - 6)
            )
        }
        finally {
            $graphics.Restore($state)
        }

        $graphics.DrawRectangle($windowPen, $windowX, $windowY, $windowWidth, $windowHeight)
    }
    finally {
        $whiteBrush.Dispose()
        $backgroundBrush.Dispose()
        $glassBrush.Dispose()
        $windowPen.Dispose()
        $shinePen.Dispose()
        $thinShinePen.Dispose()
    }
}

function New-HomeManagerIcon {
    param(
        [int]$Size,
        [string]$Path
    )

    $bitmap = New-Object System.Drawing.Bitmap($Size, $Size)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

    try {
        $scale = $Size / 512.0
        $graphics.ScaleTransform($scale, $scale)
        $graphics.Clear($background)

        # Three sparkles in the top-left corner.
        Draw-Sparkle $graphics 128 132 30 7.5 $pale
        Draw-Sparkle $graphics 178 112 18 5 $pale
        Draw-Sparkle $graphics 116 186 13 3.6 $mint

        Draw-House $graphics

        $bitmap.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}

New-HomeManagerIcon -Size 192 -Path (Join-Path $OutputDirectory 'icon-192.png')
New-HomeManagerIcon -Size 512 -Path (Join-Path $OutputDirectory 'icon-512.png')
New-HomeManagerIcon -Size 512 -Path (Join-Path $OutputDirectory 'icon-maskable-512.png')
New-HomeManagerIcon -Size 180 -Path (Join-Path $OutputDirectory 'apple-touch-icon.png')

Write-Host "PWA icons written to $OutputDirectory"
