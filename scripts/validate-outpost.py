"""Audit the actual shipped mesh, atlas and icon, independently of Blender."""
import gzip
import json
import math
import struct
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parents[1]
folder = root / 'assets/outpost'
report = json.loads((folder / 'asset-info.json').read_text())
data = gzip.decompress((folder / 'citadel.mesh.gz').read_bytes())
magic, count, index_count = struct.unpack_from('<4sII', data)
assert magic == b'EPM1' and 3 <= count <= 200000
assert index_count % 3 == 0 and 15000 <= index_count//3 <= 20000
assert len(data) == 12 + count * 32 + index_count * 4
vertices = list(struct.iter_unpack('<8f', data[12:12+count*32]))
indices = struct.unpack_from(f'<{index_count}I', data, 12+count*32)
assert all(0 <= index < count for index in indices)
assert all(math.isfinite(x) for vertex in vertices for x in vertex)
assert all(abs(sum(n*n for n in v[3:6])-1) < .001 for v in vertices)
assert all(-.0001 <= x <= 1.0001 for v in vertices for x in v[6:8])
for offset in range(0, index_count, 3):
    a, b, c = (vertices[i] for i in indices[offset:offset+3])
    u = [b[i]-a[i] for i in range(3)]
    v = [c[i]-a[i] for i in range(3)]
    cross = [u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0]]
    normal = [(a[i+3]+b[i+3]+c[i+3])/3 for i in range(3)]
    assert sum(cross[i]*normal[i] for i in range(3)) >= -1e-7, 'Inverted winding'
minimum = [min(v[i] for v in vertices) for i in range(3)]
maximum = [max(v[i] for v in vertices) for i in range(3)]
assert all(abs(a-b) < 1e-5 for a,b in zip(minimum, report['bounds_min']))
assert all(abs(a-b) < 1e-5 for a,b in zip(maximum, report['bounds_max']))
assert abs(minimum[1]) < 1e-5
assert report['triangles'] == index_count//3 == 18120
assert report['vertices'] == count
assert report['removed_static_flame_triangles'] == 90
with Image.open(folder / 'citadel-atlas.png') as atlas:
    assert atlas.size == (2048, 2048)
    atlas.verify()
with Image.open(folder / 'citadel-icon.png') as icon:
    assert icon.size == (512, 512) and icon.mode == 'RGBA'
    assert icon.getchannel('A').getextrema() == (255, 255)
    assert icon.getbbox() is not None
print(f'PASS: Outpost {index_count//3:,} triangles, {count:,} vertices, winding, normals, UVs, bounds, atlas and opaque grounded icon.')
