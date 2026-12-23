"""Seated eating and drinking clips on the project's Mixamo rig: `sit eat bowl`, `sit eat bread`, `sit drink mug`.

    blender -b --factory-startup -P Tools/Blender/seated_eating_clips.py -- --out <folder> [--clips bowl,bread,mug] [--render]

The base is `sit idle relaxed` (legs, hips and breathing are kept; the pelvis pose, so the seat anchor, stays the same).
The upper body is posed on the HERO body (base hero v2 avatar) with the props at true size: the prop is keyed on the table
and carried to the lips by the head, the arms follow by IK, the fingers are closed on the prop. The pose then goes back
to the X Bot clip skeleton through the same muscle space Unity uses, and is written into a copy of the base FBX (same
bones, pre-rotations, units and take; only the curves and the length change).
--render also draws contact sheets from the written FBX files, read back and retargeted, and prints the checks.

Axes of the numbers: metres and degrees, Blender world (Z up, the sitter faces -Y, its right is -X), origin = the
character's root on the floor. Hand-local numbers use the hand bone's Blender axes; `unity()` converts them.
"""
import argparse, copy, json, math, os, re, struct, sys
import numpy as np
import bpy
from mathutils import Matrix, Vector

# ================================================================================================= numbers
REPO=r"D:/github/perso/Unity-BMAD-test-rpg"
H=REPO+"/Assets/_Game/Art/Characters/Humanoids/"
BASE_CLIP="Animations/Activities/sit idle relaxed.fbx"
FPS=30; TABLE=.737; EDGE=-.30 # the canteen table (0.762) over the root of a sitter on SeatAndToolPrefabBuilder.SEAT_TOP
BOWL=np.array([.025,-.475,TABLE])
MOUTH=np.array([0.002,-.129,.016])                      # lips, from the head joint, head upright
# props in the right hand: o = the prop's origin, y / z = its axes in the hand's frame. Origins: spoon = middle of its
# bowl (+Y tip, +Z open side); bread = centre (+Y the bitten end); mug = centre of its base (+Z up).
# fingers: flexion of the three joints, spread; Thumb: spread, flexions (fitted on the prop by fit()).
GRIPS={
 "spoon":{"mesh": "spoon", "o": [-0.01, 0.17, 0.124], "y": [-0.32, 0.56, 0.77], "z": [0.7044, 0.6804, -0.2021], "fingers": {"Index": [41.0, 40.0, 20.0, 0.0], "Middle": [48.0, 52.0, 30.0, -12.0], "Ring": [62.0, 60.0, 40.0, 0.0], "Pinky": [66.0, 60.0, 40.0, 0.0], "Thumb": [7.0, 21.0, 4.0, 8.0]}},
 "bread":{"mesh": "bread", "o": [0.034, 0.118, 0.05], "y": [0.72, 0.68, 0.05], "z": [0.05, -0.15, 1], "fingers": {"Index": [4.0, 32.0, 21.0, -5.0], "Middle": [32.0, 45.0, 25.0, -5.0], "Ring": [42.0, 46.0, 26.0, -9.0], "Pinky": [66.0, 31.0, 14.0, -12.0], "Thumb": [35.0, 25.0, 11.0, 7.0]}},
 "mug":{"mesh": "mug", "o": [-0.06, 0.098, 0.069], "y": [0, 1, 0], "z": [1, -0.3, 0.05], "fingers": {"Index": [29.0, 40.0, 24.0, -12.0], "Middle": [33.0, 41.0, 31.0, 1.0], "Ring": [60.0, 60.0, 31.0, 2.0], "Pinky": [54.0, 38.0, 24.0, -7.0], "Thumb": [35.0, -16.0, -3.0, 21.0]}},
}
TIPS={"LeftHandIndex": [0.0, 0.0213, 0.0], "LeftHandMiddle": [-0.0, 0.0245, -0.0], "LeftHandRing": [-0.0, 0.0215, 0.0], "LeftHandPinky": [-0.0, 0.0165, -0.0], "LeftHandThumb": [-0.0, 0.028, -0.0], "RightHandIndex": [0.0, 0.0216, -0.0], "RightHandMiddle": [0.0, 0.0245, -0.0], "RightHandRing": [-0.0, 0.0218, -0.0], "RightHandPinky": [0.0, 0.0163, 0.0], "RightHandThumb": [0.0, 0.028, 0.0]}
def frame(y,z):
    Y=np.array(y,float); Y=Y/np.linalg.norm(Y); Z=np.array(z,float); Z=Z-Y*(Z@Y); Z=Z/np.linalg.norm(Z); return np.column_stack([np.cross(Y,Z),Y,Z])
B=BOWL
IN=lambda dx,dy,dz: [B[0]+dx,B[1]+dy,TABLE+dz]
REST_L_BOWL=dict(hand=[.150,-.452,TABLE+.046],F=(-.68,-.73,.02),P=(-.72,.62,-.22))
FL={"Index":[25,30,15,2],"Middle":[28,32,18,0],"Ring":[30,34,18,0],"Pinky":[32,34,18,-2],"Thumb":[10,-8,5,5]}
FLAT={"Index":[0,12,7,-4],"Middle":[3,14,8,-2],"Ring":[5,16,9,0],"Pinky":[8,18,9,3],"Thumb":[2,-4,6,6]}
BOWL_CLIP=dict(name="sit eat bowl",seconds=13.0,base_cycles=3,breaths=3,seed=11,grip="spoon",fitL=dict(mesh='bowl',at=tuple(BOWL),fingers=FL),arc=(-.02,-.025,.0),
 # spoon: y = toward its tip, z = open side
 right=[dict(t=0.0,prop=IN(-.012,.010,.050),y=(.77,-.04,-.63),z=(.60,.02,.78)),
        dict(t=0.65,prop=IN(.024,-.020,.038),y=(.75,-.12,-.65),z=(.60,-.04,.78)),
        dict(t=1.05,prop=IN(.002,.018,.045),y=(.82,.05,-.56),z=(.55,.02,.82)),
        dict(t=1.45,prop=IN(-.012,.015,.125),y=(.89,.05,-.40),z=(.38,.08,.90)),
        dict(t=3.45,prop=IN(-.015,.020,.110),y=(.86,.02,-.50),z=(.45,.05,.85)),
        dict(t=4.10,prop=IN(-.030,.015,.074),y=(.77,-.04,-.63),z=(.60,.02,.78)),
        dict(t=4.90,prop=IN(-.026,.018,.070),y=(.77,-.04,-.63),z=(.60,.02,.78)),
        dict(t=5.40,prop=IN(.022,-.010,.038),y=(.75,-.10,-.65),z=(.60,-.03,.78)),
        dict(t=5.80,prop=IN(-.006,.010,.120),y=(.89,.05,-.40),z=(.38,.08,.90)),
        dict(t=7.60,prop=IN(-.045,.010,.115),y=(.86,.02,-.50),z=(.45,.05,.85)),
        dict(t=8.35,prop=IN(-.100,-.01,.014),y=(.82,-.24,-.47),z=(.45,-.12,.84)),
        dict(t=9.60,prop=IN(-.103,-.008,.014),y=(.82,-.24,-.47),z=(.45,-.12,.84)),
        dict(t=10.15,prop=IN(-.055,.0,.095),y=(.86,.02,-.50),z=(.45,.05,.85)),
        dict(t=10.60,prop=IN(.020,-.018,.038),y=(.75,-.12,-.65),z=(.60,-.04,.78)),
        dict(t=11.0,prop=IN(-.008,.016,.122),y=(.89,.05,-.40),z=(.38,.08,.90)),
        dict(t=12.55,prop=IN(-.015,.018,.100),y=(.86,.02,-.50),z=(.45,.05,.85))],
 left=[dict(t=0,**REST_L_BOWL)],
 at_mouth=dict(y=(.80,.59,.06),z=(-.20,.18,.96),off=(-.002,.004,.0)),
 tracks=dict(mouth=[(1.35,0),(2.08,1),(2.42,1),(3.15,0),(5.75,0),(6.42,1),(6.72,1),(7.45,0),(10.95,0),(11.62,1),(11.95,1),(12.55,0)],
  m_off=[(2.0,(0,.0,.0)),(2.42,(0,.006,.003)),(2.75,(-.03,-.05,.0)),(6.4,(0,.0,0)),(6.72,(0,.006,.003)),(7.0,(-.03,-.05,0)),(11.6,(0,0,0)),(11.95,(0,.006,.003)),(12.25,(-.03,-.05,0))],
  spine=[(0,(15,-1,0)),(1.2,(16,-2,-1)),(2.05,(20,-3,-1)),(2.5,(19,-2.5,-1)),(3.5,(14,0,0)),(4.8,(13.5,1,.5)),(5.5,(15.5,-1.5,0)),(6.4,(20,-3,-1)),(6.8,(19,-2,-1)),(7.8,(13,-1,0)),(8.8,(9.5,-3,-1)),(9.7,(10,-2.5,-.5)),(10.6,(15.5,-1,0)),(11.6,(20.5,-3,-1)),(12.1,(18.5,-2,-1))],
  head=[(0,(20,-2,0)),(1.0,(22,-3,1)),(1.95,(9,-5,2)),(2.35,(8,-4,1)),(2.75,(12,-2,0)),(3.4,(16,2,-1)),(3.9,(6,18,-3)),(4.5,(7,21,-3)),(5.05,(20,2,0)),(5.6,(21,-2,0)),(6.35,(9,-5,2)),(6.7,(8,-4,1)),(7.3,(13,-2,0)),(8.1,(10,-10,2)),(8.7,(4,-20,3)),(9.4,(6,-17,2)),(10.1,(18,-3,0)),(10.8,(21,-2,0)),(11.55,(9,-5,2)),(11.95,(8,-4,1)),(12.4,(15,-2,0))],
  chew=[(.0,.8),(.9,.3),(1.6,0),(2.5,0),(2.85,1),(4.9,.8),(5.8,0),(6.8,0),(7.1,1),(9.8,.7),(10.8,0),(12.0,0),(12.35,1)],
  clavR=[(0,(5,-1)),(2.1,(11,-1)),(2.5,(11,-1)),(3.4,(5,-1)),(6.4,(11,-1)),(6.8,(11,-1)),(7.6,(5,-1)),(8.8,(3,-3)),(9.6,(3,-3)),(11.6,(11,-1)),(12.0,(11,-1))],
  clavL=[(0,(6,-1))],
  elbowR=[(0,(-.8,.1,-.3)),(1.0,(-.8,.1,-.3)),(2.1,(-.74,.06,-.50)),(2.5,(-.74,.06,-.48)),(3.4,(-.8,.1,-.3)),(5.5,(-.8,.1,-.3)),(6.4,(-.74,.06,-.48)),(6.7,(-.74,.06,-.48)),(7.6,(-.8,.1,-.3)),(10.8,(-.8,.1,-.3)),(11.6,(-.74,.06,-.48)),(11.95,(-.74,.06,-.48)),(12.6,(-.8,.1,-.3))],
  elbowL=[(0,(.8,.1,-.08))]))
