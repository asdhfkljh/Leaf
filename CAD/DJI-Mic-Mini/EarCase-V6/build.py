"""Generate the eye-box-size Mic Mini enclosure in millimetres (numpy, manifold3d)."""
from pathlib import Path
import struct
import numpy as np
from manifold3d import Manifold as Solid, Mesh, CrossSection, JoinType

folder = Path(__file__).resolve().parent
record = np.dtype([('normal','<f4',3), ('vertices','<f4',(3,3)), ('flags','<u2')])
width, length, body_height = 108.416, 132.346, 99.662
lid_width, lid_height = 108.305, 9.866
seam = body_height - 2.5
mic_floor = seam - 26.60
mic_x, mic_y = -3., -4.

def read_stl(path):
    triangles = np.fromfile(path, dtype=record, offset=84)['vertices']
    vertices, indices = np.unique(triangles.reshape(-1,3), axis=0, return_inverse=True)
    return Solid(Mesh(vertices, indices.reshape(-1,3).astype(np.uint32)))

def round_box(w, l, h, r, z, x=0, y=0):
    outline = CrossSection.square((w-2*r,l-2*r),True).offset(r,JoinType.Round,0,64)
    return outline.extrude(h).translate((x,y,z))

def exterior(w,h):
    stations = [(0,1.25),(.35,.55),(1.2,0),(h-1.2,0),(h-.35,.55),(h-.01,1.25)]
    return Solid.batch_hull([round_box(w-2*d,length-2*d,.01,11-d,z) for z,d in stations])

def key_ring(clear,z,h):
    outside = round_box(width-6+2*clear,length-6+2*clear,h,8+clear,z)
    inside = round_box(width-10-2*clear,length-10-2*clear,h+2,6-clear,z-1)
    notch = Solid.cube((14-2*clear,9,h+2),True).translate((0,-length/2+4,z+h/2))
    return outside-inside-notch

base = exterior(width,seam)-round_box(width-13,length-13,body_height,5,3)
base += key_ring(0,seam-.1,2.6)
# Continuous pedestal rooted in the floor; the slicer controls internal infill.
cradle = round_box(37,39,seam-2,5,2,mic_x-.4,mic_y+1.37)
cradle -= round_box(28.15,17.56,32,.3,mic_floor,mic_x-.4,mic_y+1.37)
for side in (-1,1):
    cradle -= Solid.cylinder(20,8,8,64).translate((mic_x,mic_y+1.37+side*10.5,seam-15))
base += cradle
plate = exterior(lid_width,lid_height)-key_ring(.28,-.1,2.95)
previous = read_stl(folder.parent/'EarCase-V3/EarLid.stl')
ear = previous ^ round_box(40,60,30,3,5.101)
ear = ear.translate((-mic_x,-mic_y,-5.101)).scale((1.7,1.7,1.7)).translate((mic_x,mic_y,lid_height-.02))
lid = plate + ear
lid -= round_box(13,6.4,40,3.18,-1,mic_x,mic_y)

def save(solid,name):
    assert solid.volume()>0 and len(solid.decompose())==1
    mesh = solid.to_mesh()
    t = mesh.vert_properties[mesh.tri_verts]
    normals = np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
    areas = np.linalg.norm(normals,axis=1)
    assert areas.min()>0
    out = np.zeros(len(t),dtype=record)
    out['normal'] = normals/areas[:,None]
    out['vertices'] = t
    path=folder/(name+'.stl')
    path.write_bytes(struct.pack('<80sI',b'Mic Mini EarCase V6 - millimetres',len(t))+out.tobytes())
    check=read_stl(path)
    assert check.volume()>0 and len(check.decompose())==1
    return check

base=save(base,'Base')
lid=save(lid,'EarLid')
mic=read_stl(folder.parent/'DMMT01.stl').rotate((90,0,0)).translate((mic_x,mic_y+9.35,mic_floor+13.03))
closed=lid.translate((0,0,seam))
assert (base^mic).volume()<1e-6
assert (closed^mic).volume()<1e-6
assert (closed^round_box(9.2,3.45,40,1.7,seam-.5,mic_x,mic_y)).is_empty()
for up in np.arange(0,3.1,.1):
    assert (closed.translate((0,0,up))^base).volume()<1e-6
for up in range(36):
    assert (mic.translate((0,0,up))^base).volume()<1e-6
assert (closed.rotate((0,0,180))^base).volume()>1
for name,part in [('Base',base),('Plate',plate),('Lid with ear',lid),('Assembled',base+closed)]:
    bounds=np.array(part.bounding_box())
    print(name, np.round(bounds[3:]-bounds[:3],3))
