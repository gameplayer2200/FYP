"""Variable-section hip crest. Fitted world positions before rigid parenting."""
def build():
    b='hips'
    for s in (-1,1):
        def p(x,y,z):return (s*x*.001,y*.001,z*.001)
        # Single cast haunch, rising across the outer end of the transverse saddle.
        # The wide end returns inside the side walls of the lumbar harness.
        def loft_ring(z,l,r,f,a,k):
            return [p(x,y,z) for x,y in [(l+k,f),(r-k,f),(r,f+k),(r,a-k),
                                          (r-k,a),(l+k,a),(l,a-k),(l,f+k)]]
        def build_part(n,c,rows,bev):
            loft(b,n,c,[loft_ring(*r) for r in rows],bev*.001)
        build_part('Iliac load web','graphite',[
            (1113,78,187,-21,27,7),(1124,75,185,-32,35,12),
            (1131,75,177,-39,40,14),(1144,53,160,-42,44,13),
            (1155,52,149,-32,37,11),(1162,52,144,-20,33,9),
            (1171,71,141,-12,21,8),(1176,98,139,-8,16,7),(1179,123,137,-4,11,4)],1.7)
        # Broad radiused ram guard, slanted down and outwards to meet the
        # original cheek at a tangent. The high point is set back from the front
        # edge, keeping it out of the flexing waist at maximum crouch.
        rows=[
         (1110,163,201,-37,23,7),(1120,137,201,-46,33,13),
         (1131,119,191,-54,45,15),(1146,108,176,-59,54,16),
         (1160,106,162,-57,55,15),(1168,108,153,-42,45,13),
         (1174,120,145,-22,30,8),(1177,128,141,-9,16,5)]
        build_part('Swept iliac crest','navy',rows,1.7)
        # Die-drawn flank in the same paint as the two adjacent plates. A
        # diagonal parting line exposes a narrow graphite band below the waist.
        def return_flange(z,l,r,f,a,k):
            def path(d):
                xl=max(l+k+1,r-25)
                t=(sqrt(2)-1)*d
                return [p(x,y,z) for x,y in [
                    (xl,f-d),(r-k+t,f-d),(r+d,f+k-t),
                    (r+d,a-k+t),(r-k+t,a+d),(xl,a+d)]]
            return path(4.55)+path(-1.7)[::-1]
        def sample(q):
            for r,t in zip(rows,rows[1:]):
                if r[0]<=q<=t[0]:
                    d=(q-r[0])/(t[0]-r[0])
                    return [a+(b-a)*d for a,b in zip(r,t)]
        loft(b,'Outrigger wrap','blue',[return_flange(*sample(z)) for z in
                (1114,1120,1131,1146,1160,1168,1173)],.00125)
        # The inner wedge is keyed into the recovery box. Preserve the spool,
        # the yellow thumb tab and the original service aperture at the centre.
        def plate_rings(x,y,z,a,h):
            return [p(x,Y,Z) for Y,Z in [
             (y+2,z),(y-3,z+9),(y-2,z+h-8),(y+6,z+h),(a-6,z+h+3),
             (a,z+h-3),(a,z+8),(a-7,z)]]
        loft(b,'Diagonal pelvis cheek','navy',[plate_rings(*r) for r in [
            (48,-82,1084,-48,33),(65,-78,1081,-40,45),
            (78,-74,1082,-35,50),(91,-71,1094,-33,45),
            (101,-67,1102,-32,42),(125,-62,1109,-33,42),
            (147,-55,1110,-30,32),(173,-39,1110,-25,19)]],.0017)
        # Recessed cross mount. The outside wall stays clear of the rotating
        # journal. The pin passes through the fixed graphite load web.
        rod(b,'Suspension insert','rubber',p(124,-46,1132),p(124,-64,1132),.0102,.0008,seg=32)
        tube(b,'Crest bush','steel',p(124,-62,1132),p(124,-66.1,1132),.0083,.0054,.00065)
        bolt(b,'Crest screw',p(124,-64.5,1132),(0,-1,0),.0046)

        # Access screws normal to the chamfer, aided by a small isolation washer.
        for y in (-21.5,21.5):
            u=Vector((s,0,1)).normalized()
            v=Vector(p(184.55,y,1142))
            tube(b,'Iliac countersink','rubber',v-u*.002,v+u*.00096,.00655,.0041,.00038,seg=24)
            bolt(b,'Iliac lock',v+u*.00048,u,.0044)