FLAT_SET=dict(Thumb=[38,-10,4,6])
FLAT_L=dict(hand=[.115,-.440,TABLE+.044],F=(-.86,-.50,-.05),P=(-.06,.12,-1))
A_=(-.8,.1,-.3); M_=(-.65,.02,-.72)
BREAD_REST=dict(hand=[-.205,-.425,TABLE+.050],F=(.86,-.50,.08),P=(.48,.84,-.15))
BREAD_HOV=dict(hand=[-.215,-.440,TABLE+.105],F=(.88,-.36,.30),P=(.42,.88,-.10))
BREAD_CLIP=dict(name="sit eat bread",seconds=11.0,base_cycles=3,breaths=3,seed=23,grip="bread",fitL=dict(mesh="none",fingers=FLAT,set=FLAT_SET),arc=(-.015,-.03,.0),
 right=[dict(t=0,**BREAD_REST),dict(t=1.35,**BREAD_REST),dict(t=2.2,**BREAD_HOV),dict(t=4.35,**BREAD_HOV),dict(t=5.55,**dict(BREAD_HOV,hand=[-.212,-.432,TABLE+.088])),dict(t=6.3,**BREAD_HOV),dict(t=7.8,**BREAD_HOV),dict(t=8.75,**BREAD_REST)],
 left=[dict(t=0,**FLAT_L)],
 at_mouth=dict(y=(.48,.82,.31),z=(.55,0,-.85),off=(0,0,0),reach=.045),
 tracks=dict(mouth=[(1.45,0),(2.40,1),(2.75,1),(3.75,0),(5.85,0),(6.70,1),(7.05,1),(8.10,0)],
  m_off=[(2.0,(0,0,0)),(2.62,(0,.004,0)),(2.95,(-.022,-.030,-.022)),(3.2,(-.035,-.055,-.05)),(6.4,(0,0,0)),(6.92,(0,.004,0)),(7.25,(-.022,-.030,-.022)),(7.5,(-.035,-.055,-.05))],
  spine=[(0,(8,-2,-1)),(1.3,(9,-1,-.5)),(2.45,(14,-2,-1)),(2.9,(12.5,-1,0)),(3.9,(10,0,0)),(5.0,(9,2,1)),(5.9,(10,0,0)),(6.75,(14.5,-2,-1)),(7.2,(12.5,-1,0)),(8.4,(9,-1,0)),(9.6,(7,-3,-1.5)),(10.4,(7.5,-3,-1.5))],
  head=[(0,(10,-8,1)),(1.2,(14,-9,1)),(2.35,(5,-5,3)),(2.65,(7,-5,4)),(2.95,(1,-2,-1)),(3.4,(6,0,-1)),(4.2,(12,6,-2)),(4.9,(5,20,-4)),(5.6,(8,16,-3)),(6.65,(5,-5,3)),(6.95,(7,-5,4)),(7.25,(1,-2,-1)),(7.8,(7,-3,0)),(8.7,(9,-14,2)),(9.4,(4,-22,3)),(10.1,(6,-20,2))],
  chew=[(0,.9),(1.4,.5),(2.2,0),(2.9,0),(3.2,1),(5.6,.9),(6.4,0),(7.2,0),(7.5,1)],
  clavR=[(0,(2,-1)),(1.4,(3,-1)),(2.4,(9,-1)),(2.75,(9,-1)),(3.9,(4,-1)),(5.8,(4,-1)),(6.7,(9,-1)),(7.05,(9,-1)),(8.6,(2,-1))],
  clavL=[(0,(3,-1)),(2.4,(5,-1)),(4.9,(3,-1)),(6.7,(5,-1)),(8.6,(3,-1))],
  elbowR=[(0,A_),(1.4,A_),(2.4,M_),(2.75,M_),(3.8,A_),(5.8,A_),(6.7,M_),(7.05,M_),(8.2,A_)],
  elbowL=[(0,(.8,.1,-.10))]))
MUG=np.array([-.105,-.475,TABLE])
MUG_REST=dict(prop=list(MUG),y=(.62,-.78,0),z=(0,0,1))
MUG_UP=dict(prop=[MUG[0]+.01,MUG[1]+.03,TABLE+.07],y=(.66,-.74,0),z=(.02,.06,1))
MUG_CLIP=dict(name="sit drink mug",seconds=10.0,base_cycles=2,breaths=3,seed=37,grip="mug",fitL=dict(mesh="none",fingers=FLAT,set=FLAT_SET),arc=(-.01,-.02,.0),
 right=[dict(t=0,**MUG_REST),dict(t=1.25,**MUG_REST),dict(t=1.8,**MUG_UP),dict(t=5.0,**MUG_UP),dict(t=5.75,**MUG_REST)],
 left=[dict(t=0,**dict(FLAT_L,hand=[.125,-.430,TABLE+.044]))],
 at_mouth=dict(y=(.95,.20,-.18),z=(.03,.42,.90),off=(0,.002,-.006)),
 tracks=dict(mouth=[(1.5,0),(2.45,1),(4.15,1),(5.2,0)],still=[(1.1,1),(1.6,0),(5.4,0),(5.9,1)],
  m_z=[(2.3,(.03,.36,.92)),(2.9,(.03,.52,.85)),(3.3,(.02,.55,.83)),(3.9,(.0,.66,.75)),(4.35,(.03,.36,.92))],
  spine=[(0,(9,-1,-1)),(1.2,(10,-1.5,-1)),(2.4,(9,-2,0)),(3.2,(5,-1,0)),(3.9,(2.5,-.5,0)),(4.6,(6,-1,0)),(5.7,(11,-1,0)),(6.6,(8,1,.5)),(8.0,(9,2,1)),(9.2,(10,0,0))],
  head=[(0,(10,-3,0)),(1.1,(15,-10,2)),(1.7,(11,-8,1)),(2.4,(2,-3,1)),(3.1,(-5,-2,1)),(3.9,(-11,-1,0)),(4.25,(-8,-1,0)),(4.8,(3,-3,0)),(5.6,(13,-8,1)),(6.3,(8,2,-1)),(7.1,(3,18,-3)),(8.2,(5,21,-3)),(9.0,(11,4,0))],
  chew=[(0,.0),(2.7,0),(2.9,.0),(4.3,0),(4.7,.7),(5.4,0)],
  clavR=[(0,(2,-1)),(1.3,(2,-1)),(2.4,(9,-1)),(3.9,(10,-1)),(4.3,(9,-1)),(5.7,(2,-1))],
  clavL=[(0,(3,-1)),(3.9,(6,-1)),(5.7,(3,-1))],
  elbowR=[(0,A_),(2.4,A_),(3.9,(-.78,.08,-.42)),(5.4,A_)],
  elbowL=[(0,(.8,.1,-.10))]))
CLIPS={"bowl":BOWL_CLIP,"bread":BREAD_CLIP,"mug":MUG_CLIP}

# ================================================================================================= rig (Unity's humanoid retarget)
M_U = np.array([[-1.,0,0],[0,0,-1.],[0,1.,0]])          # Unity character space -> Blender world
FLIP = np.diag([-1.,1.,1.])                              # Unity bone-local -> FBX / Blender bone-local
M_F = np.array([[1.,0,0],[0,0,-1.],[0,1.,0]])            # FBX world -> Blender world

