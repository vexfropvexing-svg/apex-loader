Add-Type -TypeDefinition ([IO.File]::ReadAllText("$PSScriptRoot\Lua.cs")) -ReferencedAssemblies System.Drawing
$src=[IO.File]::ReadAllText("$(Split-Path $PSScriptRoot)\Source\main.lua") -replace '^#version 2',''
[Lua]::Run([IO.File]::ReadAllText("$PSScriptRoot\mock.lua"),$src,$PSScriptRoot)
