"""YF articulated pose library. Metres, +X left, -Y forward, Z up.
Each T is an absolute transform relative to the assembled neutral armature.
"""
from collections import Counter,defaultdict
from mathutils.bvhtree import BVHTree
V=Vector
I=Matrix.Identity(4)
Z=V((0,0,1))
X=V((1,0,0))
Y=V((0,1,0))
def clamp(x,a,b): return min(b,max(a,x))
def step(t,a,b):return soft((t-a)/(b-a))
def q4(m):return m.to_quaternion().normalized()
def rot4(m):return m.to_3x3().to_4x4()
def quart(q):return q.to_matrix().to_4x4()
def mix(a,b,t):return a+(b-a)*t
def mixR(a,b,t):return quart(q4(a).slerp(q4(b),clamp(t,0,1)))
def turn(ang):return rz(ang[2])@ry(ang[1])@rx(ang[0])
def Dg(k):return skel_all[k][0]
def tail(k):return skel_all[k][1]
def pt(T,k):return T[k]@Dg(k)
def about(p,R):return shift(p)@R@shift(-p)
def chain(T,k,R):
    a,b,parent=skel_all[k]
    T[k]=(T[parent] if parent else I)@about(a,R)
def orient(T,k,R):
    p=skel_all[k][2]
    chain(T,k,rot4(T[p]).transposed()@R)
def relative(T,k):
    pa=skel_all[k][2]
    return (T[pa].inverted() if pa else I)@T[k]
def local(T,k):
    return rest_all[k].inverted()@relative(T,k)@rest_all[k]
def start_body(root=(0,0,0),pelvis=(0,0,1.048),r=I):
    return {'root':shift(root),'hips':shift(pelvis)@r@shift(-Dg('hips'))}
def default_hands(T):
    for k in handles:T[k]=T[skel_all[k][2]].copy()
    return T
def fingers(T,s,curl=(.1,.12,.16,.2),thumb=None,fade=1,converge=0):
    for d,angles in dig._angles(curl):
        axis=dig._axis(d,s)
        if d=='thumb' and thumb is not None: angles=thumb
        for i,w in enumerate(angles,1):
            r=Matrix.Rotation(radians(w*s*fade),4,axis)
            if d in ['index','middle'] and i==1:
                r=rx(converge*(1 if d=='index' else -1))@r
            chain(T,side(d+'.0'+str(i),s),r)
    return T
def frame2(d,p):
    x=d.normalized()
    y=(p-x*p.dot(x)).normalized()
    if y.length<.0001:y=x.orthogonal().normalized()
    return Matrix((x,y,x.cross(y))).transposed()
def ik(T,s,target,pole,arm=True,low=0,high=None,twist=0):
    k1,k2,k3=[side(k,s) for k in (('upper','fore','hand') if arm else ('thigh','shin','foot'))]
    a,b,p=skel[k1];u=b-a;v=Dg(k3)-b
    P=T[p]@a
    d=V(target)-P
    h=-1 if arm else 1
    B=u.y*v.y+u.z*v.z
    C=h*(u.z*v.y-u.y*v.z)
    delta=atan2(-C,B)
    q=(d.length_squared-u.length_squared-v.length_squared-2*u.x*v.x)/(2*math.hypot(B,C))
    f=clamp(degrees(acos(clamp(q,-1,1))-delta),low,high or (110 if arm else 117))
    w=u+rx(h*f)@v
    A=(frame2(d,V(pole))@frame2(w,u).transposed()).to_4x4()
    if twist:A=Matrix.Rotation(radians(twist),4,d)@A
    orient(T,k1,A)
    chain(T,k2,rx(h*f))
    chain(T,k3,I)
    return f,(pt(T,k3)-V(target)).length
def both(T):
    return [(tuple(round(c,3) for c in pt(T,side('hand',s))),round(degrees((pt(T,side('hand',s))-pt(T,side('fore',s))).angle(T[side('hand',s)].to_3x3()@-Z)),2)) for s in (1,-1)]
def human(T,expr=1):
    rig.animation_data.action=None
    for k in skel_all:
        b=rig.pose.bones[k];m=local(T,k)
        b.rotation_mode='QUATERNION';b.rotation_quaternion=q4(m)
        b.location=m.translation if k in ('root','hips') else (0,0,0)
    rig['表情编号']=0;rig['自动表情']=int(expr);rig.update_tag()
    bpy.context.view_layer.update()