def q2m(x,y,z,w):
    n=(x*x+y*y+z*z+w*w)**.5; x,y,z,w=x/n,y/n,z/n,w/n
    return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def m2q(m):
    t=np.trace(m)
    if t>0:
        s=(t+1)**.5*2; return np.array([(m[2,1]-m[1,2])/s,(m[0,2]-m[2,0])/s,(m[1,0]-m[0,1])/s,s/4])
    i=int(np.argmax(np.diag(m))); j=(i+1)%3; k=(i+2)%3
    s=(1+m[i,i]-m[j,j]-m[k,k])**.5*2; q=np.zeros(4)
    q[i]=s/4; q[j]=(m[j,i]+m[i,j])/s; q[k]=(m[k,i]+m[i,k])/s; q[3]=(m[k,j]-m[j,k])/s
    return q
def rot(axis,deg):
    a=np.asarray(axis,float); a=a/np.linalg.norm(a); h=np.radians(deg)/2
    return q2m(*(a*np.sin(h)),np.cos(h))

class Avatar:
    """The hero avatar asset: T-pose, muscle axes and limits, masses."""
    def __init__(self,path):
        t=open(path,encoding="utf8").read()
        ln=t.split("\n")
        ids=lambda s: struct.unpack("<%dI"%(len(s)//8),bytes.fromhex(s))
        def xs(block):
            v=re.findall(r"t: \{x: (\S+), y: (\S+), z: (\S+)\}\s+q: \{x: (\S+), y: (\S+), z: (\S+), w: (\S+)\}",block)
            return [(np.array([float(a) for a in r[:3]]),q2m(*[float(a) for a in r[3:]])) for r in v]
        tos={int(a):b for a,b in re.findall(r"^    (\d+): ?(.*)$",t[t.index("m_TOS:"):t.index("m_HumanDescription:")],re.M)}
        hs=t[t.index("    m_Human:"):t.index("    m_HumanSkeletonIndexArray")]
        node=hs[hs.index("m_Node:"):hs.index("m_ID:")]
        self.parent=[int(x) if int(x)<2**31 else -1 for x in re.findall(r"m_ParentId: (-?\d+)",node)]
        self.axid=[int(x) for x in re.findall(r"m_AxesId: (-?\d+)",node)]
        self.names=[tos[i].split(":")[-1] if tos[i] else "Root" for i in ids(re.search(r"m_ID: ([0-9a-f]+)",hs).group(1))]
        sp=hs[hs.index("m_SkeletonPose:"):hs.index("m_LeftHand:")]
        self.local=xs(sp)
        ax=hs[hs.index("m_AxesArray:"):hs.index("m_SkeletonPose:")]
        f=lambda k,n: [[float(v) for v in re.findall(r"[xyzw]: ([^,}]+)",s)] for s in re.findall(k+r": \{([^}]*)\}",ax) ] if False else [[float(v) for v in re.findall(r"[xyzw]: ([^,}\s]+)",s)] for s in re.findall(k+r": (\{[^}]*\})",ax)]
        self.axes=list(zip(f("m_PreQ",4),f("m_PostQ",4),f("m_Sgn",3),f("m_Min",3),f("m_Max",3),[float(x) for x in re.findall(r"m_Length: (\S+)",ax)]))
        self.hbi=struct.unpack("<25i",bytes.fromhex(re.search(r"m_HumanBoneIndex: ([0-9a-f]{200})",hs).group(1)))
        self.mass=[float(x) for x in re.findall(r"^        - ([\d.eE+-]+)$",hs[hs.index("m_HumanBoneMass:"):hs.index("m_Scale")],re.M)]
        self.rootx=xs(hs[hs.index("m_RootX"):hs.index("m_Skeleton:")])[0]
        # world T-pose in Blender axes, bone frames in FBX/Blender local convention
        P=[];R=[]
        for i,(p,r) in enumerate(self.local):
            if self.parent[i]<0: P.append(p);R.append(r)
            else: j=self.parent[i]; P.append(P[j]+R[j]@p); R.append(R[j]@r)
        self.uP,self.uR=P,R
        self.T={n:(M_U@P[i],M_U@R[i]@FLIP) for i,n in enumerate(self.names)}
        self.par={n:(self.names[self.parent[i]] if self.parent[i]>=0 else None) for i,n in enumerate(self.names)}

def nrm(v): return v/np.linalg.norm(v)
def qmul(a,b):
    ax,ay,az,aw=a; bx,by,bz,bw=b
    return np.array([aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz])
def twist_x(m):
    """Angle (deg) t so that Rx(-t) @ m has no twist about x."""
    q=m2q(m); return np.degrees(2*np.arctan2(q[0],q[3])) if abs(q[3])>1e-9 or abs(q[0])>1e-9 else 0.0
def wrap(a): return (a+180)%360-180
def dofs(m):
    """Unity's three muscle angles (deg) of a rotation in muscle space: x twist, then y / z swing."""
    q=m2q(m); q=q if q[3]>=0 else -q
    t=2*np.arctan2(q[0],q[3]); s=qmul(q,np.array([-np.sin(t/2),0,0,np.cos(t/2)]))
    return np.degrees([t,2*np.arctan2(s[1],s[3]),2*np.arctan2(s[2],s[3])])
def from_dofs(x,y,z):
    y,z=np.tan(np.radians(y)/2),np.tan(np.radians(z)/2)
    q=np.array([0,y,z,1.]); q/=np.linalg.norm(q); h=np.radians(x)/2
    return q2m(*qmul(q,np.array([np.sin(h),0,0,np.cos(h)])))

class Human:
    """A skeleton + its human axes, in Unity character space. pre / post per bone as matrices."""
    def __init__(self,names,parent,local,pre,post,hbi_names,mass,lengths):
        self.names,self.parent,self.local=names,parent,local
        self.i={n:k for k,n in enumerate(names)}
        self.pre,self.post,self.h,self.mass,self.len=pre,post,hbi_names,mass,lengths
        P,R=self.fk({},np.zeros(3),None); self.TP,self.TR=P,R
        self.scale,_=self.frame(P,R); self.scale=self.scale[1]
    def fk(self,loc,hips_p,hips_r,only=None):
        """loc: name -> local rotation (missing = T-pose). World positions / rotations in Unity character space."""
        P,R={}, {}
        for k,n in enumerate(self.names):
            p,r=self.local[k]; j=self.parent[k]
            if j is None or j not in P:
                P[n],R[n]=((p,r) if hips_r is None else (hips_p,hips_r))
            else:
                P[n]=P[j]+R[j]@p; R[n]=R[j]@loc.get(n,r)
        return P,R
    def frame(self,P,R):
        """Body frame: centre of mass + mean of the hips / shoulders lines (Unity's humanoid root)."""
        c=np.zeros(3)
        for n,m in zip(self.h,self.mass):
            if n: c=c+m*(P[n]+R[n]@self.post[n]@np.array([self.len[n]/2,0,0]))
        up=nrm(P["LeftArm"]+P["RightArm"]-P["LeftUpLeg"]-P["RightUpLeg"])
        rt=(P["RightUpLeg"]-P["LeftUpLeg"])+(P["RightArm"]-P["LeftArm"]); rt=nrm(rt-up*(rt@up))
        return c,np.column_stack([rt,up,np.cross(rt,up)])
    def muscles(self,loc): return {n:self.pre[n].T@loc[n]@self.post[n] for n in self.pre if n in loc and n!="Hips"}
    def locals(self,mus): return {n:self.pre[n]@m@self.post[n].T for n,m in mus.items()}

LOCK={"ForeArm":(1,),"UpLegX":(), "Leg":(1,),"Foot":(0,),"ToeBase":(0,1)}
def hero_human(a):
    pre,post,L={}, {}, {}
    for k,n in enumerate(a.names):
        if a.axid[k]>=0:
            x=a.axes[a.axid[k]]; pre[n],post[n],L[n]=q2m(*x[0]),q2m(*x[1]),x[5]
    names=a.names[1:]; par=[a.names[a.parent[k]] if a.parent[k]>0 else None for k in range(1,len(a.names))]
    return Human(names,par,a.local[1:],pre,post,[a.names[h] if h>=0 else None for h in a.hbi],a.mass,L)

def xbot_human(meta,a,hero):
    """The X Bot clip avatar (Idle.fbx.meta skeleton) with axes rebuilt by the rule read from the hero avatar."""
    t=open(meta,encoding="utf8").read(); t=t[t.index("    skeleton:"):]
    names,par,loc=[],[],[]
    for m in re.finditer(r"- name: mixamorig:(\S+)\s+parentName: (\S*)\s+position: \{x: (\S+), y: (\S+), z: (\S+)\}\s+rotation: \{x: (\S+), y: (\S+), z: (\S+), w: (\S+)\}",t):
        g=m.groups(); names.append(g[0]); par.append(g[1].split(":")[-1] if g[1].startswith("mixamorig") else None)
        loc.append((np.array([float(v) for v in g[2:5]]),q2m(*[float(v) for v in g[5:9]])))
    ident={n:np.eye(3) for n in names}
    x=Human.__new__(Human); x.names,x.parent,x.local=names,par,loc
    P,R=x.fk({},np.zeros(3),None)
    kid={"Hips":"Spine","Spine":"Spine1","Spine1":"Spine2","Spine2":"Neck","Neck":"Head"}
    for s in("Left","Right"):
        for q,c in(("Shoulder","Arm"),("Arm","ForeArm"),("ForeArm","Hand"),("UpLeg","Leg"),("Leg","Foot")): kid[s+q]=s+c
        for f in("Thumb","Index","Middle","Ring","Pinky"):
            kid[f"{s}Hand{f}1"]=f"{s}Hand{f}2"; kid[f"{s}Hand{f}2"]=f"{s}Hand{f}3"
    pre,post={}, {}
    for n in hero.pre:
        Ah=hero.TR[n]@hero.post[n]; Zh=(hero.TR[hero.parent[hero.i[n]]] if hero.parent[hero.i[n]] else np.eye(3))@hero.pre[n]
        W=Zh@Ah.T
        if n in kid: d=nrm(P[kid[n]]-P[n])
        elif n.endswith("3"): d=nrm(P[n]-P[n[:-1]+"2"])
        elif n.endswith("Hand"): d=nrm(P[n]-P[n[:-4]+"ForeArm"])
        else: d=Ah[:,0]
        best=min((abs(Ah[c,k]),k,c) for k in(1,2) for c in range(3)); k,c=best[1],best[2]
        ref=np.eye(3)[c]; v=nrm(np.cross(ref,d)); v=v*np.sign(v@Ah[:,k])
        A=np.column_stack([d,v,np.cross(d,v)]) if k==1 else np.column_stack([d,np.cross(v,d),v])
        post[n]=R[n].T@A
        pr=x.parent[names.index(n)]; pre[n]=(R[pr].T if pr else np.eye(3))@W@A
    L={n:hero.len[n] for n in hero.len}
    for n in kid:
        if n in L: L[n]=np.linalg.norm(P[kid[n]]-P[n])
    return Human(names,par,loc,pre,post,hero.h,hero.mass,L)

def project(mus):
    """Keep only the freedoms a human bone has; the hand's twist goes to the forearm (what the humanoid import does)."""
    out=dict(mus)
    for s in("Left","Right"):
        t=twist_x(out[s+"Hand"]); out[s+"Hand"]=from_dofs(-t,0,0)@out[s+"Hand"]; out[s+"ForeArm"]=out[s+"ForeArm"]@from_dofs(t,0,0)
        d=dofs(out[s+"ForeArm"]); out[s+"ForeArm"]=from_dofs(d[0],0,d[2])
    for n in out:
        if "Hand" in n and n[-1] in "23": d=dofs(out[n]); out[n]=from_dofs(0,0,d[2])
        elif "Hand" in n and n[-1]=="1": d=dofs(out[n]); out[n]=from_dofs(0,d[1],d[2])
        elif n.endswith("Shoulder"): d=dofs(out[n]); out[n]=from_dofs(0,d[1],d[2])
        elif n.endswith("Foot"): d=dofs(out[n]); out[n]=from_dofs(0,d[1],d[2])
    return out

def retarget(src,dst,loc,hips_p,hips_r):
    """Unity humanoid retarget: muscles + normalised body frame. Returns dst locals, hips position and rotation."""
    mus=project(src.muscles(loc)); out=dst.locals(mus)
    c,q=src.frame(*src.fk(loc,hips_p,hips_r))
    P,R=dst.fk(out,np.zeros(3),np.eye(3)); c1,q1=dst.frame(P,R)
    r=q@q1.T; return out,c/src.scale*dst.scale-r@c1,r

def import_curves(path):
    """Mixamo clip: name -> (local translation[n,3] cm, local rotation matrices[n]), FBX axes. Also the parse tree."""
    from io_scene_fbx import parse_fbx
    root,ver=parse_fbx.parse(path); top={e.id:e for e in root.elems}
    models,nodes,curves={}, {}, {}
    for e in top[b"Objects"].elems:
        if e.id==b"Model":
            pr={p.props[0]:p.props[4:] for q in e.elems if q.id==b"Properties70" for p in q.elems}
            models[e.props[0]]=(e.props[1].split(b"\0")[0].decode().split(":")[-1],pr)
        elif e.id==b"AnimationCurveNode": nodes[e.props[0]]=e.props[1].split(b"\0")[0].decode()
        elif e.id==b"AnimationCurve": curves[e.props[0]]=e
    link={}; cn={}
    for c in top[b"Connections"].elems:
        p=c.props
        if p[0]==b"OP" and p[1] in nodes and p[2] in models: cn[p[1]]=(models[p[2]][0],p[3].decode())
    for c in top[b"Connections"].elems:
        p=c.props
        if p[0]==b"OP" and p[1] in curves and p[2] in cn: link[(*cn[p[2]],"XYZ".index(p[3].decode()[-1]))]=curves[p[1]]
    return root,ver,{v[0]:v[1] for v in models.values()},link

def euler(m):
    """XYZ (R = Rz Ry Rx) degrees."""
    y=np.arcsin(np.clip(-m[2,0],-1,1)); return np.degrees([np.arctan2(m[2,1],m[2,2]),y,np.arctan2(m[1,0],m[0,0])])
def uneuler(e): return rot((0,0,1),e[2])@rot((0,1,0),e[1])@rot((1,0,0),e[0])
F2U=np.diag([-1.,1.,1.])                                 # FBX <-> Unity mirror, for vectors and for any frame

def clip_locals(path):
    root,ver,props,link=import_curves(path)
    key=lambda c,k:[x for x in c.elems if x.id==k][0].props[0]
    n=max(len(key(c,b"KeyValueFloat")) for c in link.values()); out={}
    for name,pr in props.items():
        T=np.tile(np.array(pr.get(b"Lcl Translation",(0,0,0)),float),(n,1)); E=np.tile(np.array(pr.get(b"Lcl Rotation",(0,0,0)),float),(n,1))
        for arr,k in((T,"Lcl Translation"),(E,"Lcl Rotation")):
            for a in range(3):
                c=link.get((name,k,a))
                if c is not None: arr[:,a]=np.array(key(c,b"KeyValueFloat"))
        pre=uneuler(pr.get(b"PreRotation",(0,0,0)))
        out[name]=(T,np.array([pre@uneuler(e) for e in E]))
    return n,out,props

# ================================================================================================= hands
FN=("Index","Middle","Ring","Pinky")
class Hands:
    def __init__(s,hero):
        s.h=hero; s.T={n:dofs(hero.pre[n].T@hero.local[hero.i[n]][1]@hero.post[n]) for n in hero.pre if "Hand" in n and n[-1].isdigit()}
    def pose(s,side,g):
        """g: finger -> (mcp, pip, dip, spread) flexion in degrees from the open hand; Thumb -> (spread, flex1, flex2, flex3). Human-local rotations."""
        o={}; sg=1 if side=="Right" else -1
        for fn,v in g.items():
            for k in(1,2,3):
                n=f"{side}Hand{fn}{k}"; t=s.T[n]
                if fn=="Thumb":
                    # spread > 0: away from the palm's edge; flex: toward the fingers
                    y,z=(t[1]+sg*v[0],np.clip(t[2]*sg+v[1],-20,45)*sg) if k==1 else (0,np.clip(t[2]*sg+v[k],-40,35)*sg)
                    m=from_dofs(0,y,z)
                else:
                    y=np.clip(t[1]+sg*v[3],-20,20) if k==1 else 0
                    m=from_dofs(0,y,np.clip(t[2]*sg-v[k-1],-50 if k==1 else -45,50 if k==1 else 45)*sg)
                o[n]=s.h.pre[n]@m@s.h.post[n].T
        return o
RAD={"Index":.0085,"Middle":.0088,"Ring":.0082,"Pinky":.0072,"Thumb":.0100}
def sd_box(p,h,r):
    q=np.abs(p)-(np.array(h)-r); return np.linalg.norm(np.maximum(q,0),axis=-1)+np.minimum(q.max(-1),0)-r
def sd_spoon(p):
    y=np.clip(p[...,1],-.150,-.02); d=p.copy(); d[...,1]-=y; return np.linalg.norm(d,axis=-1)-.0042
def sd_bread(p): return sd_box(p,(.036,.055,.021),.019)
def sd_mug(p):
    r=np.linalg.norm(p[...,:2],axis=-1)-.037; z=np.abs(p[...,2]-.050)-.050
    q=np.stack([r,z],-1); return np.linalg.norm(np.maximum(q,0),axis=-1)+np.minimum(q.max(-1),0)
def sd_bowl(p):
    z=np.clip(p[...,2],0,.062); R=.040+(.076-.040)*np.clip(z/.055,0,1)**.8
    r=(np.linalg.norm(p[...,:2],axis=-1)-R)*.85; zz=np.abs(p[...,2]-.031)-.031
    q=np.stack([r,zz],-1); return np.linalg.norm(np.maximum(q,0),axis=-1)+np.minimum(q.max(-1),0)
def sd_none(p): return np.full(p.shape[:-1],1.)
SD={"spoon":sd_spoon,"bread":sd_bread,"mug":sd_mug,"bowl":sd_bowl,"none":sd_none}
def joints(hero,hd,tips,side,g):
    """Finger joints in the hand's own frame (Blender bone convention)."""
    loc=hd.pose(side,g); out={}
    for f in g:
        p,r=np.zeros(3),np.eye(3); pts=[]
        for k in(1,2,3):
            n=f"{side}Hand{f}{k}"; lp=hero.local[hero.i[n]][0]; p=p+r@lp; r=r@loc[n]; pts.append(p)
        pts.append(p+r@(FLIP@np.array(tips[f"{side}Hand{f}"]))); out[f]=np.array([FLIP@q for q in pts])
    return out
def fit(hero,hd,tips,side,g,mesh,o,L,want=None,reg=2e-7,table=None,quiet=False):
    """want: finger -> weight of the pad contact (default 1). Returns the fitted flexions."""
    sd=SD[mesh]; out={}
    for f in g:
        w=(want or {}).get(f,1.0); r=RAD[f]
        def cost(v):
            J=joints(hero,hd,tips,side,{f:v})[f]; s=np.concatenate([J[k]+(J[k+1]-J[k])*np.linspace(0,1,6)[:,None] for k in range(3)])
            d=sd((s-o)@L)
            if table is not None:                            # a plane (unit normal, offset) in the hand's frame, also an obstacle
                q=s@table[0]+table[1]; d=np.minimum(d,q)
            pad=d[13:18]-r*np.array([1,1,1,.95,.8])
            c=w*np.min(np.abs(pad))**2+w*.3*np.mean(pad**2)+6*np.sum(np.maximum(0,r*.92-d[2:])**2)
            return c+reg*np.sum((np.array(v)-np.array(g[f]))**2)*(1 if f!="Thumb" else .6)
        v=np.array(g[f],float); lo,hi=(np.array([-10,-10,-10,-12]),np.array([80,82,75,14])) if f!="Thumb" else (np.array([-15,-25,-10,-10]),np.array([35,30,52,50]))
        best=cost(v)
        for step in(16,8,4,2,1):
            go=True
            while go:
                go=False
                for k in range(4):
                    for sg in(1,-1):
                        u=v.copy(); u[k]=np.clip(u[k]+sg*step,lo[k],hi[k]); c=cost(u)
                        if c<best-1e-12: v,best,go=u,c,True
        out[f]=[round(float(x),1) for x in v]
        J=joints(hero,hd,tips,side,{f:out[f]})[f]; s=np.concatenate([J[k]+(J[k+1]-J[k])*np.linspace(0,1,6)[:,None] for k in range(3)]); d=(np.minimum(sd((s-o)@L),s@table[0]+table[1]) if table is not None else sd((s-o)@L))-r
        if not quiet: print(f"  {mesh} {f}: {out[f]} pad gap {d[13:18].min()*1000:.1f} mm, deepest {d[2:].min()*1000:.1f} mm")
    return out

# ---------------------------------------------------------------------------------------------------------- tracks
def pchip(keys,T,n):
    """Periodic monotone cubic through (t, value) keys: eases at every extremum, no overshoot."""
    k=sorted(((t%T,np.atleast_1d(np.array(v,float))) for t,v in keys),key=lambda q:q[0]); t=np.array([a for a,_ in k]); v=np.array([b for _,b in k]); m=len(t)
    if m==1: return np.tile(v[0],(n,1))
    h=np.diff(np.append(t,t[0]+T))[:,None]; d=(np.roll(v,-1,0)-v)/h; dp=np.roll(d,1,0); hp=np.roll(h,1,0)
    w1,w2=2*h+hp,h+2*hp
    with np.errstate(divide="ignore",invalid="ignore"): s=np.where(dp*d>0,(w1+w2)/(w1/np.where(dp==0,1,dp)+w2/np.where(d==0,1,d)),0.0)
    s2=np.roll(s,-1,0); v2=np.roll(v,-1,0); out=np.zeros((n,v.shape[1]))
    for i in range(n):
        x=i*T/n; x=x+T if x<t[0] else x; j=int(np.searchsorted(t,x,side="right")-1); u=(x-t[j])/h[j]
        out[i]=(1+2*u)*(1-u)**2*v[j]+u*(1-u)**2*h[j]*s[j]+u*u*(3-2*u)*v2[j]+u*u*(u-1)*h[j]*s2[j]
    return out
def smooth(a,sig):
    n=len(a); r=int(4*sig)+1; g=np.exp(-.5*(np.arange(-r,r+1)/sig)**2); g/=g.sum()
    return sum(g[k+r]*np.roll(a,k,0) for k in range(-r,r+1))
def drift(n,seed,amp,ks=(2,3,5,7)):
    q=np.random.RandomState(seed); t=np.arange(n)/n*2*np.pi; amp=np.atleast_1d(amp)
    return np.stack([a*sum(np.sin(k*t+q.rand()*6.28)/k**.5 for k in ks)/1.6 for a in amp],1)
def quats(ms):
    q=[m2q(m) for m in ms]
    for i in range(1,len(q)): q[i]=q[i] if q[i]@q[i-1]>=0 else -q[i]
    return q
# ---------------------------------------------------------------------------------------------------------- solver
class Rig:
    def __init__(s):
        s.av=Avatar(H+"models/base hero v2/BaseHeroV2Avatar.asset"); s.hero=hero_human(s.av); s.xb=xbot_human(H+"Animations/Idle.fbx.meta",s.av,s.hero); s.hands=Hands(s.hero)
        s.G=GRIPS; s.tips=TIPS
        n,L,s.props=clip_locals(H+BASE_CLIP); s.base=[]
        for f in range(n):
            loc={k:F2U@v[1][f]@F2U for k,v in L.items() if k!="Hips"}; s.base.append(retarget(s.xb,s.hero,loc,F2U@L["Hips"][0][f]/100,F2U@L["Hips"][1][f]@F2U))
        s.nb=n-1
        h=s.hero
        s.arm={}
        for sd in("Left","Right"):
            F=sd+"ForeArm"; Z=h.TR[sd+"Arm"]@h.pre[F]; d=dofs(Z.T@h.TR[F]@h.post[F]); hinge=Z[:,2]      # the elbow only bends about this axis
            R0=Z@from_dofs(d[0],0,d[2])@h.post[F].T; uT=nrm(h.TP[F]-h.TP[sd+"Arm"]); fT=nrm(R0@h.local[h.i[sd+"Hand"]][0])
            s.arm[sd]=(uT,fT,hinge,R0,np.linalg.norm(h.TP[sd+"ForeArm"]-h.TP[sd+"Arm"]),np.linalg.norm(h.TP[sd+"Hand"]-h.TP[sd+"ForeArm"]))
    def basepose(s,u):
        """Base sit pose at loop phase u (blend of two frames)."""
        x=(u%1)*s.nb; i=int(x); a=x-i; A,B=s.base[i],s.base[(i+1)%s.nb]
        def mix(p,q):
            c,d=m2q(p),m2q(q); d=d if c@d>=0 else -d; return q2m(*(c*(1-a)+d*a))
        return {k:mix(A[0][k],B[0][k]) for k in A[0]},A[1]*(1-a)+B[1]*a,mix(A[2],B[2])
    def bend(s,loc,hp,hr,parts):
        """parts: bone -> world rotation (Blender axes) added on top of the base pose of that bone."""
        P,R=s.hero.fk(loc,hp,hr); loc=dict(loc)
        for b,q in parts.items():
            p=s.hero.parent[s.hero.i[b]]; loc[b]=R[p].T@(M_U.T@q@M_U)@R[b]
        return loc
    def ik(s,loc,hp,hr,side,wrist,Rw,hint):
        """Two-bone arm; wrist / Rw in Blender axes (Rw = hand frame, Blender bone convention), hint = where the elbow points."""
        h=s.hero; P,R=h.fk(loc,hp,hr); S=P[side+"Arm"]; W=M_U.T@wrist; e=M_U.T@np.asarray(hint,float); uT,fT,hinge,R0,a,b=s.arm[side]
        d=W-S; D=np.linalg.norm(d); over=max(0,D-(a+b)*.995); D=min(D,(a+b)*.995); n=nrm(d); W=S+n*D
        ca=(a*a+D*D-b*b)/(2*a*D); p=nrm(e-n*(e@n)); E=S+a*(n*ca+p*np.sqrt(1-ca*ca)); u=nrm(E-S); f=nrm(W-E)
        # elbow angle on the human hinge: the turn t with angle(uT, rot(hinge,t) fT) = angle(u, f)
        A=uT@(fT-hinge*(hinge@fT)); B=uT@np.cross(hinge,fT); C=u@f-(uT@hinge)*(hinge@fT); m=np.hypot(A,B); al=np.arccos(np.clip(C/m,-1,1)); ph=np.arctan2(B,A)
        t=[wrap(np.degrees(ph+al)),wrap(np.degrees(ph-al))]; sg=1 if side=="Left" else -1    # flexion brings the hand forward
        t=max(t,key=lambda x:sg*x)
        f1=rot(hinge,t)@fT; fr=lambda x,y:(lambda z:np.column_stack([x,nrm(np.cross(z,x)),z]))(nrm(np.cross(x,y)))
        Da=fr(u,f)@fr(uT,f1).T; Df=Da@rot(hinge,t); Rh=M_U.T@Rw@FLIP; loc=dict(loc)
        Rs=R[side+"Shoulder"]; Ra=Da@h.TR[side+"Arm"]; Rf=Df@R0
        loc[side+"Arm"]=Rs.T@Ra; loc[side+"ForeArm"]=Ra.T@Rf; loc[side+"Hand"]=Rf.T@Rh
        # half the hand's twist on the forearm (Unity's foreArmTwist 0.5)
        q=h.pre[side+"Hand"].T@loc[side+"Hand"]@h.post[side+"Hand"]; tw=twist_x(q)
        X=h.post[side+"ForeArm"]@from_dofs(tw/2,0,0)@h.post[side+"ForeArm"].T; loc[side+"ForeArm"]=loc[side+"ForeArm"]@X; loc[side+"Hand"]=(Rf@X).T@Rh
        return loc,dict(over=over,elbow=M_U@E,twist=tw)
def handframe(side,F,P):
    """Blender hand-bone frame from the finger direction and the palm's direction."""
    Y=nrm(np.array(F,float)); Z=np.array(P,float); Z=nrm(Z-Y*(Z@Y)); return np.column_stack([np.cross(Y,Z),Y,Z])
def key2hand(k,grip):
    if "hand" in k: return np.array(k["hand"],float),handframe("",k["F"],k["P"])
    R=frame(k["y"],k["z"]); return prop2hand(np.array(k["prop"],float),R,grip)
def prop2hand(p,R,g):
    L=frame(g["y"],g["z"]); Rh=R@L.T; return p-Rh@np.array(g["o"]),Rh
def hand2prop(w,Rh,g): return w+Rh@np.array(g["o"]),Rh@frame(g["y"],g["z"])

def solve(rig,c):
    T=c["seconds"]; n=int(round(T*FPS)); G=rig.G; g=G[c["grip"]]
    tr=lambda k,d,sg=2.5,lag=0: smooth(pchip([(t+lag,v) for t,v in c["tracks"].get(k,[(0,d)])],T,n),sg)
    chew=tr("chew",0,5)[:,0]; tt=np.arange(n)/n
    cyc=round(T*c.get("chew_hz",1.45)); ch=np.sin(2*np.pi*cyc*tt)+.35*np.sin(2*np.pi*2*cyc*tt+.8); br=np.sin(2*np.pi*c["breaths"]*tt-1.2)
    sp=tr("spine",(0,0,0),4)+drift(n,c["seed"],(.5,.5,.4)); sp[:,0]-=.7*br
    hd=tr("head",(0,0,0),3)+drift(n,c["seed"]+1,(.7,.9,.6),(2,3,5,8)); hd[:,0]+=.55*chew*ch; hd[:,2]+=.25*chew*np.sin(2*np.pi*cyc/2*tt) if cyc%2==0 else 0
    clR=tr("clavR",(0,0),3); clL=tr("clavL",(0,0),3); clR[:,0]+=.8*br; clL[:,0]+=.8*br
    w=tr("mouth",0,1.8)[:,0]; hintR=tr("elbowR",(-.7,.1,-.7),4); hintL=tr("elbowL",(.7,.1,-.7),4)
    def handtrack(name,grip):
        ks=c[name]; fr=[key2hand(k,grip) for k in ks]; q=quats([f[1] for f in fr])
        if q[0]@q[-1]<0: q.append(-q[0]); ks=ks+[dict(ks[0],t=ks[0]["t"]+T)]; raise ValueError("quaternion wrap in "+name)
        p=smooth(pchip([(k["t"],f[0]) for k,f in zip(ks,fr)],T,n),1.8); r=smooth(pchip([(k["t"]+c.get("wristlag",.05),x) for k,x in zip(ks,q)],T,n),2.2)
        return p,[q2m(*x) for x in r]
    rp,rr=handtrack("right",g); lp,lr=handtrack("left",G.get(c.get("gripL","none"),None))
    rp=rp+drift(n,c["seed"]+2,(.0016,.0016,.0012))*(1-tr("still",0)[:,:1]); frames=[]
    mo=c["at_mouth"]; my=tr("m_y",mo["y"],2); mz=tr("m_z",mo["z"],2); moff=tr("m_off",mo["off"],2); arc=np.array(c.get("arc",(0,0,0)))
    fingR=G[c["grip"]]["fingers"]; fl=c["fitL"]; w0,R0=lp[0],lr[0]
    fingL=fit(rig.hero,rig.hands,rig.tips,"Left",fl["fingers"],fl["mesh"],R0.T@(np.array(fl.get("at",(0,0,0)),float)-w0),R0.T,table=(R0[2],w0[2]-TABLE),want=fl.get("want")); fingL.update(fl.get("set",{}))
    for i in range(n):
        loc,hp,hr=rig.basepose(i/n*c["base_cycles"]); parts={}
        for b,k in(("Spine",.34),("Spine1",.36),("Spine2",.30)): parts[b]=rot((0,1,0),k*sp[i,2])@rot((0,0,1),k*sp[i,1])@rot((1,0,0),k*sp[i,0])
        for b,k in(("Neck",.42),("Head",.58)): parts[b]=rot((0,1,0),k*hd[i,2])@rot((0,0,1),k*hd[i,1])@rot((1,0,0),k*hd[i,0])
        for sd,cl,sg in(("Right",clR[i],1),("Left",clL[i],-1)): parts[sd+"Shoulder"]=rot((0,1,0),sg*cl[0])@rot((0,0,1),sg*cl[1])
        loc=rig.bend(loc,hp,hr,parts)
        for b in("RightShoulder","LeftShoulder"):            # the two freedoms and the range the human shoulder has
            d=dofs(rig.hero.pre[b].T@loc[b]@rig.hero.post[b]); loc[b]=rig.hero.pre[b]@from_dofs(0,np.clip(d[1],-15,15),np.clip(d[2],-15,30))@rig.hero.post[b].T
        P,R=rig.hero.fk(loc,hp,hr)
        Dh=M_U@R["Head"]@rig.hero.TR["Head"].T@M_U.T; mouth=M_U@P["Head"]+Dh@MOUTH
        # the prop's pose at the mouth, carried by the head
        Rp=Dh@frame(my[i],mz[i])
        if c["grip"]=="mug":                                 # the rim's near edge rests on the lower lip
            Rp=(lambda Z,Y:np.column_stack([np.cross(nrm(Y-Z*(Y@Z)),Z),nrm(Y-Z*(Y@Z)),Z]))(Dh@nrm(mz[i]),Dh@nrm(my[i])); u=Rp[:,2]; e=Dh@np.array([0,1.,0]); e=nrm(e-u*(e@u)); pp=mouth+Dh@moff[i]-u*.100-e*.036
        else: pp=mouth+Dh@moff[i]-Rp[:,1]*mo.get("reach",0)
        mp,mr=prop2hand(pp,Rp,g); a=w[i]; q0,q1=m2q(rr[i]),m2q(mr); q1=q1 if q0@q1>=0 else -q1
        # turn the hand a little ahead of the reach on the way (wrist leads), straight blend of the position + an arc
        Rh=q2m(*nrm(q0*(1-a)+q1*a)); wp=rp[i]*(1-a)+mp*a+arc*4*a*(1-a)
        loc,dR=rig.ik(loc,hp,hr,"Right",wp,Rh,hintR[i]); loc,dL=rig.ik(loc,hp,hr,"Left",lp[i],lr[i],hintL[i])
        loc.update(rig.hands.pose("Right",fingR)); loc.update(rig.hands.pose("Left",fingL))
        po,pr=hand2prop(wp,Rh,g)
        frames.append(dict(loc=loc,hp=hp,hr=hr,mouth=mouth,prop=(po,pr),w=a,R=dR,L=dL,wrist=wp,headD=Dh))
    return frames

# ================================================================================================= stage (guides and renders)
def lathe(prof,n=28):
    v=[];f=[]
    for r,z in prof:
        for k in range(n): a=2*math.pi*k/n; v.append((r*math.cos(a),r*math.sin(a),z))
    for i in range(len(prof)-1):
        for k in range(n): f.append((i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k))
    return np.array(v),f
def bowl(): return lathe([(0.0,0),(.035,0),(.040,.006),(.062,.030),(.074,.062),(.070,.062),(.058,.032),(.036,.012),(0,.010)])
def stew(): return lathe([(0,.043),(.063,.043)])
def mug():  return lathe([(0,0),(.035,0),(.037,.01),(.036,.100),(.032,.100),(.032,.012),(0,.012)])
def spoon():
    """origin = middle of the spoon's bowl, +Y toward its tip, handle along -Y, +Z = open side."""
    st=[(-.150,.0045,.004,0),(-.13,.0065,.004,0),(-.06,.0045,.0035,0),(-.03,.0045,.0035,-.002),(-.022,.010,.003,-.004),(-.010,.018,.003,-.006),(.006,.020,.003,-.007),(.018,.014,.003,-.004),(.026,.004,.002,0)]
    v=[];f=[];n=12
    for y,w,h,z in st:
        for k in range(n): a=2*math.pi*k/n; x=w*math.cos(a); zz=h*math.sin(a); dish=(-z)*(1-(x/w)**2) if w>.008 else 0; v.append((x,y,zz-dish+ (0 if w<=.008 else 0)))
    for i in range(len(st)-1):
        for k in range(n): f.append((i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k))
    f.append(tuple(range(n))[::-1]); f.append(tuple(range((len(st)-1)*n,len(st)*n)))
    return np.array(v),f
def bread():
    """A torn heel of a loaf: origin centre, +Y the bitten end, 0.115 x 0.075 x 0.045."""
    v=[];f=[];n=16;m=9
    rng=np.random.RandomState(3)
    for i in range(m):
        t=-1+2*i/(m-1); r=(1-abs(t)**3.2)**.5 if abs(t)<1 else 0
        for k in range(n):
            a=2*math.pi*k/n; j=1+.06*rng.randn()
            v.append((.0375*r*j*np.sign(math.cos(a))*abs(math.cos(a))**.8,.0575*t,.0225*r*j*np.sign(math.sin(a))*abs(math.sin(a))**.8))
    for i in range(m-1):
        for k in range(n): f.append((i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k))
    return np.array(v),f
class Stage:
    def __init__(s,hero,table_z=.79,table_y=-.30,bench=.47,res=(520,520),floor=0.0,clothes=None):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        s.hero=hero; sc=s.sc=bpy.context.scene
        bpy.ops.import_scene.fbx(filepath=H+"models/base hero v2/base hero v2.fbx")
        s.arm=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]
        s.arm.scale=(1,1,1); s.arm.matrix_world=Matrix.Rotation(math.pi/2,4,'X')     # bones in metres
        body=[o for o in bpy.data.objects if o.type=='MESH'][0]
        bpy.ops.import_scene.fbx(filepath=H+"models/heads/WorkerATalking/Head_WorkerATalking.fbx")
        head=[o for o in bpy.data.objects if o.type=='MESH' and o is not body][0]
        for o in (body,head):
            o.parent=None; o.matrix_world=Matrix.Rotation(math.pi/2,4,'X')
            for m in o.modifiers:
                if m.type=='ARMATURE': m.object=s.arm
        for a in [o for o in bpy.data.objects if o.type=='ARMATURE' and o is not s.arm]: bpy.data.objects.remove(a)
        s.body,s.head=body,head
        def tex(o,path):
            import os
            m=bpy.data.materials.new(o.name+"_t"); m.use_nodes=True; nt=m.node_tree; b=nt.nodes["Principled BSDF"]
            t=nt.nodes.new("ShaderNodeTexImage"); t.image=bpy.data.images.load(path); nt.links.new(t.outputs[0],b.inputs[0]); nt.nodes.active=t
            for i in range(len(o.data.materials)): o.data.materials[i]=m
        import glob
        tex(body,H+"models/base hero v2/T_BaseHeroV2_BaseColor.png")
        g=[f for f in glob.glob(H+"models/heads/WorkerATalking/*.png") if "BaseColor" in f or "_Base" in f] or glob.glob(H+"models/heads/WorkerATalking/*.png")
        tex(head,g[0])
        for o in (body,head):
            for p in o.data.polygons: p.use_smooth=True
        s.mats={}
        def box(n,lo,hi,c):
            me=bpy.data.meshes.new(n); v=[(x,y,z) for x in(lo[0],hi[0]) for y in(lo[1],hi[1]) for z in(lo[2],hi[2])]
            me.from_pydata(v,[],[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]); o=bpy.data.objects.new(n,me); sc.collection.objects.link(o); s.colour(o,c); return o
        box("table",(-.6,table_y-.76,table_z-.045),(.6,table_y,table_z),(.36,.25,.15))
        box("bench",(-.6,-.13,bench-.04),(.6,.13,bench),(.33,.23,.14))
        box("floor",(-1.2,-1.3,floor-.02),(1.2,.7,floor),(.30,.28,.25))
        s.props=[]
        cam=bpy.data.objects.new("cam",bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera=cam; s.cam=cam
        cam.data.type='PERSP'; cam.data.lens=60; sc.render.resolution_x,sc.render.resolution_y=res
        sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='TEXTURE'; sh.show_cavity=True; sh.cavity_type='BOTH'; sh.show_shadows=True
        sc.world=bpy.data.worlds.new("w"); sc.view_settings.view_transform='Standard'; sc.view_settings.exposure=1.1
        sc.render.image_settings.file_format='PNG'
    def colour(s,o,c):
        m=bpy.data.materials.new(o.name); m.use_nodes=True; m.diffuse_color=(*c,1); nt=m.node_tree
        im=bpy.data.images.new(o.name,4,4); im.pixels[:]=[*[x**(1/2.2) if False else x for x in c],1]*16; t=nt.nodes.new("ShaderNodeTexImage"); t.image=im; nt.nodes.active=t; o.data.materials.append(m)
        if not o.data.uv_layers: o.data.uv_layers.new()
    def mesh(s,name,verts,faces,c,smooth=True):
        me=bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts],[],faces); o=bpy.data.objects.new(name,me); s.sc.collection.objects.link(o); s.colour(o,c)
        if smooth:
            for p in me.polygons: p.use_smooth=True
        s.props.append(o); return o
    def pose(s,P,R):
        """P, R in Unity character space."""
        aw=np.array(s.arm.matrix_world.to_3x3()); W={}
        for b in s.arm.data.bones:
            n=b.name.split(":")[-1]; rest=np.array(b.matrix_local); pb=s.arm.pose.bones[b.name]
            if n in R:
                m=np.eye(4); m[:3,:3]=aw.T@M_U@R[n]@FLIP; m[:3,3]=aw.T@M_U@P[n]
            else: m=W[b.parent.name]@np.linalg.inv(np.array(b.parent.matrix_local))@rest
            W[b.name]=m
            loc=np.linalg.inv(rest)@m if b.parent is None else np.linalg.inv(np.linalg.inv(np.array(b.parent.matrix_local))@rest)@np.linalg.inv(W[b.parent.name])@m
            pb.matrix_basis=Matrix(loc.tolist())
        bpy.context.view_layer.update()
    def verts(s,o):
        dg=bpy.context.evaluated_depsgraph_get(); e=o.evaluated_get(dg); me=e.to_mesh(); v=np.empty(len(me.vertices)*3); me.vertices.foreach_get("co",v); e.to_mesh_clear()
        v=v.reshape(-1,3); m=np.array(o.matrix_world); return v@m[:3,:3].T+m[:3,3]
    def shot(s,path,frm,to,lens=60):
        s.cam.data.lens=lens; s.cam.location=frm; s.cam.rotation_euler=(Vector(to)-Vector(frm)).to_track_quat('-Z','Y').to_euler(); s.sc.render.filepath=path; bpy.ops.render.render(write_still=True)
