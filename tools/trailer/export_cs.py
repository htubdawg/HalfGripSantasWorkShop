"""Pack the truck, rear assembly and neutral Yeti for the HalfGripTools source mod."""

import base64
from dataclasses import dataclass, field
import json
import math
from pathlib import Path
import struct
import textwrap
import zlib


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]


@dataclass
class Mesh:
    vertices: list = field(default_factory=list)
    groups: dict = field(default_factory=dict)

    def append(self, positions, normals, uvs, indices, material):
        offset = len(self.vertices)
        self.vertices.extend(zip(positions, normals, uvs, strict=True))
        self.groups.setdefault(material, []).extend(index + offset for index in indices)

    def encode(self):
        # The runtime consumes Unity coordinates directly. X is mirrored and winding is reversed,
        # as in HalfGripOpenWorld/OpenWorld/src/TruckMesh.cs at 008ce305da0c8991e85a5bee0bd0cc6b51bfc48e.
        data = bytearray(struct.pack('<H', len(self.vertices)))
        for (x, y, z), (nx, ny, nz), (u, v) in self.vertices:
            data += struct.pack('<8f', -x, y, z, -nx, ny, nz, u, v)
        data += struct.pack('<B', len(self.groups))
        for material, indices in self.groups.items():
            data += struct.pack('<BH', material, len(indices))
            for a, b, c in rows(indices, 3):
                data += struct.pack('<3H', a, c, b)
        raw = zlib.compress(bytes(data), level=9, wbits=-15)
        return base64.b64encode(raw).decode('ascii')


def rows(values, width):
    assert len(values) % width == 0
    return list(zip(*[iter(values)] * width))


def truck_meshes(truck):
    meshes = {}
    for name in ('tractor', 'trailer', 'wheel'):
        model = truck[name]
        pos = rows(model['pos'], 3)
        nrm = rows(model['nrm'], 3)
        uv = rows(model['uv'], 2)
        tris = rows(model['idx'], 3)
        if name == 'trailer':
            # The first six quads are the van shell. Remove its rear quad and meet the new frame
            # at its front lip. Leave the step and chassis at their original positions.
            rear, front = truck['trailer_len']
            shell = [index for face in tris[:12] for index in face]
            rear_face = {index for index in shell if nrm[index][2] == -1}
            assert len(rear_face) == 6 and all(math.isclose(pos[i][2], rear) for i in rear_face)
            tris = [tri for tri in tris if not all(i in rear_face for i in tri)]
            for i in shell:
                if i not in rear_face and math.isclose(pos[i][2], rear):
                    x, y, _ = pos[i]
                    j = next(j for j in shell if pos[j] == (x, y, front) and nrm[j] == nrm[i])
                    trim = 0.19 if nrm[i][1] > 0 else 0.20
                    fraction = trim / (front - rear)
                    pos[i] = (x, y, rear + trim)
                    uv[i] = tuple(a + (b - a) * fraction for a, b in zip(uv[i], uv[j]))
            keep = sorted(set(i for tri in tris for i in tri))
            remap = {old: new for new, old in enumerate(keep)}
            pos, nrm, uv = ([values[i] for i in keep] for values in (pos, nrm, uv))
            tris = [tuple(remap[i] for i in tri) for tri in tris]
        mesh = Mesh()
        mesh.append(pos, nrm, uv, [index for tri in tris for index in tri], 0)
        meshes[name] = mesh
    return meshes


