"""Bake the nine wearable resources with Python and NumPy, in metres in the mount frame.

    python tools/Prepare-Wearables.py

Each GLB is one static mesh. Grouping its faces by finish keeps hardware, panel
edges and webbing legible in motion without adding bones or per-piece renderers.
"""
from pathlib import Path
import math

import json
import struct

import numpy as np

DEST = Path(__file__).resolve().parents[1] / 'StandAlone/Assets/Resources/Wearables'
DEST.mkdir(exist_ok=True)
def finish(name, srgb, roughness=.85, metal=0):
    rgb = [int(srgb[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    linear = [((v + .055) / 1.055) ** 2.4 for v in rgb]
    return dict(name=name, pbrMetallicRoughness=dict(baseColorFactor=linear + [1],
                metallicFactor=metal, roughnessFactor=roughness))


canvas = finish('Ochre canvas', 'A88253')
sage = finish('Patrol olive', '67794D')
slate = finish('Marine nylon', '415D69')
web = finish('Woven binding', '423F35')
trim = finish('Sand webbing', 'AB9B73')
plate = finish('Coated graphite', '464D50', .59)
alloy = finish('Pewter hardware', '989C92', .38, .62)
signal = finish('Rescue orange', 'CB683B')
parts = {}


def point(x, y, z):
    # glTFast mirrors X when converting from glTF to Unity.
    return (-x, y, z)


def solid(name, corners, faces, material):
    vertices = np.array(corners)
    center = vertices.mean(axis=0)
    part = parts.setdefault(material['name'], (material, [], []))
    for face in faces:
        polygon = vertices[list(face)]
        normal = np.cross(polygon[1] - polygon[0], polygon[2] - polygon[0])
        normal /= np.linalg.norm(normal)
        if np.dot(normal, polygon.mean(axis=0) - center) < 0:
            polygon = polygon[::-1]
            normal = -normal
        for i in range(1, len(polygon)-1):
            part[1].extend([polygon[0], polygon[i], polygon[i+1]])
            part[2].extend([normal]*3)


def panel(name, mat, center, dims, bevel=.008, top=.92, lean=0):
    """Loft four octagonal rings for a tapered panel with bound corners."""
    x, y, z = center
    w, h, d = dims
    bevel = min(bevel, min(dims) * .29)
    corners, faces = [], []
    for dy, inset in [(-h/2, bevel), (-h/2+bevel, 0),
                      (h/2-bevel, 0), (h/2, bevel)]:
        t = dy/h + .5
        rx, rz = w/2*(1+(top-1)*t)-inset, d/2-inset
        cut = min(rx*.3, rz*.45, bevel*1.4)
        rim = [(-rx+cut,-rz),(rx-cut,-rz),(rx,-rz+cut),(rx,rz-cut),
               (rx-cut,rz),(-rx+cut,rz),(-rx,rz-cut),(-rx,-rz+cut)]
        corners.extend(point(x+dx+t*lean,y+dy,z+dz) for dx,dz in rim)
    for level in range(3):
        k = level * 8
        faces.extend((k+i,k+(i+1)%8,k+8+(i+1)%8,k+8+i) for i in range(8))
    faces.extend([range(8),range(24,32)])
    solid(name, corners, faces, mat)


def band(name, mat, width, path):
    """Sweep webbing around a shoulder or a pocket, following its surface."""
    verts, faces = [], []
    for i, (x,y,z) in enumerate(path):
        a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
        angle = math.atan2(b[2]-a[2], b[1]-a[1])
        for side, thickness in [(-1,-1), (1,-1), (1,1), (-1,1)]:
            verts.append(point(x+side*width/2, y-thickness*.003*math.sin(angle),
                               z+thickness*.003*math.cos(angle)))
        if i:
            faces = [(j,(j+1)%4,4+(j+1)%4,4+j) for j in range(4)]
            if i==1:
                faces.append((0,1,2,3))
            if i==len(path)-1:
                faces.append((4,5,6,7))
            solid(name, verts[-8:], faces, mat)


def rig(tier):
    body = [canvas, sage, slate][tier]
    width = [.252, .280, .296][tier]
    panel('Bib', body, (0,-.036,.012), (width,.167,.029), top=.87)
    for sign in [-1,1]:
        x = sign*(width/2-.031)
        band('Harness', trim if tier == 0 else web, .027,
             [(x,-.02,.030),(x,.09,.023),(sign*.080,.245,-.034),
              (sign*.078,.296,-.091),(sign*.083,.29,-.165),
              (sign*.1,.215,-.202),(sign*.10,.035,-.216)])
        panel('Adjustment slide', alloy, (x,.07,.027), (.032,.015,.011), .003)
    count = [2,3,4][tier]
    for i in range(count):
        pitch = (width-.012)/count
        x = (i-(count-1)/2)*pitch
        height = .084 if tier == 0 else (.105 if i%2 == 0 else .127)
        panel('Cargo pocket', body, (x,-.046,.045), (pitch-.005,height,.057))
        panel('Fold-over flap', web if tier==2 else body, (x,-.024+height*.25,.072),
              (pitch-.003,.041,.017), .006)
        panel('Snap tab', trim, (x,-.037+height*.25,.083), (.014,.026,.006), .002)
    if tier==2:
        for y in [.043,.068]:
            panel('Modular ladder', trim,(0,y,.033),(.165,.012,.009),.002)


def armor(tier):
    body = [web, sage, slate][tier]
    width = [.293,.303,.315][tier]
    for s in [-1,1]:
        # The back plate is flatter, leaving the pack against the carrier.
        depth = .091 if s<0 else .098
        panel('Vest panel',body,(0,.008,s*depth),(width,.32,.027),.016,top=.84)
        if tier:
            panel('Ballistic insert',plate,(0,.043,s*(depth+.014)),
                  (width*.76,.212,.016),.008,top=.74)
        if tier==2:
            panel('Lower segment',slate,(0,-.127,s*(depth+.013)),(.235,.073,.020),.007)
        for sign in [-1,1]:
            x = sign*.094
            panel('Shoulder yoke',body,(x,.185,s*.084),(.057,.135,.037),.012,top=.76)
    for sign in [-1,1]:
        x=sign*.092
        band('Shoulder bridge', body, .052,
             [(x,.162,.098),(x,.247,.075),(x,.295,.020),(x,.295,-.054),(x,.245,-.085),(x,.165,-.092)])
        panel('Side closure',web,(sign*(width/2-.007),-.067,0),(.023,.097,.186))
        if tier==2:
            panel('Shoulder guard',plate,(sign*.121,.231,.015),(.079,.085,.133),.017,lean=-sign*.016)


def pack(tier):
    body = [canvas,sage,slate][tier]
    if tier==0:
        panel('Courier satchel', body, (.037,-.114,-.041), (.222,.19,.102),.023,top=1.06,lean=-.024)
        panel('Envelope flap', canvas, (.021,-.060,-.094), (.22,.098,.018),.008,top=1.03)
        for x in [-.041,.098]:
            panel('Leather keeper',web,(x,-.107,-.101),(.019,.055,.010),.003)
        band('Single crossbody belt',trim,.035,[(.121,-.06,-.054),(.027,.075,-.039),
             (-.094,.264,-.019),(-.097,.30,.068),(-.092,.282,.15),
             (-.086,.221,.198),(.014,.051,.215),(.125,-.095,.185),(.146,-.116,.082),(.131,-.102,-.015)])
        return
    tall = tier==2
    h,w,d = (.443,.237,.142) if tall else (.324,.212,.125)
    panel('Pack body',body,(0,-.010,-d/2),(w,h,d),.029,top=.92)
    panel('Top lid',body,(0,h/2-.024,-d*.57),(w+.012,.075,d*1.08),.025)
    panel('Outer compartment',body,(0,-.057,-d-.019),(w*.85,h*.52,.063),.018)
    for sign in [-1,1]:
        x=sign*w*.31
        band('Compression web',web,.016,[(x,-.133,-d-.048),(x,.034,-d-.05),
            (x,.055,-d-.019),(x,h/2-.054,-d-.009)])
        panel('Ladderlock',alloy,(x,.026,-d-.054),(.023,.016,.008),.002)
        panel('Side sleeve',body,(sign*w*.51,-.074,-d*.53),(.046,.143,d*.71),.012)
        band('Padded shoulder strap',body,.033,[(sign*.086,.11,-.019),(sign*.095,.233,.013),
             (sign*.103,.30,.069),(sign*.106,.29,.147),(sign*.107,.238,.182),
             (sign*.115,.092,.193),(sign*.137,-.065,.126),(sign*.124,-.094,.025)])
    if tall:
        panel('Rolled groundsheet',trim,(0,-h/2+.005,-d*.84),(.306,.087,.096),.035,top=1)
        for x in [-.09,.09]:
            panel('Bedroll lash',web,(x,-h/2+.005,-d*.84),(.019,.091,.101),.015,top=1)
    else:
        panel('Trail marker',signal,(0,.085,-d-.008),(.044,.026,.010),.004)


def bake(name):
    blob = bytearray()
    views, accessors, primitives, materials = [], [], [], []
    def vectors(values):
        data = np.array(values, dtype='<f4')
        views.append(dict(buffer=0,byteOffset=len(blob),byteLength=data.nbytes,target=34962))
        blob.extend(data.tobytes())
        accessors.append(dict(bufferView=len(views)-1,componentType=5126,count=len(data),
                              type='VEC3',min=data.min(axis=0).tolist(),max=data.max(axis=0).tolist()))
        return len(accessors)-1

    for material, positions, normals in parts.values():
        primitives.append(dict(attributes=dict(POSITION=vectors(positions), NORMAL=vectors(normals)),
                               material=len(materials)))
        materials.append(material)
    gltf = dict(asset=dict(version='2.0'),scene=0,scenes=[dict(nodes=[0])],
                nodes=[dict(mesh=0,name=name)],meshes=[dict(name=name,primitives=primitives)],
                materials=materials,buffers=[dict(byteLength=len(blob))],bufferViews=views,accessors=accessors)
    header = json.dumps(gltf, separators=(',',':'),allow_nan=False).encode()
    header += b' ' * (-len(header)%4)
    with (DEST/(name+'.glb')).open('wb') as out:
        out.write(struct.pack('<4sII',b'glTF',2,28+len(header)+len(blob)))
        for chunk, tag in [(header,b'JSON'),(blob,b'BIN\0')]:
            out.write(struct.pack('<I4s',len(chunk),tag))
            out.write(chunk)
    parts.clear()


for build, names in [(rig,['chest_canvas','chest_patrol','chest_modular']),
                     (armor,['armor_duty','armor_patrol','armor_heavy']),
                     (pack,['bag_sling','bag_hiking','bag_expedition'])]:
    for level, name in enumerate(names):
        build(level)
        bake(name)