VIEWS={"front":((0,-2.6,1.35),(0,-.25,.93)),"side":((-2.6,-.45,1.1),(0,-.33,.90)),"tq":((-1.25,-2.0,1.65),(0,-.33,.92)),"left":((2.6,-.45,1.1),(0,-.33,.90)),"tql":((1.25,-2.0,1.65),(0,-.33,.92)),"top":((0,-.45,3.2),(0,-.40,.8)),"back":((-1.2,1.9,1.7),(0,-.25,.95)),"full":((-1.9,-2.2,1.5),(0,-.25,.72))}
def sheet(files,cols,out):
    """Tile PNGs (same size)."""
    ims=[]
    for f in files:
        i=bpy.data.images.load(f,check_existing=False); w,h=i.size; a=np.empty(w*h*4,np.float32); i.pixels.foreach_get(a); ims.append(a.reshape(h,w,4)); bpy.data.images.remove(i)
    rows=math.ceil(len(ims)/cols); o=np.ones((rows*h,cols*w,4),np.float32)
    for k,a in enumerate(ims):
        r,c=divmod(k,cols); o[(rows-1-r)*h:(rows-r)*h,c*w:(c+1)*w]=a
    im=bpy.data.images.new("sheet",cols*w,rows*h); im.pixels.foreach_set(o.ravel()); im.filepath_raw=out; im.file_format='PNG'; im.save()

