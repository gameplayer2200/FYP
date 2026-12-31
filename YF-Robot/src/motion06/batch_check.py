"""Chunked rigid contact checks on a sequence of bind-to-pose dictionaries.

    bc = BatchCheck(qa, reuse_mm=.002)
    bad = bc.scan({frame_number: T, ...})
    print(bc.stats())

Rig geometry is read from ContactCheck, never from live Blender state. Rigid
triangles are grouped by bone and evaluated in relative frames. No same-bone
pairs, deforming cable Hooks, independently animated glyphs or volumes fully
inside a solid are tested. Existing contacts exclude individual reference
pairs only. A nonzero reuse_mm permits that much relative movement (mm) of
the complete bounding box of the moving bone. Default is exact reuse.
"""
from collections import Counter, defaultdict
from time import perf_counter

import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree


def _bc_motion(m, center, half):
    # Transposed AABB center/radius matrices, one row per sample and part.
    rot = m[:, :3, :3]
    p = center @ rot.transpose(0, 2, 1) + m[:, None, :3, 3]
    r = half @ np.abs(rot).transpose(0, 2, 1) + 2e-6
    return p-r, p+r


def _bc_intersect(lo, hi, a, b):
    return ((lo[..., 0] <= b[..., 0]) & (hi[..., 0] >= a[..., 0]) &
            (lo[..., 1] <= b[..., 1]) & (hi[..., 1] >= a[..., 1]) &
            (lo[..., 2] <= b[..., 2]) & (hi[..., 2] >= a[..., 2]))


def _bc_radial_range(xyz, tri, pivot, axis):
    # The hand's finger shafts are transverse, whereas the elbow uses X.
    # The axis is just a candidate separator: every pose is independently
    # bounded for its actual deviation from that candidate.
    unit = np.eye(3)[np.argmin(np.abs(axis))]
    u = np.cross(axis, unit)
    u /= np.linalg.norm(u)
    yz = (xyz-pivot) @ np.stack((u,np.cross(axis,u)),axis=1)
    far = float(np.linalg.norm(yz, axis=1).max())
    a = yz[tri]
    b = a[:, [1,2,0]]
    cross = a[..., 0]*b[..., 1] - a[..., 1]*b[..., 0]
    if np.any(np.all(cross>0, axis=1) | np.all(cross<0, axis=1)):
        return 0., far
    e = b-a
    length = np.einsum('ijk,ijk->ij', e, e)
    num = -np.einsum('ijk,ijk->ij', a, e)
    q = a + np.clip(num/np.maximum(length, 1e-30), 0., 1.)[:, :, None]*e
    return float(np.sqrt(np.einsum('ijk,ijk->ij', q,q).min())), far


def _bc_levels(xyz, tri):
    """Balanced triangle groups. Bounding boxes always cover full faces."""
    pts = xyz[tri]
    centers = pts.mean(1)
    # Partition in blocks so that even large machined rings do not require
    # a Python call per face. Negative ids pad only the final incomplete row.
    depth = min(7, max(1, int(np.ceil(np.log2(len(tri)/14)))))
    width = 1 << depth
    multiple = int(np.ceil(len(tri)/width))*width
    indices = np.arange(multiple) % len(tri)
    valids = np.arange(multiple) < len(tri)
    levels = []
    for i in range(depth):
        n = 1 << i
        indices = indices.reshape(n,-1)
        valids = valids.reshape(n,-1)
        p = centers[indices]
        dim = (p.max(1)-p.min(1)).argmax(1)
        axis = p[np.arange(n), :, dim]
        order = axis.argsort(1)
        indices = np.take_along_axis(indices,order,1).reshape(n*2,-1)
        valids = np.take_along_axis(valids,order,1).reshape(n*2,-1)
        points = pts[indices].reshape(n*2,-1,3)
        lo, hi = points.min(1), points.max(1)
        levels.append((lo,hi,(lo+hi)*.5,(hi-lo)*.5))
    return levels,np.where(valids,indices,-1)


