from mathutils.bvhtree import BVHTree
import numpy as np
from collections import defaultdict,Counter
def geometry():
    global geo
    sc.frame_set(1);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get()
    geo={}
    for ob in sc.objects:
        if not ob.get("link"):continue
        ev=ob.evaluated_get(dg);d=ev.to_mesh()
        if not d or not d.vertices or not d.polygons:
            ev.to_mesh_clear();continue
        xyz=np.empty(len(d.vertices)*3,dtype=np.float32);d.vertices.foreach_get("co",xyz)
        M=np.array(ob.matrix_world)
        xyz=xyz.reshape((-1,3))@M[:3,:3].T+M[:3,3]
        d.calc_loop_triangles()
        fs=np.empty(len(d.loop_triangles)*3,dtype=np.int32);d.loop_triangles.foreach_get("vertices",fs)
        fs=fs.reshape((-1,3))
        geo[ob.name]=(ob['link'],ob['part'],xyz,fs,xyz.min(0),xyz.max(0),ob['finish'])
        ev.to_mesh_clear()
    print('rig meshes',len(geo),'triangles',sum(len(g[3]) for g in geo.values()))
def islands(eps=.00052):
    keys=[n for n in geo if bpy.data.objects[n].type!='FONT']
    groups={k:k for k in keys}
    def owner(k):
        while groups[k]!=k:k=groups[k]
        return k
    def join(a,b):
        a,b=owner(a),owner(b)
        if a!=b:groups[a]=b
    def gap(pt,l,h):
        return np.maximum(l-pt,pt-h).max()
    lo=np.array([geo[n][4] for n in keys]);hi=np.array([geo[n][5] for n in keys])
    trees={}
    def bvh(k):
        if k not in trees:
            g=geo[k];trees[k]=BVHTree.FromPolygons(g[2].tolist(),g[3].tolist(),all_triangles=True,epsilon=eps*.51)
        return trees[k]
    for j,k in enumerate(keys):
        for i in np.nonzero(np.all((hi[:j]+eps>=lo[j])&(lo[:j]-eps<=hi[j]),axis=1))[0]:
            n=keys[i]
            if owner(n)==owner(k):continue
            if bvh(k).overlap(bvh(n)):
                join(k,n)
            elif np.all(lo[i]>=lo[j]-eps) and np.all(hi[i]<=hi[j]+eps) or np.all(lo[j]>=lo[i]-eps) and np.all(hi[j]<=hi[i]+eps):
                small,big=(k,n) if np.prod(hi[i]-lo[i])>np.prod(hi[j]-lo[j]) else (n,k)
                p=Vector(geo[small][2][0]);q,normal,_,dist=bvh(big).find_nearest(p)
                if q and (p-q).dot(normal)<eps:join(k,n)
    grouped=defaultdict(list)
    for k in keys:grouped[owner(k)].append(k)
    result=sorted(grouped.values(),key=len,reverse=True)
    print('connected',len(result[0]),'other groups',len(result)-1)
    for a in result[1:26]:print(len(a),a[:3])
    (D/'work/islands.json').write_text(json.dumps(result,ensure_ascii=False,indent=1),encoding='utf8')
    return result

