def seat_guards():
    """Seat the upper, thigh and shin bosses below their flared outboard covers."""
    changed=[]
    def refresh(n):
        ob=sc.objects[n];leg,part=geo[n][:2]
        dg=bpy.context.evaluated_depsgraph_get();ev=ob.evaluated_get(dg);d=ev.to_mesh()
        xyz=np.empty(len(d.vertices)*3,dtype=np.float32);d.vertices.foreach_get("co",xyz)
        xyz=xyz.reshape((-1,3))
        d.calc_loop_triangles()
        f=np.empty(len(d.loop_triangles)*3,dtype=np.int32);d.loop_triangles.foreach_get("vertices",f)
        geo[n]=(leg,part,xyz,f.reshape((-1,3)),xyz.min(0),xyz.max(0),ob['finish'])
        ev.to_mesh_clear()
    for s in (-1,1):
        axis=Vector((s,0,0))
        for limb,shell in [('upper','Outboard armour'),('thigh','Hip fairing'),('shin','Runner shield')]:
            n='YF '+side(limb,s)+' • '+shell
            a=geo[n]
            tree=BVHTree.FromPolygons(a[2].tolist(),a[3].tolist(),all_triangles=True)
            def pick(p):
                x,norm,i,_=tree.ray_cast(p+axis*.042,-axis,.076)
                assert x is not None,n
                if norm.dot(axis)<0:norm.negate()
                return x,norm
            for suffix in ('','.001'):
                stem=n+' / shoulder'+suffix
                g=geo[stem]
                screw=n+' / pin / socket'+suffix
                drive=n+' / pin / hex'+suffix
                a1=geo[screw]
                ctr=Vector((a1[4]+a1[5])*.5)
                new,normal=pick(ctr)
                radii=[]
                for angle in range(0,360,30):
                    edge=ctr+Vector((0,cos(radians(angle)),sin(radians(angle))))*float((g[5][2]-g[4][2])*.26)
                    radii.append(pick(edge)[0].x*s)
                cut=min(radii)-.0011
                u=sc.objects[stem]
                support_max=max(v.co.x*s for v in u.data.vertices)
                cut=min(cut,support_max)
                assert abs(support_max-cut)<.013,(stem,cut,support_max)
                for v in u.data.vertices:
                    if abs(s*v.co.x-support_max)<.00001:
                        v.co.x=s*cut
                        v.co.y=ctr.y+(v.co.y-ctr.y)*.49
                        v.co.z=ctr.z+(v.co.z-ctr.z)*.49
                u.data.update();changed.append(stem)
                rot=axis.rotation_difference(normal)
                for part in [screw,drive]:
                    obj=sc.objects[part]
                    for v in obj.data.vertices:v.co=new+normal*.00024+(rot@(v.co-ctr))
                    obj.data.update();changed.append(part)
                print(stem,'machined mm',round((support_max-cut)*1e3,3),'screw moved',round(1e3*(new-ctr).length,3))
    bpy.context.view_layer.update()
    for n in changed:refresh(n)
    assert len(changed)==36
    return changed