# ================================================================================================= FBX
ADD=dict(B="bool",C="char",Z="int8",Y="int16",I="int32",L="int64",F="float32",D="float64",R="bytes",S="string",i="int32_array",l="int64_array",f="float32_array",d="float64_array",b="bool_array",c="byte_array")
def write_fbx(rig,frames,path):
    """The hero poses back on the X Bot clip skeleton, into a copy of the base clip."""
    from io_scene_fbx import encode_bin
    root,ver,props,link=import_curves(H+BASE_CLIP); n=len(frames)+1; E={}; T=np.zeros((n,3))
    for f in range(n):
        q=frames[f%len(frames)]; loc,hp,hr=retarget(rig.hero,rig.xb,q["loc"],q["hp"],q["hr"]); T[f]=F2U@hp*100
        for b,m in {**loc,"Hips":hr}.items():
            e=euler(uneuler(props[b].get(b"PreRotation",(0,0,0))).T@F2U@m@F2U); p=E.setdefault(b,[])
            if p:                                            # nearest equivalent of the previous frame
                alt=np.array([e[0]+180,180-e[1],e[2]+180]); e=min((c+360*np.round((p[-1]-c)/360) for c in(e,alt)),key=lambda c:np.abs(c-p[-1]).sum())
            p.append(e)
    sub=lambda e,k:[x for x in e.elems if x.id==k][0]
    ref=max(link.values(),key=lambda c:len(sub(c,b"KeyTime").props[0])); t=sub(ref,b"KeyTime").props[0]; t0=int(t[0]); dt=(int(t[-1])-t0)/(len(t)-1)
    times=np.array([t0+round(k*dt) for k in range(n)],np.int64); new={}
    for (b,k,a),c in link.items():
        if k=="Lcl Rotation" and b in E: new[id(c)]=np.array(E[b])[:,a]
        elif k=="Lcl Translation" and b=="Hips": new[id(c)]=T[:,a]
    miss=[(b,a) for b in E for a in range(3) if (b,"Lcl Rotation",a) not in link]; assert not miss,("bones without a curve",miss)
    def conv(e):
        o=encode_bin.FBXElem(e.id); v=list(e.props); ty=list(e.props_type)
        for x,y in zip(v,ty): getattr(o,"add_"+ADD[chr(y) if isinstance(y,int) else y])(x)
        for c in e.elems:
            if c is not None: o.elems.append(conv(c))
        return o
    curves={id(c):k for k,c in link.items()}
    def edit(e):
        if e.id==b"AnimationCurve" and id(e) in curves:
            vals=new.get(id(e)); m=n if vals is not None else 1
            if vals is None: vals=np.array([sub(e,b"KeyValueFloat").props[0][0]])
            import array; from io_scene_fbx.data_types import ARRAY_INT32, ARRAY_INT64
            for k,v in((b"Default",[float(vals[0])]),(b"KeyTime",[array.array(ARRAY_INT64,times[:m].tolist())]),(b"KeyValueFloat",[array.array("f",[float(x) for x in vals])]),(b"KeyAttrFlags",[sub(e,b"KeyAttrFlags").props[0][:1]]),(b"KeyAttrDataFloat",[sub(e,b"KeyAttrDataFloat").props[0][:4]]),(b"KeyAttrRefCount",[array.array(ARRAY_INT32,[m])])): sub(e,k).props[:]=v
        for c in e.elems:
            if c is None: continue
            if c.id==b"P" and c.props and c.props[0] in(b"LocalStop",b"ReferenceStop",b"TimeSpanStop"): c.props[-1]=int(times[-1])
            if c.id in(b"LocalTime",b"ReferenceTime"): c.props[-1]=int(times[-1])
            edit(c)
    edit(root); encode_bin.write(path,conv(root),ver)

