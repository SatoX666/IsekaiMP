param(
    [string]$Workshop = 'E:\Steam\steamapps\workshop\content\294100',
    [string]$Tools = (Join-Path $PSScriptRoot '..\tools'),
    [string]$Package = (Join-Path $PSScriptRoot '..')
)
$ErrorActionPreference = 'Stop'
$Tools = (Resolve-Path $Tools).Path
$fx = Join-Path $Tools 'microsoft.netframework.referenceassemblies.net48\build\.NETFramework\v4.8'
$rw = Join-Path $Tools 'rimref\ref\net472'
$csc = Join-Path $Tools 'microsoft.net.compilers.toolset\tasks\netcore\bincore\csc.dll'
$mp = Join-Path $Workshop '2606448745\1.6\Assemblies\0MultiplayerAPI.dll'
$harmony = Join-Path $Workshop '2009463077\1.6\Assemblies\0Harmony.dll'
$common = @("$fx\mscorlib.dll", "$fx\System.dll", "$fx\System.Core.dll", "$fx\System.Xml.dll", "$rw\Assembly-CSharp.dll",
    "$Tools\unity\lib\net45\UnityEngine.CoreModule.dll",
    "$Tools\unity\lib\net45\UnityEngine.IMGUIModule.dll", $mp, $harmony)
$modules = @(
    @{Name='Leveling'; Dll='IsekaiLeveling.dll'; Id='3657580708'},
    @{Name='Mana'; Dll='AManaOdyssey.dll'; Id='3846855664'},
    @{Name='Guild'; Dll='GuildFactionAddon.dll'; Id='3718568958'; Extra=@('3657580708\Assemblies\IsekaiLeveling.dll')},
    @{Name='Dungeons'; Dll='IsekaiDungeons.dll'; Id='3813394602'; Extra=@('3657580708\Assemblies\IsekaiLeveling.dll')},
    @{Name='Creatures'; Dll='IsekaiCreatures.dll'; Id='3757560461'; Extra=@('3657580708\Assemblies\IsekaiLeveling.dll')}
)
foreach ($module in $modules) {
    $dir = Join-Path $Package ("Compat\" + $module.Name + '\Assemblies')
    New-Item -ItemType Directory -Force $dir | Out-Null
    $out = Join-Path $dir ("IsekaiMP." + $module.Name + '.dll')
    $ref = Join-Path $Workshop ($module.Id + '\Assemblies\' + $module.Dll)
    $refs = @($common) + @($ref)
    if ($module.Extra) { $refs += @($module.Extra | ForEach-Object { Join-Path $Workshop $_ }) }
    $rsp = Join-Path $PSScriptRoot ($module.Name + '.rsp')
    $lines = @('/nostdlib+', '/target:library', '/optimize+', '/langversion:latest', "/out:`"$out`"")
    $lines += @($refs | ForEach-Object { "/reference:`"$_`"" })
    $lines += "`"$(Join-Path $PSScriptRoot ($module.Name + '.cs'))`""
    [IO.File]::WriteAllLines($rsp, $lines)
    & dotnet $csc /noconfig "@$rsp"
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $($module.Name)" }
}
