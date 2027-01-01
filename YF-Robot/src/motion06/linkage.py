def elbow_level(T,s,W,z,exact=False):
    a,b,p=skel[side('upper',s)];S=T[p]@a
    u=b-a;v=Dg(side('hand',s))-b
    d=W-S;n=d.normalized()
    along=(u.length_squared-v.length_squared+d.length_squared)/(2*d.length)
    C=S+along*n;rad=sqrt(max(0,u.length_squared-along**2))
    up=(Z-n*n.z).normalized();out=Z.cross(n).normalized()*s
    h=clamp((z-C.z)/up.z,-rad,rad)
    pole=up*h+out*sqrt(max(0,rad**2-h**2))
    if exact:
        x=(.365*s-C.x)
        p=V((1,0,0))-n*n.x;p.normalize()
        q=n.cross(p)
        h=clamp(x/p.x,-rad,rad)
        a1=h*p+q*sqrt(max(0,rad**2-h**2))
        a2=h*p-q*sqrt(max(0,rad**2-h**2))
        pole=min([a1,a2],key=lambda p:abs(C.z+p.z-z))
    return ik(T,s,W,pole)
def close_hand(T,s,thumb,outer=.73,fold=0,small=0,converge=1):
    fingers(T,s,(0,0,0,outer),thumb,1,converge)
    for d in ('index','middle','outer'):
        for k0 in ('01','02','03'):
            k=side(d+'.'+k0,s)
            ang=fold if d!='outer' and k0=='01' else small if d=='outer' and k0=='02' else .0
            R=rot4(relative(T,k))
            if k0=='01' and ang!=0:
                R=R@ry(s*ang)
            elif ang!=0:R=ry(s*ang)@R
            if k0=='01' or ang!=0:
                old=T[k].copy()
                chain(T,k,R)
                delta=T[k]@old.inverted()
                for j in range(int(k0)+1,4):
                    nextk=side(d+'.0'+str(j),s)
                    T[nextk]=delta@T[nextk]
    return T

def forming(a=.085,b=.071,d=.498,dy=.037,z=1.407,tilt=8,al=33,ar=42,sw=12,el=1.36,er=1.38,fl=26,fr=38,cl=(-46,23,19),cr=(-43,24,24),small=22,fan=1.86,dx=0):
    T,_=solve('squat',0)
    for s in (1,-1):
        w=V((a*s+dx,-d+s*dy/2,z-b*s))
        elbow_level(T,s,w,el if s>0 else er)
        orient(T,side('hand',s),ry(-tilt)@rz(-s*sw)@rx(al if s==1 else -ar)@rz(90)@rx(180 if s==1 else 0))
        close_hand(T,s,cl if s>0 else cr,.707,(-fl if s==1 else fr),small,fan)
    return drives(T)

"""Constrained shoulder fit. The coupler rotates in pitch, the upper arm can
also roll about the bearing. This keeps the housing out of the chest."""
def coax(T,s,W,branch=1):
    k=side('upper',s);a,b,p=skel[k];u=b-a;v=Dg(side('hand',s))-b
    Q=T[p]
    w=Q.inverted()@W-a
    r=math.hypot(w.y,w.z)
    A=u.y*u.y+u.z*u.z
    B=v.length_squared-(w.x-u.x)**2
    l=(A-B+r*r)/(2*r)
    if A-l*l<-.000001 or B<0:raise ValueError(('not coaxial',s,A-l*l,B))
    h=branch*sqrt(max(0,A-l*l))
    d=V((u.x,(l*w.y-h*w.z)/r,(l*w.z+h*w.y)/r))
    pole=Q.to_3x3()@d
    return ik(T,s,W,pole)
def lock_basis():
    T0=forming(a=.078,b=.061,d=.498,z=1.407,tilt=7,al=38,ar=48,fl=27,fr=36,sw=16,dy=.049034625)
    for k in list(T0):
        if k.startswith(('thumb.','index.','middle.','outer.','hand.')):
            T0[k]=shift((0,.498,-1.407))@T0[k]
        else:del T0[k]
    return T0
