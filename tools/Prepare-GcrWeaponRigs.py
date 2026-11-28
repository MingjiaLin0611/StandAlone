"""Bake the GCR source skeleton, assembly sockets and authored motions to Unity GLBs."""
import argparse
import base64
import bisect
import json
import math
import struct
from pathlib import Path
from zipfile import ZipFile

def vector(value):
    return value if isinstance(value,list) else [value]*3

def value_at(keys, t):
    if not isinstance(keys,dict):
        return vector(keys)
    points = sorted((float(k),v) for k,v in keys.items())
    times = [k for k,v in points]
    def val(i,side):
        v=points[max(0,min(i,len(points)-1))][1]
        if isinstance(v,dict):
            v=v.get(side,v.get("post",v.get("pre")))
        return vector(v)
    i=bisect.bisect_right(times,t)-1
    if i<0: return val(0,"pre")
    if i+1==len(times): return val(i,"post")
    u=(t-times[i])/(times[i+1]-times[i])
    a,b=val(i,"post"),val(i+1,"pre")
    if any(isinstance(v,dict) and v.get("lerp_mode")=="catmullrom" for _,v in points[i:i+2]):
        return [.5*(2*x+(-p+y)*u+(2*p-5*x+4*y-q)*u*u+(-p+3*x-3*y+q)*u**3)
                for p,x,y,q in zip(val(i-1,"post"),a,b,val(i+2,"pre"))]
    return [x+(y-x)*u for x,y in zip(a,b)]

def rotation(angles):
    x,y,z=[math.radians(a*s)/2 for a,s in zip(angles,(-1,-1,1))]
    i,j,k=map(math.sin,(x,y,z)); a,b,c=map(math.cos,(x,y,z))
    return [i*b*c-a*j*k,a*j*c+i*b*k,a*b*k-i*j*c,a*b*c+i*j*k]


