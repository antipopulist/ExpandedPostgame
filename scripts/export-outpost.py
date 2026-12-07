"""Blender: --background --python scripts/export-outpost.py -- path/to/Citadel_Outpost.blend.

Exports the editable collection to the small, versioned runtime mesh format.
The runtime loader supplies the native building shader and animated hearth fire.
"""
import bpy
import gzip
import json
import struct
import sys
from pathlib import Path

source = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
destination = Path(__file__).resolve().parents[1] / 'assets' / 'outpost'
destination.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(source))
collection = bpy.data.collections['CITADEL OUTPOST | Game asset']
objects = [o for o in collection.all_objects if o.type == 'MESH']
ground = min((o.matrix_world @ v.co).z for o in objects for v in o.data.vertices)
vertices, indices, lookup = [], [], {}
removed_triangles = 0
for obj in sorted(objects, key=lambda o: o.name):
    mesh = obj.data
    mesh.calc_loop_triangles()
    if obj.name.startswith('Rites | carved teal flame'):
        removed_triangles += len(mesh.loop_triangles)
        obj.hide_render = True
        continue
    normal_matrix = obj.matrix_world.to_3x3().inverted().transposed()
    uv = mesh.uv_layers.active.data
    for triangle in mesh.loop_triangles:
        triangle_indices = []
        for loop_index in triangle.loops:
            loop = mesh.loops[loop_index]
            point = obj.matrix_world @ mesh.vertices[loop.vertex_index].co
            normal = (normal_matrix @ mesh.corner_normals[loop_index].vector).normalized()
            texcoord = uv[loop_index].uv
            # Blender Z-up to Unity Y-up; flip winding for the reflected basis.
            vertex = (point.x, point.z-ground, point.y, normal.x, normal.z, normal.y, texcoord.x, texcoord.y)
            key = struct.pack('<8f', *vertex)
            if key not in lookup:
                lookup[key] = len(vertices)
                vertices.append(vertex)
            triangle_indices.append(lookup[key])
        if obj.matrix_world.determinant() < 0:
            indices.extend(triangle_indices)
        else:
            indices.extend(reversed(triangle_indices))
with gzip.GzipFile(str(destination / 'citadel.mesh.gz'), 'wb', mtime=0) as stream:
    stream.write(struct.pack('<4sII', b'EPM1', len(vertices), len(indices)))
    for vertex in vertices:
        stream.write(struct.pack('<8f', *vertex))
    stream.write(struct.pack(f'<{len(indices)}I', *indices))
atlas = bpy.data.images.get('Citadel_Outpost_Atlas.png')
assert atlas is not None
atlas.save(filepath=str(destination / 'citadel-atlas.png'))
report = dict(format='EPM1', triangles=len(indices)//3, vertices=len(vertices),
              removed_static_flame_triangles=removed_triangles,
              materials=1, atlas_size=list(atlas.size),
              bounds_min=[min(v[i] for v in vertices) for i in range(3)],
              bounds_max=[max(v[i] for v in vertices) for i in range(3)],
              brazier_anchor=[1.12, .81-ground, -1.32],
              source=source.name)
assert 15000 <= report['triangles'] <= 20000
(destination / 'asset-info.json').write_text(json.dumps(report, indent=2)+'\n')
# Match vanilla building icons: right-facing isometric view and an opaque mossy ground.
from mathutils import Vector
scene = bpy.context.scene
camera = scene.camera
camera.location = Vector((0, 0, 2.65)) + Vector((-9, -12, 10))
camera.rotation_euler = (Vector((0, 0, 2.65))-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.ortho_scale = 7.1
# Icon-specific overcast lighting: directional key, restrained fill and a clear cast shadow.
scene.world.node_tree.nodes['Background'].inputs[1].default_value = .18
scene.view_settings.exposure = -.1
for light in [o for o in bpy.data.objects if o.type == 'LIGHT']:
    if light.name == 'Warm key':
        light.location = (-6, -8, 10)
        light.rotation_euler = (Vector((0,0,2))-light.location).to_track_quat('-Z','Y').to_euler()
        light.data.energy = 1750
        light.data.size = 1.25
        light.data.color = (.83, .88, 1.0)
    elif light.name == 'Cool fill':
        light.data.energy = 160
    elif light.name == 'Roof rim':
        light.data.energy = 150
    elif light.name == 'Rite shimmer':
        light.data.energy = 0

for obj in bpy.data.objects:
    if obj.name.startswith('Studio ground'):
        obj.hide_render = False
        material = obj.data.materials[0]
        nodes = material.node_tree.nodes
        links = material.node_tree.links
        shader = nodes.get('Principled BSDF')
        tex = nodes.new('ShaderNodeTexNoise'); tex.inputs['Scale'].default_value=2.7
        tex.inputs['Detail'].default_value=3
        coord = nodes.new('ShaderNodeTexCoord')
        links.new(coord.outputs['Object'], tex.inputs['Vector'])
        ramp = nodes.new('ShaderNodeValToRGB')
        ramp.color_ramp.elements[0].position=.23
        ramp.color_ramp.elements[0].color=(.008,.012,.009,1)
        ramp.color_ramp.elements[1].position=.78
        ramp.color_ramp.elements[1].color=(.040,.052,.031,1)
        links.new(tex.outputs['Fac'],ramp.inputs[0]);links.new(ramp.outputs[0],shader.inputs['Base Color'])
scene.render.resolution_x = scene.render.resolution_y = 512
scene.render.resolution_percentage = 100
scene.render.film_transparent = False
scene.render.image_settings.color_mode = 'RGBA'
scene.cycles.samples = 64
scene.render.filepath = str(destination / 'citadel-icon.png')
bpy.ops.render.render(write_still=True)
print('OUTPOST_RUNTIME_EXPORT', json.dumps(report))
