# Builds Docs~/Presentation_findepair.pptx through PowerPoint (COM). 5 slides, as the exam asks.
param([string]$Root = 'C:\Users\20260185\unity\gc26_findepair', [string]$Preview = '')
$ErrorActionPreference = 'Stop'

function RGB([string]$hex) { $r = [Convert]::ToInt32($hex.Substring(0,2),16); $g = [Convert]::ToInt32($hex.Substring(2,2),16); $b = [Convert]::ToInt32($hex.Substring(4,2),16); return $r + 256*$g + 65536*$b }
$BG = RGB '15101C'; $PANEL = RGB '221A2B'; $PINK = RGB 'FF2FB3'; $PINK2 = RGB 'FF7AD9'; $CYAN = RGB '2DE2E6'
$VIOLET = RGB '9B5CFF'; $ACID = RGB '39FF88'; $INK = RGB 'FCEBFF'; $MUTED = RGB 'C9B3D3'
$HEAD = 'Segoe UI Black'; $BODY = 'Segoe UI'

$art = "$Root\Assets\Microgames\gc26_findepair\Art"
$docs = "$Root\Assets\Microgames\gc26_findepair\Docs~"
$shots = "$docs\screenshots"
$out = "$docs\Presentation_findepair.pptx"

$pp = New-Object -ComObject PowerPoint.Application
$pres = $pp.Presentations.Add(0)
$pres.PageSetup.SlideWidth = 960; $pres.PageSetup.SlideHeight = 540

function New-Slide([int]$i) {
    $s = $pres.Slides.Add($i, 12)
    $s.FollowMasterBackground = 0
    $s.Background.Fill.Solid(); $s.Background.Fill.ForeColor.RGB = $BG
    return $s
}
function Add-Text($s, [string]$text, $l, $t, $w, $h, [int]$size, $color, [string]$font = $BODY, [bool]$bold = $false, [int]$align = 1) {
    $b = $s.Shapes.AddTextbox(1, $l, $t, $w, $h)
    $b.TextFrame.WordWrap = -1; $b.TextFrame.AutoSize = 0
    $b.TextFrame.MarginLeft = 0; $b.TextFrame.MarginRight = 0; $b.TextFrame.MarginTop = 0; $b.TextFrame.MarginBottom = 0
    $r = $b.TextFrame.TextRange; $r.Text = $text
    $r.Font.Name = $font; $r.Font.Size = $size; $r.Font.Color.RGB = $color; $r.Font.Bold = [int]$bold
    $r.ParagraphFormat.Alignment = $align
    return $b
}
function Add-Title($s, [string]$text, [string]$kicker) {
    Add-Text $s $kicker 48 34 860 20 14 $CYAN $BODY $true | Out-Null
    $t = Add-Text $s $text 48 56 860 60 36 $INK $HEAD
    $g = $t.TextFrame2.TextRange.Font.Glow; $g.Color.RGB = $PINK; $g.Radius = 10; $g.Transparency = 0.35
    return $t
}
function Add-Panel($s, $l, $t, $w, $h, $border) {
    $p = $s.Shapes.AddShape(5, $l, $t, $w, $h)
    $p.Adjustments.Item(1) = 0.12
    $p.Fill.ForeColor.RGB = $PANEL
    $p.Line.ForeColor.RGB = $border; $p.Line.Weight = 1.5
    return $p
}
function Add-Pic($s, [string]$file, $l, $t, $w, $h) {
    $p = $s.Shapes.AddPicture($file, 0, -1, $l, $t, $w, $h)
    return $p
}
function Add-Phone($s, [string]$file, $l, $t, $h, $border) {
    $w = $h * 1080 / 2340
    $frame = Add-Panel $s ($l - 4) ($t - 4) ($w + 8) ($h + 8) $border
    $frame.Adjustments.Item(1) = 0.06
    Add-Pic $s $file $l $t $w $h | Out-Null
    return $w
}
function Add-Badge($s, [string]$n, $l, $t, $color) {
    $c = $s.Shapes.AddShape(9, $l, $t, 34, 34)
    $c.Fill.ForeColor.RGB = $color; $c.Line.Visible = 0
    $r = $c.TextFrame.TextRange; $r.Text = $n; $r.Font.Name = $HEAD; $r.Font.Size = 16; $r.Font.Color.RGB = $BG
    $c.TextFrame.MarginLeft = 0; $c.TextFrame.MarginRight = 0
    $r.ParagraphFormat.Alignment = 2
}
function Add-Item($s, [string]$n, [string]$head, [string]$body, $l, $t, $w, $color) {
    Add-Badge $s $n $l $t $color
    Add-Text $s $head ($l + 48) ($t - 2) ($w - 48) 22 17 $INK $BODY $true | Out-Null
    Add-Text $s $body ($l + 48) ($t + 22) ($w - 48) 44 14 $MUTED | Out-Null
}
function Set-Notes($s, [string]$text) { $s.NotesPage.Shapes.Placeholders.Item(2).TextFrame.TextRange.Text = $text }

# ---------- 1. Why I chose this game ----------
$s = New-Slide 1
Add-Phone $s "$shots\final\02_menu.png" 700 40 460 $PINK | Out-Null
$t = Add-Text $s 'EMO PARTY' 48 70 600 70 54 $INK $HEAD
$g = $t.TextFrame2.TextRange.Font.Glow; $g.Color.RGB = $PINK; $g.Radius = 14; $g.Transparency = 0.3
Add-Text $s 'find the pair  -  memory game for Android' 50 140 600 24 18 $CYAN $BODY $true | Out-Null
Add-Text $s '1 - WHY I CHOSE THIS GAME' 48 34 600 20 14 $CYAN $BODY $true | Out-Null
Add-Item $s '1' 'Simple rules, a complete game' 'Everyone knows "find the pair", so I could finish every part: menu, settings, help, records.' 48 200 600 $PINK
Add-Item $s '2' 'Short sessions for the phone' 'One round takes 1-3 minutes and needs only one finger.' 48 280 600 $CYAN
Add-Item $s '3' 'A style I wanted to draw' '2000s emo culture: neon, fringes, MP3 players. A chance to make all the art myself.' 48 360 600 $VIOLET
Set-Notes $s 'Say in your own words why you picked a memory game and the emo theme.'