def read_back(rig,path):
    """Muscle-space poses on the hero of a written clip: what the game plays."""
    n,L,_=clip_locals(path); out=[]
    for f in range(n):
        loc={k:F2U@v[1][f]@F2U for k,v in L.items() if k!="Hips"}; o,p,r=retarget(rig.xb,rig.hero,loc,F2U@L["Hips"][0][f]/100,F2U@L["Hips"][1][f]@F2U)
        P,R=rig.hero.fk(o,p,r); out.append((P,R))
    return out

def unity(g):
    """Hand-local prop pose in Unity: position, quaternion (x, y, z, w), Euler (Unity's Z, X, Y order). Prop +Z = y axis of the grip, +Y = its z axis."""
    B=frame(g["y"],g["z"]); p=F2U@np.array(g["o"]); f,u=F2U@B[:,1],F2U@B[:,2]; m=np.column_stack([np.cross(u,f),u,f])
    x=np.arcsin(np.clip(-m[1,2],-1,1)); yz=(0,np.arctan2(-m[0,1],m[0,0])) if abs(m[1,2])>.9999 else (np.arctan2(m[0,2],m[2,2]),np.arctan2(m[1,0],m[1,1]))
    return p,m2q(m),np.degrees([x,*yz])

def checks(rig,c,fr,back,st):
    n=len(fr); P0,R0=back[0]; Pn,Rn=back[-1]; ang=lambda a,b:np.degrees(np.arccos(np.clip((np.trace(a.T@b)-1)/2,-1,1)))
    print(f"  loop: last - first frame {max(np.linalg.norm(P0[b]-Pn[b]) for b in P0)*1000:.3f} mm, {max(ang(R0[b],Rn[b]) for b in R0):.3f} deg")
    sol=[rig.hero.fk(f["loc"],f["hp"],f["hr"]) for f in fr]
    for b in("Hips","LeftFoot","RightFoot","Head","LeftHand","RightHand"):
        e=max(np.linalg.norm(back[i][0][b]-sol[i][0][b]) for i in range(n)); q=np.array([M_U@back[i][0][b] for i in range(n)]); print(f"  {b:10s} written vs solved {e*1000:.2f} mm {max(ang(back[i][1][b],sol[i][1][b]) for i in range(n)):.2f} deg; travel over the clip {np.ptp(q,0).max()*1000:.1f} mm")
    W=np.array([M_U@back[i][0]["RightHand"] for i in range(n)]); v=np.linalg.norm(np.roll(W,-1,0)-W,axis=1)*FPS; print(f"  right wrist: top speed {v.max():.2f} m/s, biggest frame-to-frame speed change {np.abs(np.roll(v,-1)-v).max():.3f} m/s")
    vg={g.index:g.name.split(":")[-1] for g in st.body.vertex_groups}; own=np.array([vg[max(v.groups,key=lambda g:g.weight).group] if v.groups else "" for v in st.body.data.vertices])
    mask={s:np.array([o.startswith(s) and ("Hand" in o or "ForeArm" in o) for o in own]) for s in("Left","Right")}; low={"Left":(9,0),"Right":(9,0)}; thigh=9
    hand=np.array(["Hand" in o for o in own]); leg=np.array([("UpLeg" in o or o.endswith("Leg")) for o in own]); mouth=[]
    for i in range(0,n,3):
        P,R=back[i]; st.pose(P,R); b=st.verts(st.body)
        for s in low:
            q=b[mask[s]]; q=q[q[:,1]<EDGE-.01]
            if len(q): low[s]=min(low[s],((q[:,2].min()-TABLE)*1000,round(i/FPS,2)))
        thigh=min(thigh,b[hand][:,2].min()-b[leg][:,2].max())
        if fr[i]["w"]>.995: mouth.append((i/FPS,fr[i]))
    print("  lowest forearm / hand skin against the table top, mm (time):",low,f"; hands stay {thigh*1000:.0f} mm above the highest leg point")
    g=rig.G[c["grip"]]; best=[]
    for t,f in mouth:
        P,R=back[int(round(t*FPS))]; w=M_U@P["RightHand"]; Rh=M_U@R["RightHand"]@FLIP; p,r=hand2prop(w,Rh,g); m=f["mouth"]
        if c["grip"]=="mug": z=r[:,2]; e=(m-p)@z; near=abs(np.linalg.norm((m-p)-z*e)-.037)+0; d=math.hypot(near,e-.100)
        elif c["grip"]=="bread": d=abs(np.linalg.norm(m-(p+r[:,1]*.045)))
        else: d=np.linalg.norm(m-p)
        best.append((t,d*1000))
    if best: print(f"  prop to lips while it is at the mouth: {min(d for _,d in best):.0f} - {max(d for _,d in best):.0f} mm; at {sorted({round(t) for t,_ in best})} s")