class Glb:
    """Read the packed accessors exported by the two Blender model builders."""

    def __init__(self, path):
        raw = path.read_bytes()
        magic, version, length, json_size, kind = struct.unpack_from('<4sIII4s', raw)
        assert (magic, version, length, kind) == (b'glTF', 2, len(raw), b'JSON'), path
        bin_size, kind = struct.unpack_from('<I4s', raw, 20 + json_size)
        assert (kind, bin_size) == (b'BIN\x00', len(raw) - 28 - json_size), path
        self.doc = json.loads(raw[20:20 + json_size])
        self.binary = raw[28 + json_size:]
        self.nodes = {node['name']: node for node in self.doc['nodes']}

    def accessor(self, index):
        accessor = self.doc['accessors'][index]
        view = self.doc['bufferViews'][accessor['bufferView']]
        fmt = {5123: 'H', 5125: 'I', 5126: 'f'}[accessor['componentType']]
        width = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[accessor['type']]
        entry = struct.Struct('<' + fmt * width)
        assert 'sparse' not in accessor and view.get('byteStride', entry.size) == entry.size
        offset = view.get('byteOffset', 0) + accessor.get('byteOffset', 0)
        return list(entry.iter_unpack(self.binary[offset:offset + entry.size * accessor['count']]))

    def append_mesh(self, result, node, palette, bake_transform=False):
        for primitive in self.doc['meshes'][node['mesh']]['primitives']:
            assert primitive.get('mode', 4) == 4
            attr = primitive['attributes']
            positions = self.accessor(attr['POSITION'])
            normals = self.accessor(attr['NORMAL'])
            if bake_transform:
                positions, normals = apply_transform(node, positions, normals)
            if 'TEXCOORD_0' in attr:
                # glTF rows count down; the Unity texture UV origin is at the bottom.
                uv = [(u, 1 - v) for u, v in self.accessor(attr['TEXCOORD_0'])]
            else:
                uv = [(0, 0)] * len(positions)
            material = self.doc['materials'][primitive['material']]['pbrMetallicRoughness']
            if 'baseColorTexture' in material:
                material_id = 1
            else:
                color = tuple(srgb(channel) for channel in material['baseColorFactor'][:3])
                if color not in palette:
                    palette.append(color)
                material_id = 2 + palette.index(color)
            indices = [index for index, in self.accessor(primitive['indices'])]
            result.append(positions, normals, uv, indices, material_id)


def apply_transform(node, positions, normals):
    assert 'matrix' not in node
    x, y, z, w = node.get('rotation', (0, 0, 0, 1))
    rotate = (
        (1 - 2 * (y*y + z*z), 2 * (x*y - z*w), 2 * (x*z + y*w)),
        (2 * (x*y + z*w), 1 - 2 * (x*x + z*z), 2 * (y*z - x*w)),
        (2 * (x*z - y*w), 2 * (y*z + x*w), 1 - 2 * (x*x + y*y)),
    )
    scale = node.get('scale', (1, 1, 1))
    origin = node.get('translation', (0, 0, 0))

    def rotated(vector):
        return tuple(sum(a * b for a, b in zip(row, vector)) for row in rotate)

    pos = [tuple(a + b for a, b in zip(rotated([p * s for p, s in zip(v, scale)]), origin)) for v in positions]
    nrm = [rotated([n / s for n, s in zip(v, scale)]) for v in normals]
    return pos, [tuple(n / math.hypot(*v) for n in v) for v in nrm]


def srgb(value):
    return round(255 * (value * 12.92 if value < 0.0031308 else 1.055 * value ** (1 / 2.4) - 0.055))


def peek_position(position):
    """Lean the preview's head and shoulders toward the open leaf while keeping the feet planted."""
    x, y, z = position
    # The model faces aft when mounted, so its local -X points to the truck's left.
    t = min(1.0, max(0.0, (y - 0.85) / 1.30))
    weight = t * t * (3 - 2 * t)
    slope = 6 * t * (1 - t) / 1.30
    return (x - 0.40 * weight, y, z + 0.08 * weight), (-0.40 * slope, 0.08 * slope)


def peek_vertex(vertex):
    position, (nx, ny, nz), uv = vertex
    position, (dx, dz) = peek_position(position)
    # Transform the normals by the inverse transpose of the lean's local shear.
    normal = (nx, ny - nx * dx - nz * dz, nz)
    length = math.hypot(*normal)
    return position, tuple(component / length for component in normal), uv


