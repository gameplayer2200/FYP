def welcome(swing=0,tw=7.0,yaw=16.0,gaze=-6,roll=-2.5,palm=0,gesture=0,flip=-1):
    # Small, asymmetric greeting pose with flat planted feet.
    tr=solve('pose',0,False)[0]
    def bend(k,m):
        a,b,p=skel[k]
        tr[k]=tr[p]@shift(a)@m@shift(-a)
    bend('waist',rz(tw*.55)@ry(roll*.62)@rx(2.8))
    bend('chest',rz(tw*.45)@ry(roll*.38)@rx(2.8))
    bend('neck',rz(yaw))
    bend('head',rx(gaze))
    for s in [-1,1]:
        bend(side('upper',s),rx((-10.-swing*.4) if s==flip else 12.))
        bend(side('fore',s),rx((-52.-swing*.6) if s==flip else -20.))
        bend(side('hand',s),rx((6.-swing*.29) if s==flip else 1.)@ry(gesture if s==flip else 0)@rz(s*(8-palm) if s==flip else s*8))
    return tr

def greeting_pose(f):
    # Holds not mirrored part locations: keys articulated with the same rigid joint pivots.
    points=[
       (1, -24, 1,   5, -5,   -.8,  4, 0),
       (8,  -9, 1,  -6, -8,   -1.,  9, 0),
       (19, 86,-4, -13, -8.5, -2.3,75,16),
       (25, 92,-5, -14, -6.1, -3.1,85,-15),
       (33, 88,-4, -14, -6.5, -2.9,82,14),
       (41, 91,-4, -15, -7.1, -2., 85,-12),
       (49, 85,-4, -12, -6.7, -1., 80, 9),
       (56, 70,-3,  -9, -5.2,  0., 70, 3),
       (74,  1,-1,  -5, -6.1,   1.,12, 4),
       (85,-17, 1,   3,   .2,  2.2, 7, 1),
       (96,-19, 2,   8, -9.5,  1.,  8, 0),
       (115,-29,3,   7, -5.5,   .1, 3, 1),
       (137,-23,4,  -4,  -.5,  2.,  7, 0),
       (163,-21,0,  -3,   2.6, 1.7, 9, 0),
       (180, -1,2,   4, -8.1, -1., 13, 4),
       (195,-12,3,   1, -3.,   1.9,12, 1),
       (205,  6,1,  -4, -7.,  -1.2,13, 0),
       (218,-33,-2, -8,  3.0,  2.1, 4, 0),
       (225,-33,-2, -8,  3.1,  2.1, 4, 0),
       (232, 17,1,  -5,-10.5, -1., 12, 3),
       (241,  8,1,  -2, -3.,    1., 9, 0),
       (256,-11,1,   1, -6.,  -2.,  6, 0),
       (271,-24,1,   5, -5,   -.8,  4, 0)]
    for a,b in zip(points,points[1:]):
        if a[0]<=f<=b[0]:
            u=soft((f-a[0])/(b[0]-a[0]))
            return welcome(*(x+(y-x)*u for x,y in zip(a[1:],b[1:])),flip=1)
    return greeting_pose(1)
def check_greeting():
    prepare_intersection()
    errors=defaultdict(list);joint_err=0.;min_clear=1.;boots={}
    rig.animation_data.action=actions[4];rig['表情编号']=0;rig.update_tag()
    for i in range(1,271):
        sc.frame_set(i)
        T={k:rig.pose.bones[k].matrix@rest[k].inverted() for k in skel}
        for sig in (-1,1):
            key=side('foot',sig)
            if i==1:boots[key]=np.array(T[key])
            else:joint_err=max(joint_err,float(np.max(np.abs(boots[key]-np.array(T[key])))))
            min_clear=min(min_clear,float(np.min(sole@np.array(T[key])[2,:3]+(T[key]@skel[key][0]).z)))
        assert [int(o['index']) for o in icons if abs(o.location.y)<.0001]==[(i-1)//15+1]
        for (n,m),qty in contacts(T).items():errors[n+' / '+m].append([i,qty])
    report=dict(frames=270,intersections=errors,feet_matrix_delta=joint_err,lowest_z_mm=min_clear*1000)
    print('GREETING',len(errors),list(errors.keys())[:5],joint_err,min_clear)
    sc.frame_set(33)
    (D/'work/preview-qa.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
    return report

