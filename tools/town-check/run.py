"""Offline CPU test. Requires Pillow and .NET 11. Does not start Unity."""
from pathlib import Path
from tempfile import TemporaryDirectory
import subprocess
import shutil
import struct
from PIL import Image

here = Path(__file__).resolve().parent
src = here.parents[1] / 'client/Assets/Pixelive'
with TemporaryDirectory() as tmp:
    root = Path(tmp)
    (root/'Check.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
        '<OutputType>Exe</OutputType><TargetFramework>net11.0</TargetFramework>'
        '</PropertyGroup></Project>')
    shutil.copy(here/'Shim.cs', root)
    for name in ['TailorComposer', 'TailorHatHair', 'TailorHatMasks', 'TailorLayers', 'TownStride', 'TownActor', 'Editor/PixeliveTownWalkCheck']:
        shutil.copy(src/((name if '/' in name else 'Pixelive'+name)+'.cs'), root)
    for name, end in [('Appearance','public static class PixeliveTailorSave'),
                      ('RoleVisual','public interface IPixeliveRoleVisualProvider')]:
        code = (src/('Pixelive'+name+'.cs')).read_text(encoding='utf-8-sig')
        part = code[:code.index(end)]
        if name == 'RoleVisual':
            part += code[code.index('public sealed class PixeliveSpriteAnimator'):code.rindex('}')]
        (root/(name+'.cs')).write_text(part+'}', encoding='utf-8')
    plaza = (src/'PixelivePlazaConfig.cs').read_text(encoding='utf-8-sig')
    fields = [line for line in plaza.splitlines() if 'public Vector2 Projection' in line]
    methods = plaza[plaza.index('public Vector3 Project(float'):plaza.index('public PixeliveLandmarkConfig FindLandmark')]
    (root/'Projection.cs').write_text('using UnityEngine; namespace Pixelive { public class PixelivePlazaConfig {\n'
        +'\n'.join(fields)+'\n'+methods+'}}')
    resources = src/'Resources'
    for file in (resources/'Tailor').rglob('*.png'):
        target = root/file.relative_to(resources).with_suffix('.rgba')
        target.parent.mkdir(exist_ok=True, parents=True)
        with Image.open(file) as image:
            target.write_bytes(struct.pack('<ii', *image.size)
                + image.convert('RGBA').transpose(Image.Transpose.FLIP_TOP_BOTTOM).tobytes())
    subprocess.run(['dotnet','run','-c','Release'], cwd=root, check=True)
