"""Pack the truck, rear assembly and animated Yeti for the HalfGripTools source mod."""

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
    skin: list = field(default_factory=list)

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
        assert not self.skin or len(self.skin) == len(self.vertices)
        for joints, weights in self.skin:
            data += struct.pack('<4B4f', *joints, *weights)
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
        fmt = {5121: 'B', 5123: 'H', 5125: 'I', 5126: 'f'}[accessor['componentType']]
        width = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[accessor['type']]
        entry = struct.Struct('<' + fmt * width)
        assert 'sparse' not in accessor and view.get('byteStride', entry.size) == entry.size
        offset = view.get('byteOffset', 0) + accessor.get('byteOffset', 0)
        return list(entry.iter_unpack(self.binary[offset:offset + entry.size * accessor['count']]))

    def append_mesh(self, result, node, palette):
        for primitive in self.doc['meshes'][node['mesh']]['primitives']:
            assert primitive.get('mode', 4) == 4
            attr = primitive['attributes']
            positions = self.accessor(attr['POSITION'])
            normals = self.accessor(attr['NORMAL'])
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
            if 'skin' in node:
                result.skin.extend(zip(self.accessor(attr['JOINTS_0']), self.accessor(attr['WEIGHTS_0']), strict=True))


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


def cs_float(value):
    return f'{value:.7g}f'


def cs_vector(pos):
    x, y, z = pos
    return 'new Vector3(' + ', '.join(map(cs_float, (-x, y, z))) + ')'


def unity_rotation(rotation):
    x, y, z, w = rotation
    return (x, -y, -z, w)


def emit_rig(yeti):
    skin, = yeti.doc['skins']
    nodes = yeti.doc['nodes']
    joints = skin['joints']
    parent = {child: i for i in joints for child in nodes[i].get('children', [])}
    print('		internal static readonly (string Name, int Parent, Vector3 Position, Quaternion Rotation)[] Bones = {')
    for i, index in enumerate(joints):
        node = nodes[index]
        p = joints.index(parent[index]) if index in parent else -1
        assert p < i and all(abs(s - 1) < 1e-5 for s in node.get('scale', (1, 1, 1)))
        position = cs_vector(node.get('translation', (0, 0, 0)))
        q = unity_rotation(node.get('rotation', (0, 0, 0, 1)))
        print(f'			("{node["name"]}", {p}, {position}, new Quaternion({", ".join(map(cs_float, q))})),')
    print('		};')
    for name in ('Head', 'Chest', 'Hand.R'):
        joint = joints.index(nodes.index(yeti.nodes[name]))
        print(f'		internal const int {name.replace(".R", "")} = {joint};')
    for name, field in (('Overhand throw', 'Overhand'), ('Underhand roll', 'Underhand'),
                        ('Ammo rollout', 'AmmoRoll'), ('Explosive lift', 'Explosive'),
                        ('Sap toss', 'Sap'), ('Chest beat', 'Snow'), ('Ice pound', 'Ice'),
                        ('Present grab', 'PresentGrab'), ('Carry run', 'CarryRun')):
        clip, = (clip for clip in yeti.doc['animations'] if clip['name'] == name)
        rotations = {}
        frames = None
        for channel in clip['channels']:
            target = channel['target']
            sample = clip['samplers'][channel['sampler']]
            values = yeti.accessor(sample['output'])
            if target['path'] != 'rotation':
                assert all(abs(a - b) < 1e-6 for value in values for a, b in zip(value, values[0]))
                continue
            times = yeti.accessor(sample['input'])
            if len(values) > 2:
                assert sample['interpolation'] == 'LINEAR'
                assert all(abs(time[0] - i / 24) < 1e-5 for i, time in enumerate(times))
                assert frames is None or frames == len(times)
                frames = len(times)
            else:
                assert all(abs(a - b) < 1e-6 for a, b in zip(values[0], values[-1]))
            rotations[target['node']] = values
        data = bytearray(struct.pack('<H', frames))
        for i in range(frames):
            for joint in joints:
                values = rotations[joint]
                data += struct.pack('<4f', *unity_rotation(values[i if len(values) == frames else 0]))
        emit_packed(field, base64.b64encode(zlib.compress(bytes(data), level=9, wbits=-15)).decode('ascii'))


def emit_packed(name, encoded):
    print(f'\n		internal const string {name} =')
    chunks = textwrap.wrap(encoded, 116)
    print(' +\n'.join(f'			"{chunk}"' for chunk in chunks) + ';')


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
    yeti = Glb(HERE.parent / 'yeti' / 'YetiRig.glb')
    body = meshes['Yeti'] = Mesh()
    for node in yeti.doc['nodes']:
        if 'mesh' in node:
            assert node.get('skin') == 0 and not ({'translation', 'rotation', 'scale', 'matrix'} & node.keys())
            yeti.append_mesh(body, node, palette)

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
    emit_rig(yeti)
    for name, mesh in meshes.items():
        emit_packed(name, mesh.encode())
    print('\t}\n}')


if __name__ == '__main__':
    generate()
