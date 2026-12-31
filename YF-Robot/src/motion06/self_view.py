"""Alternate first-person staging. Same thumb pair, rotated as one assembly."""
VIEW_ANGLE=(56.750938,-26.388425,-13.286878)
VIEW_POS=(-.003696850,-.467914930,1.665759691)
REL_VIEW=(turn(VIEW_ANGLE)@turn(LOCK_ANGLE).transposed()).to_3x3()
def view_arm(release=0,ext=0):
    # Move the opposers apart in depth first, then open laterally.
    T=solve('squat',0)[0]
    V0=V(VIEW_POS)
    for s in [1,-1]:
        k=side('hand',s)
        A=shift(V0+REL_VIEW@V((s*(.004*release+.048*ext),s*.0045*release+.016*ext,-s*(.003*release+.010*ext))))@turn(VIEW_ANGLE)
        w=A@pt(LINKAGE,k)
        f,e=coax(T,s,w)
        if e>.00004:raise ValueError(('unreached',s,e))
        for key in (k,*dig.names('L' if s==1 else 'R')): T[key]=A@LINKAGE[key]
    return drives(T)
def view_lock(f):return gesture(f,view_arm)
def view_shot(T,where,width=1280,height=720,pitch=56.69):
    E=pt(T,'head')+V((0,-.28,.16))
    F=rx(pitch).to_3x3()@-Y
    eye.capture(where,E,E+F,60,width,height,scene=sc)
def view_action():
    bake06('Self','07   以下犯上  |  First Person',FP,((0,1),(7,8),(17,1),(76,2),(82,1)),False,[(0,'准备'),(34,'扣紧'),(51,'观察'),(67,'松开'),(99,'复位')])
    use_action('Lock',52)
