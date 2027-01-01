"""Check all six actual exported ramp profiles, including the outer steel edge."""
from pathlib import Path
from struct import iter_unpack
def vertices(name):
    raw=(Path(__file__).resolve().parents[2] / 'Library' / 'MetroRetrofit' / (name+'.bin')).read_bytes()
    return list(iter_unpack('<6f3sBBB',raw[4:]))
v=vertices('CrossingSleeves')
r=vertices('RunningRails')
c=vertices('CrossingDeck')
ext=max(abs(p[0]*3) for p in c)
assert ext < .968 and max(abs(p[2]*4/2.8) for p in c)<2
print('Crown half length %.5f m, %d approach triangles' % (ext,len(v)//3))
island=vertices('IslandPaving')
for cz,mid,rail in ((130.6,-42.55,.356),(55.65,-52.55,.454),(160.,-52.55,.454)):
    for s in [-1,1]:
        spans={}
        nv=0
        for i in range(0,len(v),3):
            t=v[i:i+3]
            if abs(t[0][2]-cz)>2 or (t[0][0]-mid)*s<=0:continue
            # The actual three structural quads cover the full width.
            if max(p[2] for p in t)-min(p[2] for p in t)<3.936:continue
            if max(p[0] for p in t)-min(p[0] for p in t)<.31:continue
            assert t[0][4]>0,t
            pairs=sorted(set(((p[0]-mid)*s,p[1]) for p in t))
            spans[pairs[0]]=pairs[1]
            nv+=1
        path=sorted(spans.items())
        assert nv==6 and len(path)==3 and all(path[j][1]==path[j+1][0] for j in range(2)),(nv,spans)
        slope=max((q[1]-b[1])/(b[0]-q[0]) for q,b in path)
        assert min(q[1]-b[1] for q,b in path)>0 and slope<.9
        assert abs(ext-path[0][0][0])<.00001
        def height(t):
            for (a,y),(b,h) in path:
                if a-1e-5<=t<=b+1e-5:return y+(t-a)/(b-a)*(h-y)
            raise AssertionError(t)
        beam=mid+1.8*s+.017
        gap=min(height((p[0]-mid)*s)-p[1] for p in r if abs(p[0]-beam)<.19 and abs(p[2]-cz)<5.0 and p[1] <= rail+.012)
        conservative=height((beam-mid)*s+.184)-(rail+.011)
        assert gap>.019 and conservative>.019
        if s == (1 if mid < -47. else -1):
            # Platform-side expansion joint touches the paving and the toe.
            toe=mid+s*path[-1][-1][0]
            paver=-49.941 if mid < -47. else -45.159
            joins=[(x,y) for x,y,z,*_ in island if abs(z-cz)<1.969 and abs(x-toe)<.172]
            assert any(abs(x-toe)<1e-5 and abs(y-.148)<1e-5 for x,y in joins)
            assert any(abs(x-paver)<1e-5 and abs(y-.133)<1e-5 for x,y in joins)
        # Arrow triangles on both lanes must lie on this panel only.
        pts=[((x-mid)*s,y) for x,y,z,*_,co,tag,u,w in v if (x-mid)*s>0 and abs(z-cz)<2 and tag==6]
        heights=[y-height(x) for x,y in pts]
        assert pts and min(heights)>.0029 and max(heights)<.0031
        print('PASS z=%.2f x=%.3f rises=3 gradient<=%.3f cap clearance>=%.1f mm toe=%.1f mm arrow=%.1f mm' % (cz,beam,slope,1000*conservative,1000*(path[2][1][1]-.131),1000*min(heights)))

# The front of the parked car is above the original east beam. Clip the
# transverse section against the actual rail sides to catch wide spanning
# triangles even when none of their vertices happen to be inside the slot.
def cut(points, axis, limit, sign):
    out = []
    for a, b in zip(points, points[1:] + points[:1]):
        inside = sign * (a[axis] - limit) >= 0
        if inside:
            out.append(a)
        if inside != (sign * (b[axis] - limit) >= 0):
            t = (limit-a[axis]) / (b[axis]-a[axis])
            out.append(tuple(u+t*(v-u) for u,v in zip(a,b)))
    return out


def section(mesh, limits):
    points = [v[:3] for v in vertices(mesh)]
    for start in range(0, len(points), 3):
        fragment = points[start:start+3]
        for axis, limit, sign in limits:
            fragment = cut(fragment, axis, limit, sign)
        yield from fragment


# Coordinates local to ServiceCatwalk and TailBogies respectively.
feet = list(section('ServiceCatwalk', [(1,94.366-95.98,-1)]))
assert feet
post = -44.517 - (-45.8 + max(x for x,y,z in feet))
assert post > .070, post
assert not any(-41.081 < x < -41.001 and 167.826 < z < 168.002 for x,y,z,*_ in r)
nose = list(section('TailBogies', [(2,5.1,1),(0,.583,1),(0,.951,-1)]))
assert nose
clearance = min(y for x,y,z in nose)-.0151
assert clearance > .018, clearance
print('PASS platform feet %.1f mm clear, door mat clear, carriage rail headroom %.1f mm'
      % (1000*post,1000*clearance))
