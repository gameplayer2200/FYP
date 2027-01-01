"""Measured contact distances from re-evaluated pose bones."""
def observe06(key,sub=2):
    a=newacts[key] if isinstance(key,str) else key
    lo,hi=map(int,a.frame_range)
    with microstage() as frames:
        return {f-1:T for f,T in frames(key,[1+i/sub for i in range((hi-1)*sub+1)])}
def pack_json(v):
    if isinstance(v,np.generic):return v.item()
    if isinstance(v,np.ndarray):return v.tolist()
    if isinstance(v,(set,tuple)):return list(v)
    raise TypeError(str(type(v)))
def write_detail(file,value):
    file.write_text(json.dumps(value,ensure_ascii=False,indent=2,default=pack_json),encoding='utf8')
def support06():
    gr={}
    for k in ('Walk','Backward','CrouchWalk','Run'):
        seq=observe06('P'+k,2*RATES06[k])
        out=gait_contact(k,seq)
        print(k,out['samples'],'support',round(out['worst_contact_mm'],4),'slip',round(out['peak_slip_mm'],4),'missed',out['missed_samples'])
        gr[k]=out
    seq=observe06('Slide',16)
    p0=observe06('SlideInPlace',16)
    sc0=shoe.analyze([(f,T,slide.sample(f/60,roller,sole)['ground']) for f,T in seq.items()])
    gr['Slide']=sc0
    print('slide',sc0['penetration_mm'],[(k,round(v['worst_contact_mm'],4),round(v['peak_slip_mm'],4),v['missed_samples']) for k,v in sc0['feet'].items()])
    gr['slide_delta_mm']=max(((pt(t,k)-t['root'].translation)-pt(p0[f],k)).length*1000 for f,t in seq.items() for k in t)
    gr['forward_m']=-seq[60]['root'].translation.y
    print('root travel',gr['forward_m'],gr['slide_delta_mm'])
    for key,l,r in [('Leap',12,39),('ChargeLeap',60,119)]:
        times=[]
        for i in range(jump_end(key=='ChargeLeap')):
            rate=64 if l-5<=i<l or r<=i<r+4 else 16 if i<l or i>=r else 4
            times.extend([1+i+j/rate for j in range(rate)])
        times.append(1+jump_end(key=='ChargeLeap'))
        with microstage() as frames:
            seq={f-1:T for f,T in frames(key,times)}
        out=shoe.analyze([(f,T,{k:('support' if f<=l or f>=r else 'free') for k in ('foot.L','foot.R')}) for f,T in seq.items()])
        out['root_peak_m']=max(t['root'].translation.z for t in seq.values())
        out['airborne_min_mm']=min(shoe.lowest(T)['z']*1000 for f,T in seq.items() if l<f<r)
        gr[key]=out
        print(key,'root',out['root_peak_m'],'ground',out['penetration_mm'],[(k,round(v['worst_contact_mm'],4),round(v['peak_slip_mm'],4),v['missed_samples']) for k,v in out['feet'].items()])
    write_detail(work/'ground-test.json',gr)
    return gr
def floor06(keys):
    out={}
    for key in keys:
        seq=observe06(key,8 if key!='PRoll' else 12)
        d=min((float(shoe.lowest(T)['z'])*1000,f) for f,T in seq.items())
        ax=max((70*((T[side('upper',s)].to_3x3()-T[side('drive',s)].to_3x3())@(tail(side('upper',s))-Dg(side('upper',s))).normalized()).length,f) for f,T in seq.items() for s in (1,-1))
        out[key]=dict(min_mm=d,bearing_error_mm=ax,n=len(seq))
        print(key,round(d[0],3),d[1],round(ax[0],5))
    return out
