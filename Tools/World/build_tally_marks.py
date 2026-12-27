"""Draws the camp districts' limewash marks (docs/World/Areas/area-001/camp-districts.md) as brushed strokes.

python Tools/World/build_tally_marks.py Assets/_Game/Art/Environment/Camp/Marks

Writes T_Tally_<Mark>.png, 512 px, RGBA (alpha = paint left on the boards). Same files every run. Pitside's mark is a
patch with the paint scraped off. Placed by Tools/World/Place Area 1 Camp Marks from camp-marks.json.
"""
import math, random, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
S=512; UP=2; N=S*UP
def noise(rng,cells,shape):
    g=Image.fromarray((rng.random((cells[1],cells[0]))*255).astype('uint8')).resize((shape,shape),Image.BICUBIC); return np.asarray(g)/255.
def polar(cx,cy,r,a): return (cx+r*math.cos(math.radians(a)),cy+r*math.sin(math.radians(a)))
def arc(cx,cy,rx,ry,a0,a1,n=60): return [(cx+rx*math.cos(math.radians(a0+(a1-a0)*i/n)),cy+ry*math.sin(math.radians(a0+(a1-a0)*i/n))) for i in range(n+1)]
# strokes in 0..100 units: (points, width)
MARKS={
 'Shirt':[([(6,20),(50,26),(94,19)],7),([(33,25),(34,90)],9),([(67,25),(66,90)],9),([(33,89),(67,90)],9),([(33,31),(12,52)],9),([(67,31),(88,51)],9),([(12,52),(21,62)],8),([(88,51),(79,62)],8),([(21,62),(33,50)],8),([(79,62),(67,50)],8),([(42,28),(50,40),(58,28)],7)],
 'Stroke':[([(50,11),(49,50),(51,90)],15),([(12,84),(50,51),(89,17)],11)],
 'Ladder':[([(32,8),(31,50),(29,93)],9),([(68,7),(69,50),(71,92)],9)]+[([(30,y),(70,y+d)],10) for y,d in((22,1),(41,-2),(60,2),(79,-1))],
 'Wheel':[(arc(50,50,37,37,-95,262),10),([(50,14),(51,86)],8),([(14,51),(86,49)],8),([(25,25),(75,75)],7),([(75,25),(25,76)],7),(arc(50,50,4,4,0,360),9)],
 'Cup':[([(24,20),(30,82)],9),([(70,20),(64,82)],9),([(29,83),(65,82)],10),([(22,21),(72,20)],8),([(27,46),(67,46)],6),(arc(70,48,17,17,-80,85),8)],
 'Fish':[(arc(43,60,37,34,-155,-25),9),(arc(43,40,37,34,155,25),9),([(74,50),(93,31)],9),([(74,50),(93,70)],9),([(93,31),(87,50),(93,70)],7),(arc(24,47,2,2,0,360),6)],
}
BLOT=[(arc(50,50,30,30,0,360),16),(arc(50,50,18,18,0,360),20),(arc(50,50,6,6,0,360),14)]
def draw(name,seed):
    rng=np.random.default_rng(seed); r=random.Random(seed); k=N/100
    a=np.zeros((N,N))
    for pts,w in (BLOT if name=='Blot' else MARKS[name]):
        im=Image.new('L',(N,N),0); d=ImageDraw.Draw(im); P=[]
        for i in range(len(pts)-1):
            (x0,y0),(x1,y1)=pts[i],pts[i+1]; n=max(2,int(math.dist(pts[i],pts[i+1])*2)); P+=[(x0+(x1-x0)*j/n,y0+(y1-y0)*j/n) for j in range(n)]
        P.append(pts[-1]); ph=r.random()*6
        for i,(x,y) in enumerate(P):
            t=i/len(P); ww=w*k*(1.0-0.22*t+0.09*math.sin(t*9+ph)); x=(x+0.7*math.sin(t*5+ph))*k; y=(y+0.7*math.cos(t*6+ph))*k
            d.ellipse([x-ww/2,y-ww/2,x+ww/2,y+ww/2],fill=255)
        m=np.asarray(im.filter(ImageFilter.GaussianBlur(3*UP)))/255.
        a=np.maximum(a,m)
        if name!='Fish' and r.random()<0.4:      # a run of wash under the stroke
            x,y=max(P,key=lambda p:p[1]); im=Image.new('L',(N,N),0); d=ImageDraw.Draw(im); L=r.uniform(4,9)
            d.line([(x*k,y*k),(x*k+4,min(N-8,(y+L)*k))],fill=170,width=int(2*k)); a=np.maximum(a,np.asarray(im.filter(ImageFilter.GaussianBlur(3)))/255.*.8)
    edge=noise(rng,(90,90),N)*.5+noise(rng,(34,34),N)*.5
    fibre=noise(rng,(150,9),N)*.55+noise(rng,(60,5),N)*.45        # wood grain runs up the boards
    wear=noise(rng,(9,9),N)
    m=np.clip((a-.30-.38*(edge-.5))*5,0,1)
    m*=np.clip((fibre*.75+wear*.45-.22)*4.5,.10,1)*.94
    tone=226-26*noise(rng,(26,26),N)-12*fibre
    rgb=np.stack([tone,tone*.975,tone*.905],-1)
    return Image.fromarray(np.dstack([rgb,m*255]).clip(0,255).astype('uint8'),'RGBA').resize((S,S),Image.LANCZOS)
def scraped(seed):
    base=draw('Blot',seed); A=np.asarray(base).astype(float); rng=np.random.default_rng(seed+1); r=random.Random(seed)
    im=Image.new('L',(N,N),0); d=ImageDraw.Draw(im)
    for _ in range(72):
        x=r.uniform(12,80)*k0; y=r.uniform(12,88)*k0; L=r.uniform(14,34)*k0; an=math.radians(r.uniform(-28,-12))
        d.line([(x,y),(x+L*math.cos(an),y+L*math.sin(an))],fill=int(r.uniform(120,255)),width=int(r.uniform(1.6,4.2)*k0))
    s=np.asarray(im.resize((S,S),Image.LANCZOS))/255.
    A[...,3]*=(1-s)*.55; out=A.copy()
    bare=np.clip(s-.35,0,1)*.42*(noise(rng,(60,60),S)>.38)       # fresh wood under the blade
    al=A[...,3]/255.; tot=al+bare*(1-al); c=np.array([168,140,104.])
    for i in range(3): out[...,i]=np.where(tot>0,(A[...,i]*al+c[i]*bare*(1-al))/np.maximum(tot,1e-4),c[i])
    out[...,3]=tot*255
    return Image.fromarray(out.clip(0,255).astype('uint8'),'RGBA')
k0=N/100
if __name__=='__main__':
    out=Path(sys.argv[1]); out.mkdir(parents=True,exist_ok=True)
    for i,n in enumerate(MARKS): draw(n,11+i*7).save(out/f'T_Tally_{n}.png')
    scraped(39).save(out/'T_Tally_Scraped.png')
