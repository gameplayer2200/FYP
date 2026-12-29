"""YF 03 / replaceable knee strike shoe. Build in fitted coordinates."""
def refine_knee():
    for s in (-1, 1):
        b = side('shin', s)
        # Local dimensions in mm. x points outboard, d forward of the hinge.
        def pt(x, d, z):
            return (s * (153 + x) * .001, (-43 - d) * .001, (577 + z) * .001)

        # Two elastomer blocks lock onto the existing sloped C-channel runners.
        # Leave the release catch outboard of x=16 and both hinge cheeks visible.
        for name, seat in (
            ('Upper impact mount', [(-26, 8.6, 61), (-14, 9, 61.5), (7, 13, 61.5)]),
            ('Lower impact mount', [(-24, -19, 59), (-11, -18, 59), (7, -13.7, 60)])):
            rings = [[pt(x,d,z+dz) for d,dz in (
                (rear,-4), (rear,4), (rear+2,5), (68,5), (69,4),
                (69,-4), (68,-5), (rear+2,-5))] for x,z,rear in seat]
            loft(b, name, 'rubber', rings, .00062)

        # A shallow cambered pressing with an inboard shoulder. Its outer lip
        # sweeps back at both ends, exposing the fork and the shin socket.
        # Stations: height, left and right stops, centre of wear land, depth.
        stations = [
            (-39, -23, 11, -5.7, 65.5),
            (-31, -28, 12, -6.6, 70.5),
            (-19, -31, 12, -7.5, 75),
            (-10, -34, 12, -8.4, 77),
            ( 12, -37, 12, -10.6, 77),
            ( 20, -37, 14, -11.4, 75),
            ( 26, -34, 20, -11.7, 72),
            ( 31, -30, 22, -11.5, 68),
            ( 39, -22, 16, -9.5, 59)]
        def pressing(row):
            z, a, c, x, d = row
            return [pt(u, v, z) for u,v in (
                (a, d-9), (a+2, d-5), (x-10, d), (x+10, d),
                (c-2, d-5), (c, d-9), (c-2, d-12),
                (x+9, d-10), (x-9, d-10), (a+2, d-12))]
        loft(b, 'Cleated knee deflector', 'blue', [pressing(r) for r in stations], .00128)

        # The narrow wear strip follows the folded surface exactly. The black
        # isolator is visible along its two edges and under the short end caps.
        def runner(name, material, rows, rear, front, edge):
            rings=[]
            for z,x,d,w in rows:
                rings.append([pt(x+u,d+v,z) for u,v in (
                    (-w,rear), (-w,front-edge), (-w+edge,front),
                    (w-edge,front), (w,front-edge), (w,rear))])
            loft(b, name, material, rings, .00035)
        shoe = [(z,x,d,8.5) for z,a,c,x,d in stations[2:7]]
        runner('Strike shoe liner','rubber',
               [(-23,-7.2,73.5,6.4)] + shoe + [(28,-11.62,70.4,6.5)],
               -.6,1.7,.65)
        runner('Titanium strike shoe','alloy',
               [(-21,-7.35,74.25,4.8),(-19,-7.5,75,6.55),
                (-10,-8.4,77,6.55),(12,-10.6,77,6.55),
                (20,-11.4,75,6.55),(25,-11.65,72.5,4.6)],1.35,4.5,1.1)
        for x,z in ((-8.8,-6),(-10.1,7)):
            bolt(b, 'Shoe socket', pt(x,81.5,z), (0,-1,0), .00215)