def compile_rig(archive, name, body, pivot, attachments):
    def source(path):
        return archive.read("assets/gcr/" + path)

    def read_part(part):
        return json.loads(source(f"model_assets/gltf/{part}.gltf"))

    def motions(part):
        return json.loads(source(f"model_assets/animation/{part}.animation.json"))["animations"]

    doc = read_part(body)
    blob = bytearray(base64.b64decode(doc["buffers"][0]["uri"].split(",")[1]))

    def data_view(data):
        blob.extend(bytes(-len(blob) % 4))
        offset = len(blob)
        blob.extend(data)
        doc["bufferViews"].append(dict(buffer=0, byteOffset=offset, byteLength=len(data)))
        return len(doc["bufferViews"]) - 1

    def image(part):
        return dict(bufferView=data_view(source(f"model_assets/gltf/{part}.png")), mimeType="image/png")

    doc["images"] = [image(body)]
    nodes = doc["nodes"]
    ids = {node["name"]: i for i, node in enumerate(nodes)}
    # Attached parts in these two assemblies use their fixed bind meshes. Keep their
    # socket nodes so stocks, handguards, magazines and muzzle devices follow the receiver.
    for part, socket in attachments:
        sub = read_part(part)
        buf = base64.b64decode(sub["buffers"][0]["uri"].split(",")[1])
        def copy_accessor(index):
            acc = sub["accessors"][index].copy()
            view = sub["bufferViews"][acc["bufferView"]]
            start = view.get("byteOffset", 0)
            idx = data_view(buf[start:start + view["byteLength"]])
            if "byteStride" in view:
                doc["bufferViews"][idx]["byteStride"] = view["byteStride"]
            acc["bufferView"] = idx
            doc["accessors"].append(acc)
            return len(doc["accessors"]) - 1

        mat = sub["materials"][0]
        mat["pbrMetallicRoughness"]["baseColorTexture"]["index"] = len(doc["textures"])
        doc["textures"].append(dict(source=len(doc["images"]), sampler=0))
        doc["images"].append(image(part))
        primitives = []
        for mesh in sub["meshes"]:
            for p in mesh["primitives"]:
                primitives.append(dict(attributes={k:copy_accessor(v) for k,v in p["attributes"].items()
                        if k in ("POSITION","TEXCOORD_0","NORMAL")}, indices=copy_accessor(p["indices"]),
                        material=len(doc["materials"])))
        doc["materials"].append(mat)
        entry = len(nodes)
        nodes.append(dict(name=part, mesh=len(doc["meshes"])))
        nodes[ids[socket]].setdefault("children", []).append(entry)
        doc["meshes"].append(dict(name=part, primitives=primitives))

        def copy_sockets(i, pos):
            n = sub["nodes"][i]
            pos = [a+b for a,b in zip(pos,n.get("translation", [0,0,0]))]
            key = part + "/" + n["name"]
            if key in [s for _,s in attachments] or (socket == "SCOPE" and n["name"] == "SIGHT_POSE"):
                ids[key] = len(nodes)
                nodes[entry].setdefault("children", []).append(len(nodes))
                nodes.append(dict(name=n["name"] if n["name"] == "SIGHT_POSE" else part+"_"+n["name"], translation=pos))
            for child in n.get("children", []):
                copy_sockets(child, pos)
        for i in sub["scenes"][0]["nodes"]:
            copy_sockets(i, [0,0,0])

    grip = nodes[ids["REAR_GRIP"]]["translation"]
    root = doc["scenes"][0]["nodes"]
    doc["scenes"][0]["nodes"] = [len(nodes)]
    nodes.append(dict(name=name+"Rig", rotation=[0,1,0,0], scale=[.1,.1,.1],
                      translation=[grip[0]*.1,-grip[1]*.1,grip[2]*.1], children=root))

    def accessor(rows, kind):
        vals = [v for row in rows for v in row]
        a = dict(bufferView=data_view(struct.pack("<"+"f"*len(vals),*vals)),
                 componentType=5126,count=len(rows),type=kind)
        if kind == "SCALAR":
            a.update(min=[min(vals)], max=[max(vals)])
        doc["accessors"].append(a)
        return len(doc["accessors"])-1

    clips = motions("ar.global")
    clips.update(motions("aim"))
    if name == "Akmn":
        clips.update(motions("ak74m"))
    clips.update(motions("akmn" if name == "Akmn" else "mcx_spear"))
    pivots = json.loads(source(f"common/pivot_maps/{pivot}.geo.json"))["minecraft:geometry"][0]["bones"]
    angles = {p["name"]:p.get("rotation",[0,0,0]) for p in pivots}
    doc["animations"] = []
    for label in ("draw","holster","aim","shoot","shoot_last","mag_reload","mag_reload_empty","mag_reload_charge"):
        if label not in clips:
            continue
        clip = clips[label]
        length = clip["animation_length"]
        anim = dict(name=label,channels=[],samplers=[])
        for bone, props in clip["bones"].items():
            if bone not in ids:
                continue
            node = nodes[ids[bone]]
            for prop, keys in props.items():
                times = {i/60 for i in range(math.ceil(length*60))} | {length}
                if isinstance(keys,dict):
                    times.update(map(float,keys))
                ts = sorted(times)
                rows = []
                for t in ts:
                    v = value_at(keys,t)
                    if prop == "position":
                        row = [a+b*s/16 for a,b,s in zip(node.get("translation",[0,0,0]),v,(-1,1,1))]
                    elif prop == "rotation":
                        row = rotation([a+b for a,b in zip(angles.get(bone,[0,0,0]),v)])
                        if rows and sum(a*b for a,b in zip(rows[-1],row)) < 0:
                            row = [-x for x in row]
                    else:
                        row = v
                    rows.append(row)
                sampler = len(anim["samplers"])
                anim["channels"].append(dict(sampler=sampler,target=dict(node=ids[bone],path="translation" if prop=="position" else prop)))
                anim["samplers"].append(dict(input=accessor([[t] for t in ts],"SCALAR"),output=accessor(rows,"VEC4" if prop=="rotation" else "VEC3")))
        doc["animations"].append(anim)
    blob.extend(bytes(-len(blob)%4))
    doc["buffers"] = [dict(byteLength=len(blob))]
    j = json.dumps(doc,separators=(",",":")).encode()
    j += b" "*(-len(j)%4)
    target = Path(__file__).resolve().parents[1]/"StandAlone/Assets/Resources/Phase2Weapons"/(name+".glb")
    target.write_bytes(struct.pack("<4sII",b"glTF",2,28+len(j)+len(blob))+struct.pack("<I4s",len(j),b"JSON")+j+struct.pack("<I4s",len(blob),b"BIN\0")+blob)

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("jar", type=Path)
    with ZipFile(parser.parse_args().jar) as archive:
        compile_rig(archive, "Akmn", "akmn", "akmn.pivot", [
            ("akm_stock","STOCK"), ("akm_muzzle_brake","MUZZLE"), ("ak_bakelite_grip","REAR_GRIP"),
            ("akm_steel_mag","MAG"), ("ak_wooden_handguard_lower","HANDGUARD_LOWER"),
            ("ak_wooden_handguard_upper","HANDGUARD_UPPER"), ("ak_ribbed_dustcover","DUSTCOVER")])
        compile_rig(archive, "McxSpear", "mcx_spear_main", "mcx_spear_main_pivot", [
            ("sig_fury_barrel","BARREL"), ("clutch_lok_qd_flash_hider","sig_fury_barrel/MUZZLE"),
            ("spear_handguard","HANDGUARD"), ("mcx_stock_tube","STOCK"), ("magpul_sl_m_stock","mcx_stock_tube/STOCK"),
            ("mcx_m400_grip","REAR_GRIP"), ("spear_20r_mag","MAG"), ("eotech_exps3","SCOPE")])
