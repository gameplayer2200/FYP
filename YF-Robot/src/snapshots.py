def capture_family():
    assert not busy and not bpy.app.is_job_running('RENDER')
    assert sc.get('YF_id')=='01a2c21e'
    (D/'screenshots').mkdir(exist_ok=True)
    try:
        rig.animation_data.action=actions[4]
        snap('hello',41,-15,7,(.016,-.035,.957),2.119,0,1140,1536)
        rig.animation_data.action=actions[3]
        snap('front',185,0,2,(0,0,.966),2.12,1,1040,1450)
        snap('three',14,26,7,(0,-.03,.952),2.13,2,1100,1480)
        snap('side',185,90,2,(0,-.025,.959),2.12,1,960,1420)
        snap('rear',185,-151,11,(0,0,.951),2.14,0,1090,1430)
        snap('head',185,32,13,(0,-.058,1.817),.362,0,1150,897)
        snap('panel',185,11,4,(0,-.14,1.514),.44,4,1220,762)
        snap('pivot',185,27,8,(0,-.012,1.238),.606,6,1100,824)
        snap('arm',185,58,12,(.38,-.039,1.17),.978,1,950,1170)
        sc.frame_set(185)
        wrist=rig.pose.bones['hand.R'].matrix@rest['hand.R'].inverted()
        snap('hand',185,-116,12,wrist@Vector((-.385,-.056,.840)),.352,0,940,1140)
        snap('knee',185,22,11,(0,-.035,.56),.567,1,1140,866)
        snap('ankle',185,48,8,(.145,-.058,.149),.404,1,1140,893)
        snap('stride',1,78,3,(0,-.06,.946),2.145,1,1100,1430)
        snap('sprint',97,-74,5,(0,-.062,.925),2.05,8,1240,1350)
        snap('crouch',227,59,5,(0,-.133,.714),1.586,10,1280,1200)
        snap('face-01',185,0,-3,(0,-.187,1.502),.208,1,738,414)
    finally:
        rig.animation_data.action=actions[4];rig['表情编号']=0;rig.update_tag();sc.frame_set(41)
def capture_faces():
    try:
        rig.animation_data.action=actions[3]
        for i in range(2,19):
            snap('face-%02d'%i,185,0,-3,(0,-.187,1.502),.208,i,738,414)
    finally:
        rig.animation_data.action=actions[4];rig['表情编号']=0;rig.update_tag();sc.frame_set(41)