def cs_float(value):
    return f'{value:.7g}f'


def cs_vector(pos):
    x, y, z = pos
    return 'new Vector3(' + ', '.join(map(cs_float, (-x, y, z))) + ')'


def generate():
    truck = json.loads((HERE / 'open-world-truck.json').read_text())
    meshes = {name.title(): mesh for name, mesh in truck_meshes(truck).items()}
    rear = Glb(HERE / 'TrailerRear.glb')
    palette = []
    objects = {'RearFrame': 'Rear frame', 'Blackout': 'Blackout liner', 'Platform': 'Standing platform',
               'LeftDoor': 'Left door', 'RightDoor': 'Right door'}
    for field_name, node_name in objects.items():
        mesh = meshes[field_name] = Mesh()
        rear.append_mesh(mesh, rear.nodes[node_name], palette)
    yeti = Glb(HERE.parent / 'yeti' / 'Yeti.glb')
    body = meshes['YetiPeek'] = Mesh()
    root = yeti.nodes['Yeti']
    assert not ({'translation', 'rotation', 'scale', 'matrix'} & root.keys())
    yeti.append_mesh(body, root, palette)
    for child in root['children']:
        node = yeti.doc['nodes'][child]
        assert 'children' not in node
        yeti.append_mesh(body, node, palette, bake_transform=True)
    body.vertices = [peek_vertex(vertex) for vertex in body.vertices]

    clip, = rear.doc['animations']
    angles = {}
    durations = set()
    for channel in clip['channels']:
        target = channel['target']
        assert target['path'] == 'rotation'
        sample = clip['samplers'][channel['sampler']]
        durations.add(rear.accessor(sample['input'])[-1][0])
        x, y, z, w = rear.accessor(sample['output'])[-1]
        assert abs(x) < 1e-6 and abs(z) < 1e-6
        # Mirroring X changes the sign of yaw.
        angles[rear.doc['nodes'][target['node']]['name']] = -math.degrees(2 * math.atan2(y, w))
    seconds, = durations

    print('// Generated by tools/trailer/export_cs.py. See tools/trailer/README.md for asset sources.')
    print('using UnityEngine;\n\nnamespace HalfGripSantasWorkshop\n{\n\tinternal static class BossModel\n\t{')
    print(f'\t\tinternal const float DoorSeconds = {cs_float(seconds)};')
    print(f'\t\tinternal const float LeftAngle = {cs_float(angles["Left door"])};')
    for side in ('Left', 'Right'):
        print(f'\t\tinternal static readonly Vector3 {side}Hinge = {cs_vector(rear.nodes[side + " door"]["translation"])};')
    stand = rear.nodes['Yeti stand']
    assert math.isclose(abs(stand['rotation'][1]), 1.0)
    print(f'\t\tinternal static readonly Vector3 YetiStand = {cs_vector(stand["translation"])};')
    print(f'\t\tinternal static readonly Vector3 Kingpin = {cs_vector((truck["kingpin"][0], 0, truck["kingpin"][2]))};')
    for name in ('tractor', 'trailer'):
        print(f'\t\tinternal static readonly Vector3[] {name.title()}Wheels = {{')
        for x, z, _ in truck[name + '_wheels']:
            print(f'\t\t\t{cs_vector((x, truck["tyre_r"], z))},')
        print('\t\t};')
    print('\t\tinternal static readonly Color32[] Palette = {')
    for r, g, b in palette:
        print(f'\t\t\tnew Color32({r}, {g}, {b}, 255),')
    print('\t\t};')
    for name, mesh in meshes.items():
        print(f'\n\t\tinternal const string {name} =')
        chunks = textwrap.wrap(mesh.encode(), 116)
        print(' +\n'.join(f'\t\t\t"{chunk}"' for chunk in chunks) + ';')
    print('\t}\n}')


if __name__ == '__main__':
    generate()