class BatchCheck:
    def __init__(self, qa, skip_reference=True, reuse_mm=0., block=256):
        self.qa = qa
        self._trees, self._parts, self._range, self._levels = {}, {}, {}, {}
        self._ref = dict(qa._reference)
        self._skip = set(self._ref) if skip_reference else set()
        self._eps = float(reuse_mm)*.001
        self.block = max(1,int(block))
        self._counts = Counter()
        self.bones = list(qa._groups)
        centers, halfs = [], []
        self._pivot, self._kind, self._axes = {}, {}, {}
        for i,k in enumerate(self.bones):
            names,c,r = qa._groups[k]
            lo,hi = c-r, c+r
            self._parts[i] = names,lo,hi,c,r
            l,h = lo.min(0), hi.max(0)
            centers.append((l+h)*.5)
            halfs.append((h-l)*.5)
            for j,p in enumerate(self.bones[:i]):
                self._kind[j,i] = qa._kind(p,k)
                if qa.parent[p]==k or qa.parent[k]==p:
                    child = k if qa.parent[k]==p else p
                    self._pivot[j,i] = np.array(qa.rig.data.bones[child].head_local)
        self._center = np.array(centers)
        self._half = np.array(halfs)

    def _tree(self,name):
        if name not in self._trees:
            v,t = self.qa.bind[name]
            self._trees[name] = BVHTree.FromPolygons(v.tolist(),t.tolist(),all_triangles=True)
        return self._trees[name]

    def _radius(self,name,pair,axial):
        key = name,pair,axial
        if key not in self._range:
            v,t = self.qa.bind[name]
            pivot = self._pivot[pair]
            if axial:
                radii = _bc_radial_range(v,t,pivot,self._axes[pair])
            else:
                low = self._tree(name).find_nearest(Vector(pivot))[3]
                radii = float(low or 0.),float(np.linalg.norm(v-pivot,axis=1).max())
            self._range[key] = radii
        return self._range[key]

    def _mesh(self,name):
        if name not in self._levels:
            self._levels[name] = _bc_levels(*self.qa.bind[name])
        return self._levels[name]

    def _representatives(self, matrices, v):
        # The local origin for the error bound is the moving bone-box center.
        if self._eps:
            c = self._center[v]
            r = self._half[v]
            rot = matrices[:, :3, :3]
            p = rot @ c + matrices[:, :3, 3]
            delta = np.abs(p - p[0]) + np.abs(rot - rot[0]) @ r
            if np.max(np.einsum('ij,ij->i',delta,delta)) <= self._eps**2:
                return np.array([0]), np.zeros(len(matrices),dtype=np.int32)
            # Distinct rotations around a pivot often differ by a few ULPs.
            # A bucket width eps/(4*sqrt(3)) bounds all 4 terms per row.
            keys = np.concatenate((rot*r,p[:,:,None]),axis=2)
            keys = np.rint(keys.reshape(len(keys),-1)*(7./self._eps))
        else:
            keys = matrices.reshape(len(matrices),-1)
        keys = np.ascontiguousarray(keys)
        codes = keys.view(np.dtype((np.void,keys.shape[1]*keys.dtype.itemsize))).ravel()
        _, selected, mapped = np.unique(codes,return_index=True,return_inverse=True)
        return selected,mapped.ravel()

    def _probe(self, pair, a, b, rc, rr, candidates):
        """Compare face clusters in both local frames before a triangle test."""
        self._counts['part_samples'] += len(candidates)
        original = a,b,rc,rr
        rev = len(self.qa.bind[a][1]) < len(self.qa.bind[b][1])
        if rev:
            a,b,rc,rr = b,a,rr,rc
        xlevels,_ = self._mesh(a)
        ylevels,clusters = self._mesh(b)
        # A is the larger static mesh, B is queried in A's reference frame.
        # Iterate in blocks to cap memory for very detailed nested assemblies.
        mat,back = rc[candidates],rr[candidates]
        f = np.arange(len(candidates))
        i = np.zeros_like(f)
        j = np.zeros_like(f)
        for level in range(max(len(xlevels),len(ylevels))):
            # Dense nested solids can otherwise grow fourfold at each
            # subdivision. Split on time, retaining the identical pose set.
            if len(f)>65000 and len(candidates)>1:
                cut = len(candidates)//2
                self._counts['part_samples'] -= len(candidates)
                return (self._probe(pair,*original,candidates[:cut]) +
                        self._probe(pair,*original,candidates[cut:]))
            if level < len(xlevels):
                i = np.repeat(i*2,2)
                i[1::2] += 1
                f,j = np.repeat(f,2),np.repeat(j,2)
            if level < len(ylevels):
                j = np.repeat(j*2,2)
                j[1::2] += 1
                f,i = np.repeat(f,2),np.repeat(i,2)
            lx,hx,cx,rx = xlevels[min(level,len(xlevels)-1)]
            ly,hy,cy,ry = ylevels[min(level,len(ylevels)-1)]
            lo,hi = _bc_motion(mat,cy,ry)
            ok = _bc_intersect(lo[f,j],hi[f,j],lx[i],hx[i])
            f,i,j = f[ok],i[ok],j[ok]
            if not len(f):
                return []
            lo,hi = _bc_motion(back,cx,rx)
            ok = _bc_intersect(lo[f,i],hi[f,i],ly[j],hy[j])
            f,i,j = f[ok],i[ok],j[ok]
            if not len(f):
                return []

        # Only the leaf triangles left by the two independent OBB filters
        # travel into the fixed part's coordinates. Frames stay independent.
        ids = np.unique(f*len(clusters)+j)
        f,j = np.divmod(ids,len(clusters))
        starts = np.r_[0,np.flatnonzero(np.diff(f))+1,len(f)]
        xyz,tri = self.qa.bind[b]
        fixed = self._tree(a)
        result = []
        subsets = {}
        self._counts['bvh_tests'] += len(starts)-1
        for left,right in zip(starts,starts[1:]):
            idx = f[left]
            signature = j[left:right].tobytes()
            saved = subsets.get(signature)
            if saved is None:
                active = clusters[j[left:right]].ravel()
                active = active[active>=0]
                if not len(active):
                    continue
                if len(active)*2 < len(tri):
                    vid,remap = np.unique(tri[active].ravel(),return_inverse=True)
                    points = xyz[vid]
                    faces = remap.reshape(-1,3).tolist()
                else:
                    points = xyz
                    faces = tri[active].tolist()
                if len(subsets)>=12:
                    subsets.clear()
                subsets[signature] = active,points,faces
            else:
                active,points,faces = saved
            m = mat[idx]
            moved = points @ m[:3,:3].T + m[:3,3]
            moving = BVHTree.FromPolygons(moved.tolist(),faces,all_triangles=True)
            hits = fixed.overlap(moving)
            if hits:
                k,l = hits[0]
                l = int(active[l])
                if rev:
                    k,l = l,k
                result.append((candidates[idx],len(hits),int(k),int(l)))
        return result

    def _bone_pair(self,pair,indices,mats,inverses,out):
        u,v=pair
        fwd = inverses[indices,u] @ mats[indices,v]
        selected,mapped = self._representatives(fwd,v)
        frames = indices[selected]
        self._counts['cached_bone_samples'] += len(indices)-len(frames)
        self._counts['tested_bone_samples'] += len(frames)
        fwd = fwd[selected]
        rev = inverses[frames,v] @ mats[frames,u]

        an,al,ah,ac,ar = self._parts[u]
        bn,bl,bh,bc,br = self._parts[v]
        alo,ahi = _bc_motion(rev,ac,ar)
        blo,bhi = _bc_motion(fwd,bc,br)
        may = _bc_intersect(al[:,None],ah[:,None],blo.min(0),bhi.max(0))
        may &= _bc_intersect(alo.min(0)[:,None],ahi.max(0)[:,None],bl,bh)
        ii,jj = np.nonzero(may)
        if not len(ii):
            return

        pivot = self._pivot.get(pair)
        if pivot is not None:
            rot = fwd[:, :3, :3]
            drift = np.linalg.norm(rot @ pivot + fwd[:, :3, 3] - pivot,axis=1) + 3e-6
            distortion = np.linalg.norm(rot.transpose(0,2,1)@rot - np.eye(3),axis=(1,2))
            if pair not in self._axes:
                offsets = rot - np.eye(3)
                dominant = offsets[np.argmax(np.linalg.norm(offsets,axis=(1,2)))]
                self._axes[pair] = np.linalg.svd(dominant)[2][-1]
            axis = self._axes[pair]
            tilt = np.linalg.norm(rot @ axis - axis,axis=1)
        for i,j in zip(ii,jj):
            a,b = an[i],bn[j]
            names = tuple(sorted((a,b)))
            if names in self._skip:
                continue
            ok = _bc_intersect(al[i],ah[i],blo[:,j],bhi[:,j])
            ok &= _bc_intersect(alo[:,i],ahi[:,i],bl[j],bh[j])
            if not np.any(ok):
                continue
            if pivot is not None:
                a0,a1 = self._radius(a,pair,False)
                b0,b1 = self._radius(b,pair,False)
                ok &= max(a0-b1,b0-a1) <= drift+b1*distortion
                if not np.any(ok):
                    continue
                if np.any(tilt[ok]<.025):
                    x0,x1 = self._radius(a,pair,True)
                    y0,y1 = self._radius(b,pair,True)
                    ok &= max(x0-y1,y0-x1) <= drift+b1*(2*tilt+3*distortion)
            ids = np.flatnonzero(ok)
            if not len(ids):
                continue
            for f,count,fa,fb in self._probe(pair,a,b,fwd,rev,ids):
                row = dict(a=a,b=b,bone_a=self.bones[u],bone_b=self.bones[v],
                           kind=self._kind[pair],count=count,same_bone=False,
                           adjacent=pivot is not None,face_a=fa,face_b=fb,
                           rest_count=self.qa._rest_count(a,b),reference_count=self._ref.get(names,0))
                for n in indices[mapped==f]:
                    out[int(n)].append(row)

    def _block(self,poses,scope):
        result = defaultdict(list)
        mats = np.array([[np.asarray(t[b]) for b in self.bones] for t in poses],dtype=np.float64)
        if not np.isfinite(mats).all():
            raise ValueError('Non-finite motion matrix')
        inverses = np.linalg.inv(mats)
        rot = mats[:,:,:3,:3]
        mid = np.einsum('fbij,bj->fbi',rot,self._center) + mats[:,:,:3,3]
        half = np.einsum('fbij,bj->fbi',np.abs(rot),self._half) + 1e-6
        lo,hi = mid-half,mid+half
        possible = np.triu(_bc_intersect(lo[:,:,None],hi[:,:,None],lo[:,None],hi[:,None]),1)
        for u,v in zip(*np.nonzero(np.any(possible,axis=0))):
            kind = self._kind[u,v]
            if ((scope=='hands' and kind=='other')
                    or (scope not in ('all','hands') and scope!=kind)):
                continue
            self._bone_pair((u,v), np.flatnonzero(possible[:,u,v]),mats,inverses,result)
        return result

    def scan(self, poses, scope='all'):
        """Return (input key or zero-based frame index, hits) for nonempty frames."""
        if scope not in ('all','hands','cross','internal','wrist','body','other'):
            raise ValueError(scope)
        start = perf_counter()
        records = list(poses.items() if hasattr(poses,'items') else enumerate(poses))
        failures = []
        for i in range(0,len(records),self.block):
            group = records[i:i+self.block]
            rows = self._block([pose for _,pose in group],scope)
            failures.extend((group[k][0],rows[k]) for k in sorted(rows))
        self._counts.update({'seconds':perf_counter()-start,'poses':len(records),
                             'flagged_poses':len(failures)})
        return failures

    def stats(self):
        t = self._counts
        return dict(t, mean_ms=round(1000*t['seconds']/max(1,t['poses']),3),
                    reuse_mm=self._eps*1000, rigid_parts=len(self.qa.bind),
                    reference_exclusions=len(self._skip), static_trees=len(self._trees),
                    omitted_dynamic=[o.name for o in self.qa.dynamic])

