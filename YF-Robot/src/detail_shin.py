"""Post-fit shim and inclined upper seat for the YF tibial crash blade."""


def refine_shin():
    # The 03 blade has an oblique upper arris. Follow its fitted edge in
    # millimetres about the local knee axis without scaling the hinge again.
    for s in (-1, 1):
        b = side('shin', s)

        def course(z, cant, xy):
            return [(s*(153+x)*.001, y*.001, (z+cant*x)*.001) for x, y in xy]

        # A compressed, slightly inset bedding strip separates the two
        # painted parts. Its underside keys into the original blade by 2 mm.
        bed_low = course(492.0, .095, [
            (-56, -50), (-43, -83), (-12, -96.8), (21, -96.0),
            (49, -84), (59, -49), (53, -45), (-49, -45)])
        bed_high = course(496.8, .095, [
            (-53, -48), (-40.5, -79.5), (-11, -92.7), (20, -92.3),
            (47, -81), (57, -48), (51, -45), (-47, -45)])
        loft(b, 'Blade bedding', 'rubber', [bed_low, bed_high], .00065)

        # The top follows the output land rather than the whole width of
        # the guard. Every rear corner remains forward of the flexion sector.
        heel = course(496, .095, [
            (-55, -49), (-42, -81.5), (-12, -94.6), (21, -94),
            (49, -83), (59, -48), (52, -44), (-48, -44)])
        rise = course(516, .04, [
            (-46, -57), (-36, -78), (-12, -88), (16, -88),
            (39, -79), (48, -57), (41, -51), (-39, -51)])
        seat = course(526, 0, [
            (-40, -69), (-32, -76), (-13, -84), (13, -84),
            (32, -76), (40, -69), (35, -66), (-35, -66)])
        loft(b, 'Inclined tibial seat', 'blue', [heel, rise, seat], .00155)

        # Both counterbores follow the sloping facets, including their
        # left/right pitch difference. Leave the inspection pad unobscured.
        for i in (1, 3):
            a, c, d, e = heel[i], heel[i+1], rise[i], rise[i+1]
            centre = tuple((a[k]+c[k]+d[k]+e[k])*.25 for k in range(3))
            u = tuple(c[k]+e[k]-a[k]-d[k] for k in range(3))
            v = tuple(d[k]+e[k]-a[k]-c[k] for k in range(3))
            axis = tuple(s*(u[k-2]*v[k-1] - u[k-1]*v[k-2]) for k in range(3))
            length = sum(t*t for t in axis)**.5
            bolt(b, 'Seat lock', centre, tuple(t/length for t in axis), .00335)