def render(rig,c,key,fr,back,out,st,views=("front","side","tq"),count=12,cols=6):
    PM=dict(spoon=spoon,bread=bread,mug=mug); gp=rig.G[c["grip"]]; prop=st.mesh("prop",*PM[gp["mesh"]](),(.62,.45,.24) if gp["mesh"]!="bread" else (.60,.40,.18)); extra=[]
    if key=="bowl":
        for nm,m,col in(("bowl",bowl(),(.45,.30,.17)),("stew",stew(),(.42,.22,.08))): o=st.mesh(nm,*m,col); o.location=tuple(BOWL); extra.append(o)
    n=len(fr); times=c.get("sheet") or [k*c["seconds"]/count for k in range(count)]; tmp=os.path.join(out,"frames"); os.makedirs(tmp,exist_ok=True)
    for v in views:
        fs=[]
        for k,t in enumerate(times):
            P,R=back[int(round(t*FPS))%n]; st.pose(P,R); p,r=hand2prop(M_U@P["RightHand"],M_U@R["RightHand"]@FLIP,gp)
            prop.matrix_world=Matrix([[*r[j],p[j]] for j in range(3)]+[[0,0,0,1]]); q=os.path.join(tmp,f"{key}_{v}_{k:02d}.png"); st.shot(q,*VIEWS[v],70); fs.append(q)
        sheet(fs,cols,os.path.join(out,f"{c['name']} - {v}.png"))
    for o in [prop,*extra]: bpy.data.objects.remove(o)

