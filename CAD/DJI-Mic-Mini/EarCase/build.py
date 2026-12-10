"""Run with numpy and manifold3d 4.0.0. All coordinates in mm."""
from pathlib import Path
import numpy as np
import manifold3d as m
import struct
root=Path(__file__).resolve().parent
M=m.Manifold
def block(w,d,h,x=0,y=0,z=0):
    return M.cube((w,d,h),True).translate((x,y,z+h/2))
def rounded(w,d,h,r,x=0,y=0,z=0):
    return m.CrossSection.square((w-2*r,d-2*r),True).offset(r,m.JoinType.Round,0,48).extrude(h).translate((x,y,z))
def rod(r,h,x,y,z):
    return M.cylinder(h,r,r,64).translate((x,y,z))
def rail(profile,y0,y1):
    return m.CrossSection([profile]).extrude(y1-y0).rotate((90,0,0)).translate((0,y1,0))
# The mic's +Y becomes up. Its grille lies 9.35 mm from the back.
X,Y=-3.,-4.
floor=2.4
deck=29.
pin=(13,-26)
base=rounded(47,66,deck,3)
base-=rounded(27.85,17.25,32,1.4,X-.4,Y+1.37,floor)
for s in [-1,1]:
    base-=rod(8,19,X,Y+1.37+s*10.5,14)
# 45-degree self-supporting retaining lips. Slide toward -Y to open.
right=rail([(21.35,28.8),(23.5,28.8),(23.5,33),(19.15,33),(19.15,32.1),(21.35,29.9)],-30,30)
base+=right+right.mirror((1,0,0))
base+=rounded(42,2.8,4.2,1,0,31.5,28.8)
base-=rod(1.9,12,*pin,21.5)
lid=rail([(-21,0),(21,0),(21,.6),(18.4,3.2),(-18.4,3.2),(-21,.6)],-30,30)
# Sculpted pinna. Smooth closed outline and variable-height anatomical folds.
def curve(points,closed=False):
    p=np.array(points,float)
    p=np.vstack([p[-1],p,p[:2]]) if closed else np.vstack([p[0],p,p[-1]])
    out=[]
    for a,b,c,d in zip(p,p[1:],p[2:],p[3:]):
        for t in np.linspace(0,1,10,endpoint=False):
            out.append(b+.5*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a))))
    return np.array(out+[p[-2]])
def ear():
    x,y=np.meshgrid(np.linspace(-18,18,181),np.linspace(-29,29,291))
    outline=curve([(-12,1),(-15,9),(-14,17),(-9,23),(0,26),(9,24),(15,17),(16,9),(14,-1),(10,-11),(7,-21),(2,-26),(-5,-25),(-9,-20),(-9,-13),(-12,-9)],True)
    inside=np.zeros(x.shape,bool)
    for (a,b),(c,d) in zip(outline,outline[1:]):
        if b!=d: inside^=((y>b)!=(y>d)) & (x<a+(y-b)*(c-a)/(d-b))
    def dist(path):
        q=np.full(x.shape,1e4)
        for (a,b),(c,d) in zip(path,path[1:]):
            t=np.clip(((x-a)*(c-a)+(y-b)*(d-b))/((c-a)**2+(d-b)**2),0,1)
            q=np.minimum(q,(x-a-t*(c-a))**2+(y-b-t*(d-b))**2)
        return np.sqrt(q)
    edge=dist(outline)*np.where(inside,1,-1)
    def hill(a,b,w,h):return np.exp(-.5*(((x-a)/w)**2+((y-b)/h)**2))
    def fold(pts,w):return np.exp(-.5*(dist(curve(pts))/w)**2)
    # Helix, antihelix and its two crura, concha, tragus and lobule.
    z=4.7+1.7*hill(8,7,10,17)-3.7*hill(-2,-4,6,6)
    z+=5.8*fold([(-6,2),(-11,8),(-12,15),(-7,21),(1,23),(9,20),(13,14),(13,6),(10,-5),(6,-15)],2.05)
    z+=4.7*fold([(-1,-13),(4,-10),(7,-4),(7,3),(5,8),(7,15)],1.95)
    z+=3.7*fold([(5,7),(0,10),(-6,11)],1.65)
    z+=4.1*hill(-10,-5,2.2,3.3)+2.9*hill(0,-12,2.9,2.1)+2.5*hill(-2,-20,5,4.8)
    z=2.85+z*np.clip(1-np.exp(-np.maximum(edge,0)/1.55),0,1)
    h,w=x.shape
    v=np.column_stack((x.ravel(),y.ravel(),z.ravel())).tolist()
    i=np.arange(w*h).reshape(h,w)
    a=i[:-1,:-1].ravel()
    f=np.vstack((np.column_stack((a,a+1,a+w+1)),np.column_stack((a,a+w+1,a+w)))).tolist()
    loop=np.r_[i[0,:-1],i[:-1,-1],i[-1,:0:-1],i[:0:-1,0]]
    n=len(v);v.append([0,0,2.5])
    f.extend([[n,b,a] for a,b in zip(loop,np.roll(loop,-1))])
    return M(m.Mesh(np.array(v,np.float32),np.array(f,np.uint32))).simplify(.025)
lid+=ear()
lid-=rod(1.95,6,*pin,-1)
slot=rounded(13,6.4,24,2,X,Y,-1)
lid-=slot
# Loose locking pin, print head down. Cap seats on the lid.
peg=rod(3.8,2.6,0,0,0)+rod(1.6,9.8,0,0,2.5)+M.cylinder(.7,1.6,1.15,48).translate((0,0,12.3))
lock=peg.rotate((180,0,0)).translate((*pin,34.8))
def save(p,name):
    a=p.to_mesh();t=a.vert_properties[a.tri_verts]
    u=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]);length=np.linalg.norm(u,axis=1)
    assert len(p.decompose())==1 and length.min()>0 and p.volume()>0
    u/=length[:,None]
    b=np.empty(len(t),dtype='3f4,(3,3)f4,u2');b['f0']=u;b['f1']=t;b['f2']=0
    (root/(name+'.stl')).write_bytes(struct.pack('<80sI',b'Mic Mini Ear Case - mm',len(t))+b.tobytes())
    print(name,len(t),p.bounding_box())
for part,name in [(base,'Base'),(lid,'EarLid'),(peg,'LockPin')]:save(part,name)
t=np.fromfile(root.parent/'DMMT01.stl',dtype='3f4,(3,3)f4,u2',offset=84)['f1']
v,f=np.unique(t.reshape(-1,3),axis=0,return_inverse=True)
mic=M(m.Mesh(v,f.reshape(-1,3).astype(np.uint32))).rotate((90,0,0)).translate((X,Y+9.35,floor+13.03))
closed=lid.translate((0,0,deck))
for a,b in [(base,mic),(closed,mic),(lock,closed),(lock,base),(closed,base)]:
    assert (a^b).volume()<1e-6
for dy in range(0,66,2):assert (closed.translate((0,-dy,0))^base).volume()<1e-6
for dz in range(0,34,2):assert (mic.translate((0,0,dz))^base).volume()<1e-6
assert (closed^rounded(9.2,3.45,24,1.7,X,Y,deck-.5)).is_empty()
print('Assembly, opening, extraction and grille clearance passed')
