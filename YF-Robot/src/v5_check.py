def revised_integrity():
    from mathutils.bvhtree import BVHTree
    trouble={}
    for n,g in geo.items():
        if not g[1].startswith(('v4_','v5_')):continue
        tree=BVHTree.FromPolygons(g[2].tolist(),g[3].tolist(),all_triangles=True)
        pairs=[(i,j) for i,j in tree.overlap(tree) if i<j and not set(g[3][i])&set(g[3][j])]
        if pairs:trouble[n]=[len(pairs),[np.round(g[2][g[3][i]].mean(0)*1000,2).tolist() for i,j in pairs[:2]]]
    print('Self intersecting after bevel',trouble)
    return trouble

