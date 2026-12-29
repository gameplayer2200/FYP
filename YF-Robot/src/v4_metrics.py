def station_data(tag):
    # Section the actual evaluated triangles in bind space, in mm.
    data={}
    for group,links,samples in [
      ('waist',('waist','hips','chest'), [1149,1156,1161,1170,1186,1196,1210,1230,1250,1270,1290,1310,1322,1340,1350,1365,1380]),
      ('left leg',('thigh.L','shin.L'), [531,548,570,588,600,618,628,635,645,655,665,680,700,720,750,780,825,856,895,925])]:
        lines=data[group]={}
        members=[g for g in geo.values() if g[0] in links and g[1] not in ('back','emote')]
        for z in samples:
            samples_xy=[]
            plane=z/1000
            for g in members:
                if g[4][2]>plane or g[5][2]<plane:continue
                tv=g[2][g[3]]
                iz=tv[:,:,2]
                mask=(iz.min(axis=1)<=plane)&(iz.max(axis=1)>=plane)
                tv=tv[mask]
                for i,j in [(0,1),(1,2),(2,0)]:
                    a=tv[:,i];b=tv[:,j];m=(a[:,2]>plane)!=(b[:,2]>plane)
                    if m.any():
                        d=b[m]-a[m]
                        u=(plane-a[m,2])/d[:,2]
                        samples_xy.append(a[m,:2]+u[:,None]*d[:,:2])
            if samples_xy:
                v=np.concatenate(samples_xy).astype('float64')*1000
                mi=v.min(axis=0);ma=v.max(axis=0)
                lines[z]=[round(float(x),1) for x in (ma[0]-mi[0],ma[1]-mi[1],mi[0],ma[0],mi[1],ma[1])]
    (D/'work/04'/('sections-'+tag+'.json')).write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf-8')
    print(tag,'waist',[(z,xy[:2]) for z,xy in data['waist'].items()]);print('leg',[(z,xy[:2]) for z,xy in data['left leg'].items()])
    return data

