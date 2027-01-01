$data='F:/Program Files/Unity/Editor/6000.7.1f1/Editor/Data'
$refs=Get-ChildItem "$data/NetStandard/ref/2.1.0/netstandard.dll","$data/Managed/UnityEngine/UnityEngine*.dll","$data/Managed/UnityEngine/UnityEditor*.dll" | ForEach-Object { '/r:'+$_.FullName }
$files=Get-ChildItem client/Assets/Pixelive/*.cs | Where-Object Name -Match 'Appearance|TailorComposer|TailorLayers|TailorHat|RoleVisual|Protocol|ArtCatalog|TownAtlas|TownActor|TownStride|PlazaConfig'
$files.Name
'PixeliveTownWalkCheck.cs'
'PixeliveAtlasCheck.cs'
dotnet 'C:/Program Files/dotnet/sdk/11.0.101/Roslyn/bincore/csc.dll' /define:UNITY_EDITOR /target:library /out:$env:TEMP/PixeliveTownCheck.dll $refs client/Assets/Pixelive/Editor/PixeliveTownWalkCheck.cs client/Assets/Pixelive/Editor/PixeliveAtlasCheck.cs $files.FullName
"exit=$LASTEXITCODE"
exit $LASTEXITCODE
