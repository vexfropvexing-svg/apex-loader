# Makes the Choo-Choo Charles menu out of the one for Poppy Playtime, which already works on any Unreal game with a normal player.
# What only fits Poppy (its characters, tapes, hands and jokes) is taken out. Every change has to find its place, else the build stops.
$ErrorActionPreference='Stop'; $top=Split-Path (Split-Path $PSScriptRoot); $from="$top\Apex Loader\Packages\poppy\mods\ApexPoppyPlaytime\mod"; $pack="$top\Apex Loader\Packages\charles\mods"; $to="$pack\ApexChooChooCharles\mod"
& robocopy $from $to /MIR /XF 'catalog_*.lua' README.txt /NJH /NJS /NDL /NFL /NP | Out-Null; $global:LASTEXITCODE=0
$enc=New-Object Text.UTF8Encoding $false
function Edit-Lua($file,$pairs){ $p="$to\Scripts\$file"; $t=[IO.File]::ReadAllText($p).Replace("`r`n","`n")
  foreach($x in $pairs){ $r=New-Object Text.RegularExpressions.Regex $x[0],'Singleline'; if(-not $r.IsMatch($t)){ throw "$file has changed, not found: $($x[0])" }; $new=$x[1]; $t=$r.Replace($t,[Text.RegularExpressions.MatchEvaluator]{ param($m) $new },1) }
  $t=[regex]::Replace($t,'(?<=\b[Tt]his |\b[Tt]he |\b[Ee]ach )chapter\b','game'); [IO.File]::WriteAllText($p,$t,$enc) }
Edit-Lua 'main.lua' @(
 @('-- APEX for Poppy Playtime \(','-- APEX for Choo-Choo Charles, made from the Poppy Playtime menu ('),
 @('local MOD_DIR = "Mods/ApexPoppyPlaytime/"','local MOD_DIR = "Mods/ApexChooChooCharles/"'), @('ue4ss/Mods/ApexPoppyPlaytime/enabled\.txt','ue4ss/Mods/ApexChooChooCharles/enabled.txt'), @('MOD_DIR = "ue4ss/Mods/ApexPoppyPlaytime/"','MOD_DIR = "ue4ss/Mods/ApexChooChooCharles/"'),
 @('\nlocal SECRETS = \{\n.*?\n\}\n',"`nlocal SECRETS = { ch1 = {}, ch2 = {}, ch3 = {}, ch4 = {}, ch5 = {} }`nlocal HIDDEN = { [8] = true, [11] = true } -- the pages for Poppy's characters`n"),
 @('\nlocal SPAWNS = \{\n.*?\n\}\n',"`nlocal SPAWNS = { ch3 = {}, ch4 = {}, ch5 = {} }`n"),
 @('\n[^\n]*toggle = "fastHands"[^\n]*',''), @('\n[^\n]*option = "handSpeed"[^\n]*',''), @('\n[^\n]*toggle = "longHands"[^\n]*',''),
 @('A = \{ S = S,','A = { HIDDEN = HIDDEN, S = S,'),
 @('\n[^\n]*name = "Find more Prototype files".*?here\." \}\)',''),
 @('run = function\(\) S\.clearSpawned = true end \}\)\nend',"run = function() S.clearSpawned = true end })`n    for i = #MODULES, 1, -1 do if HIDDEN[MODULES[i].tab] then table.remove(MODULES, i) end end`nend"))
Edit-Lua 'apex_ui.lua' @(
 @('local n = #TABS\n    for i, name in ipairs\(TABS\) do\n        local a = -math\.pi / 2 \+ \(i - 1\) \* 2 \* math\.pi / n',"local n, at = 0, 0`n    for i = 1, #TABS do if not A.HIDDEN[i] then n = n + 1 end end`n    for i, name in ipairs(TABS) do if not A.HIDDEN[i] then`n        at = at + 1`n        local a = -math.pi / 2 + (at - 1) * 2 * math.pi / n"),
 @('UI\.orbs\[i\] = o\n    end',"UI.orbs[#UI.orbs + 1] = o`n    end end"),
 @('for i, o in ipairs\(UI\.orbs\) do','for _, o in ipairs(UI.orbs) do local i = o.i'),
 @('for i = 0, #TABS do\n','for i = 0, #TABS do if not A.HIDDEN[i] then'+"`n"), @('UI\.dock\[#UI\.dock \+ 1\] = d\n    end',"UI.dock[#UI.dock + 1] = d`n    end end"),
 @('Real leftovers from this chapter''s own files','What the makers left in the game''s own files'))
Edit-Lua 'apex_extras.lua' @(
 @('"Huggy would share his blanket with you\."','"The train is scared of you."'), @('"You are braver than every guard in Safe Haven\.", "Poppy says you have pretty eyes\."','"You are braver than the whole island."'), @('"You make this factory look good\."','"You make this train look good."'), @('"The Smiling Critters picked you as number nine\."','"Best driver on the rails."'),
 @('local BALL = \{.*?\}','local BALL = { "Yes. But do not look behind you.", "Charles says no.", "Ask again at the next stop.", "Absolutely not. Drive.", "Only with full speed.", "Outlook: fuzzy.", "Definitely." }'),
 @('\n    \{ "huggy",.*?(?=\n    \{ "apex")',''), @('\n    \{ "argon",[^\n]*',''))
Edit-Lua 'apex_setups.lua' @()
Edit-Lua 'apex_console.lua' @()
[IO.File]::WriteAllText("$to\README.txt","APEX for Choo-Choo Charles, made by Apex Studios`r`n`r`nNOT TESTED IN THE GAME YET. Back up your save first. Some things may do nothing here.`r`n`r`nRight Shift opens and closes the menu. Change it in Settings if you like.`r`nNothing else has a key. Click the round + next to anything, then press the key you want.`r`nMove, Camera, World, Cheats, Monsters and Fun work on whatever character you play. Editor > Project > In this level lists what the game has loaded.`r`nIf something goes wrong, look for lines with [Apex] in ue4ss\UE4SS.log.`r`n",$enc)
[IO.File]::WriteAllText("$pack\ApexChooChooCharles.txt","Apex Choo-Choo Charles`r`nNew, not tested in the game yet. Flying, speed, god mode, freeze the train. Press Right Shift in the game.`r`n",$enc)
"built $((Get-ChildItem $to -Recurse -File).Count) files"