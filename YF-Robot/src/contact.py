def prepare_intersection():
    global sets,faces3,groups
    sets={}
    faces3={}
    for k in skel:
        ids=[n for n,g in geo.items() if g[0]==k]
        if not ids:continue
        lows=np.asarray([geo[n][4] for n in ids]);highs=np.asarray([geo[n][5] for n in ids])
        sets[k]=(ids,(lows+highs)*.5,(highs-lows)*.5)
    groups=list(itertools.combinations(sets.keys(),2))
def contacts(T,skip=set()):
    B={};tree={};hits={};mats={}
    for k,(ids,centers,half) in sets.items():
        M=np.array(T[k]);r=M[:3,:3].T;p=M[:3,3];mats[k]=r,p
        mid=centers@r+p;sz=half@np.abs(r)
        lo=mid-sz;hi=mid+sz;B[k]=(lo,hi,lo.min(axis=0),hi.max(axis=0))
    def bvh(n):
        if n not in tree:
            g=geo[n];r,p=mats[g[0]]
            if n not in faces3:faces3[n]=g[3].tolist()
            tree[n]=BVHTree.FromPolygons((g[2]@r+p).tolist(),faces3[n],all_triangles=True)
        return tree[n]
    for k,l in groups:
        a,b,al,ah=B[k];c,d,cl,ch=B[l]
        if np.any((al>ch)|(cl>ah)):continue
        indices=np.where(np.all((a[:,None,:]<=d[None,:,:])&(b[:,None,:]>=c[None,:,:]),axis=2))
        for i,j in zip(*indices):
            n=sets[k][0][i];m=sets[l][0][j]
            if (n,m) in skip:continue
            pairs=bvh(n).overlap(bvh(m))
            if pairs:hits[n,m]=len(pairs)
    return hits
def suite(full=False):
    global records
    t=time.time()
    prepare_intersection()
    records=defaultdict(dict)
    resthits=contacts({k:Matrix.Identity(4) for k in skel})
    for pair,c in resthits.items():records[pair]['rest']=c
    for mode,count in [('walk',32),('run',22),('squat',90),('pose',1)]:
        for f in range(count) if full else ([0,count//4,count//2,3*count//4] if count>1 else [0]):
            hits=contacts(solve(mode,f,False)[0])
            for pair,c in hits.items():records[pair][mode+'-'+str(f)]=c
    print('rest',len(resthits),'all',len(records),'time',round(time.time()-t,2))
    (D/'work/intersections.json').write_text(json.dumps([dict(a=n,b=m,frames=v) for (n,m),v in records.items()],ensure_ascii=False,indent=1),encoding='utf8')
    report()
def report():
    for pair,v in sorted(records.items(),key=lambda kv: ('rest' in kv[1],-max(kv[1].values())))[:90]:
        n,m=pair;print(n.replace('YF ',''),'/',m.replace('YF ',''),'rest',v.get('rest','-'),'max',max(v.values()),max(v,key=v.get))