# ---------- 2. What I added of my own ----------
$s = New-Slide 2
Add-Title $s 'What I added of my own' '2 - MY CONTRIBUTION' | Out-Null
$cards = 'emo_cat','emo_bear','polaroid','mp3_player','energy_drink','bow_skull'
for ($i = 0; $i -lt 6; $i++) {
    $col = $i % 3; $row = [math]::Floor($i / 3)
    Add-Pic $s "$art\Cards\$($cards[$i]).png" (48 + $col * 112) (140 + $row * 142) 102 136 | Out-Null
}
Add-Text $s '7 original card pictures and 2 backgrounds, drawn by me' 48 432 330 40 13 $MUTED | Out-Null
Add-Item $s '1' 'Own illustrations' 'Emo kitty, emo bear, Polaroid, MP3 player, energy drink, bow skull, card back; brick wall and cork board.' 420 140 490 $PINK
Add-Item $s '2' 'Neon feedback' 'Flip animation, pink sparkle burst on a match, idle glint, confetti and stars on the win screen.' 420 220 490 $CYAN
Add-Item $s '3' 'Sound made in code' 'All sound effects and music are synthesized, no third-party audio.' 420 300 490 $VIOLET
Add-Item $s '4' 'Player-friendly details' '"Are you sure?" before leaving, pause, record of moves and time, debug menu.' 420 380 490 $ACID
Set-Notes $s 'Show the cards and tell what you drew and added yourself.'

# ---------- 3. The hardest part ----------
$s = New-Slide 3
Add-Title $s 'The hardest part' '3 - CHALLENGES' | Out-Null
$cw = 272; $gap = 24
$items = @(
    @('Prototype to Unity', 'Rebuilding the HTML prototype in Unity: every screen is created from C# code and must fit any phone screen.', $PINK),
    @('Timing of a round', 'A found pair waits 1 s and bursts, other cards can still be turned, pause must freeze all of it.', $CYAN),
    @('Exam limits', 'Game under 100 MB and textures up to 1024 px, while keeping the art sharp.', $VIOLET)
)
for ($i = 0; $i -lt 3; $i++) {
    $l = 48 + $i * ($cw + $gap)
    Add-Panel $s $l 150 $cw 300 $items[$i][2] | Out-Null
    Add-Badge $s ($i + 1) ($l + 24) 174 $items[$i][2]
    Add-Text $s $items[$i][0] ($l + 24) 226 ($cw - 48) 30 20 $INK $BODY $true | Out-Null
    Add-Text $s $items[$i][1] ($l + 24) 264 ($cw - 48) 150 15 $MUTED | Out-Null
}
Set-Notes $s 'Tell which problem was really the hardest for you and how you solved it.'

# ---------- 4. Screenshots ----------
$s = New-Slide 4
Add-Title $s 'Screenshots: prototype and final game' '4 - SCREENSHOTS' | Out-Null
$h = 330; $w = $h * 1080 / 2340; $gap = (864 - 4 * $w) / 3
$pics = @(
    @("$shots\prototype\01_prototype_menu.png", 'Prototype - menu', $MUTED),
    @("$shots\prototype\03_prototype_board_cards_up.png", 'Prototype - board', $MUTED),
    @("$shots\final\02_menu.png", 'Unity - menu', $PINK),
    @("$shots\final\09_board_pair_found.png", 'Unity - board', $PINK)
)
for ($i = 0; $i -lt 4; $i++) {
    $l = 48 + $i * ($w + $gap)
    Add-Phone $s $pics[$i][0] $l 140 $h $pics[$i][2] | Out-Null
    Add-Text $s $pics[$i][1] ($l - 20) 482 ($w + 40) 20 14 $INK $BODY $true 2 | Out-Null
}
Set-Notes $s 'Compare before and after: what changed from the browser prototype to the Unity game.'

# ---------- 5. What I would improve ----------
$s = New-Slide 5
Add-Title $s 'What I would improve next' '5 - NEXT STEPS' | Out-Null
Add-Item $s '1' 'More levels' 'A 4 x 4 board and a hard mode with a time limit.' 48 160 420 $PINK
Add-Item $s '2' 'New card sets' 'Themes from the backup list: flip phone, mixtape, checkered sneakers.' 48 250 420 $CYAN
Add-Item $s '3' 'Russian language' 'A language switch in the settings: English and Russian.' 500 160 420 $VIOLET
Add-Item $s '4' 'Online records' 'A leaderboard to compare results with friends.' 500 250 420 $ACID
$t = Add-Text $s 'Thank you!' 48 380 864 70 44 $INK $HEAD $false 2
$g = $t.TextFrame2.TextRange.Font.Glow; $g.Color.RGB = $PINK; $g.Radius = 14; $g.Transparency = 0.3
Set-Notes $s 'Name the improvement you care about most.'

if (Test-Path $out) { Remove-Item $out }
$pres.SaveAs($out, 24)
if ($Preview) {
    New-Item -ItemType Directory -Force $Preview | Out-Null
    for ($i = 1; $i -le $pres.Slides.Count; $i++) { $pres.Slides.Item($i).Export("$Preview\slide$i.png", 'PNG', 1280, 720) }
}
$pres.Close(); $pp.Quit()
"saved $out"

