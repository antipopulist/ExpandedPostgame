"""Package the current release, including every runtime asset beside the DLL."""
import json
import re
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

root = Path(__file__).resolve().parents[1]
release = root / 'thunderstore'
binary = root / 'src/ExpandedPostgame/bin/Release/net472'
manifest = json.loads((release/'manifest.json').read_text())
version = manifest['version_number']
assert re.fullmatch(r'\d+\.\d+\.\d+', version)
assert f'<Version>{version}</Version>' in (root/'src/ExpandedPostgame/ExpandedPostgame.csproj').read_text()
assert f'"Expanded Postgame", "{version}"' in (root/'src/ExpandedPostgame/Plugin.cs').read_text()
assert len(manifest['description']) <= 250
assert (binary/'Reman.ExpandedPostgame.dll').is_file()
for name in ['textures/manifest.tsv', 'outpost/citadel.mesh.gz', 'outpost/citadel-atlas.png', 'outpost/citadel-icon.png', 'outpost/asset-info.json']:
    assert (binary/'assets'/name).is_file(), f'Missing packaged asset: {name}'
output = root / 'dist' / f'Expanded_Postgame-{version}-thunderstore.zip'
output.parent.mkdir(exist_ok=True)
prefix = 'BepInEx/plugins/Reman-ExpandedPostgame/'
with ZipFile(output, 'w', ZIP_DEFLATED) as archive:
    for name in ['README.md', 'CHANGELOG.md', 'icon.png', 'manifest.json']:
        archive.write(release/name, name)
    archive.write(binary/'Reman.ExpandedPostgame.dll', prefix+'Reman.ExpandedPostgame.dll')
    for path in sorted((binary/'assets').rglob('*')):
        if path.is_file():
            relative = path.relative_to(binary)
            assert path.read_bytes() == (root/relative).read_bytes(), f'Stale build asset: {relative}'
            archive.write(path, prefix+relative.as_posix())
with ZipFile(output) as archive:
    assert archive.testzip() is None
    assert archive.read(prefix+'assets/outpost/citadel.mesh.gz') == (root/'assets/outpost/citadel.mesh.gz').read_bytes()
print(f'Validated {output} ({output.stat().st_size:,} bytes)')
