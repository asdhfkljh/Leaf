"""Run with numpy, scipy, PyMCubes and manifold3d 4.0.0. All coordinates in mm."""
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
    # A volumetric field allows the helix to curl back over the scapha.
    from mcubes import marching_cubes
    step=.21
    origin=np.array([-19,-30,-2])
    axes=[np.arange(a,b,step,dtype=np.float32) for a,b in zip(origin,[19,30,23])]
    x,y,z=np.ix_(*axes)
    edge=curve([(-11,1),(-14,9),(-14,16),(-10,22),(-3,25.5),(5,25),(12,21),(15,14),(15,6),(12,-4),(8,-14),(5,-21),(0,-25),(-6,-24),(-10,-18),(-9,-11),(-12,-6)],True)
    inside=np.zeros((len(x),y.size,1),bool)
    d=np.full(inside.shape,1e4,np.float32)
    for (a,b),(c,h) in zip(edge,edge[1:]):
        if b!=h: inside^=((y>b)!=(y>h)) & (x<a+(y-b)*(c-a)/(h-b))
        t=np.clip(((x-a)*(c-a)+(y-b)*(h-b))/((c-a)**2+(h-b)**2),0,1)
        d=np.minimum(d,(x-a-t*(c-a))**2+(y-b-t*(h-b))**2)
    margin=np.sqrt(d)*np.where(inside,1.,-1.).astype('f')
    def hill(a,b,w,h):return np.exp(-.5*(((x-a)/w)**2+((y-b)/h)**2))
    roof=9.8-2.8*hill(10.8,5,2.4,10)-1.8*hill(1,17,7,4)+.185*x+.079*y-5.9*hill(-1,-3,6.7,7)+1.9*hill(1,-19,6,6)
    # Tuck the rear face inward below the rim.
    field=np.maximum(np.maximum(z-roof,1.3-z),.35-margin+.30*np.maximum(0,roof-z-1))
    def merge(a,b,k):
        return np.minimum(a,b)-np.maximum(0,k-np.abs(a-b))**2/(4*k)
    def tube(points,k):
        nonlocal field
        layer=np.full_like(field,20)
        path=curve(points)
        for a,b,c,r in path:
            region=tuple(slice(max(0,int((v-r-k-1-o)/step)),int((v+r+k+1-o)/step)+1) for v,o in zip((a,b,c),origin))
            i,j,l=region
            q=np.sqrt((x[i]-a)**2+(y[:,j]-b)**2+(z[:,:,l]-c)**2)-r
            np.minimum(layer[region],q,out=layer[region])
        field=merge(field,layer,k)
    def bulb(a,b,c,w,h,r,k):
        nonlocal field
        field=merge(field,(np.sqrt(((x-a)/w)**2+((y-b)/h)**2+((z-c)/r)**2)-1)*min(w,h,r),k)
    # Lobule and its attachment.
    bulb(-2.2,-19.4,6.5,7.4,7.6,5.8,3.6)
    # Helical crus, ascending root, overhanging outer rim and tapering tail.
    tube([(-.8,2.1,7.45,.95),(-5,3,9.2,1.75),(-10.8,6,10.6,2.5),
          (-13.2,12,11.7,2.65),(-11.7,18.9,13,2.6),(-6.4,23.1,14.2,2.55),
          (1,24.4,15.1,2.55),(8.2,22,15.6,2.45),(12.7,16.5,15.7,2.35),
          (14.1,9,15.4,2.25),(13.1,2,14.6,2.05),(10,-6.7,13,1.95),
          (6.3,-15.1,10.7,1.85),(3,-21,9,1.55)],2.4)
    # Y-shaped antihelix, triangular fossa between branches.
    tube([(-1,-12,9.8,1.7),(3,-10,10.6,2.4),(5.9,-5,12.1,2.25),
          (7.4,1,13.2,2.3),(7.5,6,13.65,2.15),(6.4,10,13.5,2.25),
          (4,14,13.8,1.85),(2.3,18,13.2,1.2)],3.1)
    tube([(7,8,13.1,1.8),(3,9,12.6,1.85),(-1.5,9,11.4,1.7),(-6,8,9.7,.9)],2.2)
    # Tragus and antitragus separated by the intertragic notch.
    bulb(-10.5,-4.3,8.3,3.3,4.4,4.8,1.9)
    bulb(-.6,-11.1,10.1,3.8,2.9,3.3,2.2)
    for axis in range(3):
        for _ in range(3):
            field=sum(np.roll(field,j,axis) for j in range(-2,3))/5
    v,f=marching_cubes(field,0)
    v=v*step+origin
    # PyMCubes orders faces towards lower scalar values.
    mesh=M(m.Mesh(v.astype('f'),np.ascontiguousarray(f[:,::-1],dtype=np.uint32)))
    assert mesh.volume()>0
    return mesh.simplify(.017)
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
