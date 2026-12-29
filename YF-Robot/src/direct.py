"""Cycles render queue for the survey robot. Camera follows the root. Deck marks never move."""
stills=[
  ('01-YF',17,24,6,2.325,(0,-.066,.994),1650,2200,67),
  ('02-Front',185,0,3,2.334,(0,-.028,1.003),1520,2100,92),
  ('03-Side',185,90,4,2.34,(0,-.009,1.005),1520,2100,97),
  ('04-Back',185,156,9,2.339,(0,.003,1.004),1520,2100,77),
  ('05-Optics',185,-27,8,.738,(0,-.058,1.681),2112,1640,75),
  ('06-Spine',185,41,4,.675,(0,0,1.227),2048,1584,83),
  ('07-Ankle',185,57,9,.49,(.113,-.043,.188),2048,1550,80),
  ('08-Payload',185,-147,14,.848,(0,.055,1.647),2048,1584,78),
  ('09-Run',106,-48,5,2.295,(0,-.124,.987),1900,2090,61),
  ('10-Squat',228,70,6,1.863,(0,-.241,.767),2200,1710,65),
  ('11-Manipulator',190,58,9,.565,(.318,-.098,.978),1792,1792,85),
  ('12-Strut',202,-65,11,1.02,(-.102,-.059,.459),1840,1910,75)
]
def movieview(mode,v,i,w=1920,h=1080):
    frame=chapters[mode][0]+i
    sc.frame_set(int(frame),subframe=frame-int(frame))
    dy=rig.pose.bones['root'].head.y
    run=mode=='run';squat=mode=='squat'
    u=(soft((i-8)/31)-soft((i-53)/29)) if squat else 0
    if v=='hero':
        az=36 if mode=='walk' else (-38 if run else 37)
        el=6.5+2*u
        look(az,el,2.34-.42*u,(0,-.074-.145*u-(.046 if run else 0),.989-.207*u),w,h,59,dy)
    elif v=='side':
        look(90,3.7,2.325-.39*u,(0,-.12-.144*u,.996-.2*u),w,h,85,dy)
    elif v=='foot':
        az=77 if not squat else 64
        look(az,7.4,.927 if run else (.803 if not squat else .646),(.047,-.046,.348 if run else (.298 if not squat else .235)),w,h,79,dy)
    elif v=='portrait':
        look(-42,7,2.35-.35*u,(0,-.106-.117*u,.998-.20*u),w,h,65,dy)
    else:raise ValueError(v)
def stillview(index,factor=1):
    name,fr,az,el,scale,aim,w,h,lens=stills[index]
    sc.frame_set(fr)
    dy=rig.pose.bones['root'].head.y
    look(az,el,scale,aim,round(w*factor),round(h*factor),lens,dy)
def queue_render(tasks,tag='frames'):
    global batch
    assert not globals().get('busy',False)
    batch={'tasks':list(tasks),'idx':0,'tag':tag,'began':time.time(),'last':None}
    globals()['busy']=True
    bpy.app.timers.register(next_render,first_interval=.4)
    print(tag,len(batch['tasks']))
def next_render():
    global busy
    log=D/'work'/(batch['tag']+'.log')
    def note(data):
        with log.open('a',encoding='utf8') as f:f.write(data+'\n')
    try:
        assert bpy.context.scene==sc and sc.get('YF_id')=='01a2c21e'
        if not busy or batch['idx']>=len(batch['tasks']):
            busy=False
            note('DONE %.3f'%(time.time()-batch['began']))
            return None
        if bpy.app.is_job_running('RENDER'):return .33
        index=batch['idx']
        job=batch['tasks'][index]
        kind,which,i,version,samples=job
        if which!=batch['last']:
            track(which if which in clips else 'walk',7)
            batch['last']=which
        if kind=='still':
            stillview(i,1 if version=='full' else .435)
            filename=('renders/' if version=='full' else 'review/Q-')+stills[i][0]
        elif kind=='proof':
            movieview(which,version,i,896,504)
            filename='review/'+which+'-'+version+'-'+str(i)
        else:
            movieview(which,version,i*.5)
            filename='work/sequence/'+which+'-'+version+'/%04d'%i
        path=D/(filename+'.png')
        path.parent.mkdir(parents=True,exist_ok=True)
        start=time.time()
        if kind!='movie' or not path.exists() or path.stat().st_size<10000:
            shot(filename,samples)
        if not path.exists():raise FileNotFoundError(str(path))
        batch['idx']+=1
        note('%04d / %04d   %s  %.2fs'%(index+1,len(batch['tasks']),filename,time.time()-start))
        return .12
    except Exception:
        note(traceback.format_exc());busy=False
        return None
def all_movies():
    return [('movie',m,i,view,22) for m in ['run','walk','squat'] for view in ['hero','side','foot'] for i in range(2*clips[m])]

