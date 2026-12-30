# Runs the mod against the stand-in. Pictures of the menu land next to this file
Add-Type -TypeDefinition ([IO.File]::ReadAllText("$PSScriptRoot\Lua.cs")) -ReferencedAssemblies System.Drawing
[Lua]::Run([IO.File]::ReadAllText("$PSScriptRoot\mock.lua"),[IO.File]::ReadAllText("$(Split-Path $PSScriptRoot)\Source\lua\autorun\apex.lua"),$PSScriptRoot)