def main():
    a=argparse.ArgumentParser(); a.add_argument("--out",required=True); a.add_argument("--clips",default="bowl,bread,mug"); a.add_argument("--render",action="store_true"); a.add_argument("--check",action="store_true")
    a=a.parse_args(sys.argv[sys.argv.index("--")+1:]); os.makedirs(a.out,exist_ok=True); np.set_printoptions(precision=4,suppress=True); rig=Rig(); st=None
    print("props in the RightHand bone:")
    for k,g in GRIPS.items():
        p,q,e=unity(g); B=frame(g["y"],g["z"]); print(f"  {k}: Unity (prop +Z = {'tip' if k=='spoon' else 'bitten end' if k=='bread' else 'toward the fingertips'}, +Y = {'open side' if k=='spoon' else 'up'}) position {p} rotation {q} euler {e}; Blender (same with +Y, +Z) position {np.array(g['o'])} quaternion wxyz {m2q(B)[[3,0,1,2]]}")
    print("bowl on the table, from the character's root, Unity:",np.array([-BOWL[0],BOWL[2],-BOWL[1]]))
    for k in a.clips.split(","):
        c=CLIPS[k]; fr=solve(rig,c); path=os.path.join(a.out,c["name"]+".fbx"); write_fbx(rig,fr,path); back=read_back(rig,path); print(f"{c['name']}: {len(back)} frames at {FPS} fps, {(len(back)-1)/FPS:.2f} s -> {path}")
        if a.render or a.check:
            st=st or Stage(rig.hero,table_z=TABLE,table_y=EDGE,res=(420,420)); checks(rig,c,fr,back,st)
        if a.render: render(rig,c,k,fr,back,a.out,st)

if __name__=="__main__": main()
