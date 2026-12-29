def check_flex():
    prepare_intersection()
    check={}
    for i in range(0,111):
        poseT={k:Matrix.Identity(4) for k in skel}
        for sig in [-1,1]:
            key=side('fore',sig)
            v=skel[key][0]
            poseT[key]=poseT[side('hand',sig)]=shift(v)@rx(-i)@shift(-v)
        hits=contacts(poseT)
        for pair,val in hits.items():check.setdefault(' | '.join(pair),[]).append(i)
    print('FLEX',check)
    (D/'work/flexion-check.json').write_text(json.dumps(dict(start=0,end=110,step=1,hits=check),ensure_ascii=False),encoding='utf8')
    return check

