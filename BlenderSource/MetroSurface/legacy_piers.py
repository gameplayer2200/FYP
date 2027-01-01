"""Low-level tunnel pier jacket. Mount at floor height 94.031, +Z to rails.

The source Exodus variant uses the unbroken EA01 column mesh. Its low collar
starts at 93.89, its six-metre shaft is narrower by .30 m on every face. The
two outer returns stop inside the tunnel wall. No change to the old collider.
"""


def _tunnel_pier():
    layer('TunnelPier')
    gap = ('181d25', 3)
    black = ('252933', 3)
    web = ('34414a', 3)
    enamel = ('40515c', 3)
    body = ('36454f', 3)
    iron = ('4d5359', 3)
    bright = ('71716d', 3)
    brass = ('9a7653', 3)
    oxide = ('69483e', 3)

    # Continuous folded profile. Truncate both rear returns beyond the wall.
    # Small bevels clear the square corners of the underlying EA01 castings.
    def ring(h, extent):
        a, b = extent, extent-.034
        return [(-a,h,-1.015),(-a,h,b),(-b,h,a),(b,h,a),(a,h,b),(a,h,-1.015)]

    previous = ring(0, 1.533)
    for y, radius, finish in (
            (.094,1.533,black), (.125,1.545,iron), (.164,1.545,web),
            (.19,1.530,iron), (.656,1.530,body), (.69,1.53,oxide),
            (.745,1.53,brass), (.762,1.53,black), (.81,1.547,web),
            (.852,1.547,iron), (.882,1.511,bright), (.882,1.252,web),
            (.91,1.236,iron), (1.029,1.236,black), (1.044,1.228,iron),
            (3.52,1.228,web), (3.53,1.226,black), (3.554,1.226,gap),
            (3.569,1.228,iron), (6.65,1.228,body), (6.68,1.24,iron),
            (6.797,1.24,black), (6.83,1.265,iron), (6.83,1.512,black),
            (6.86,1.533,web), (6.919,1.533,iron), (6.962,1.528,black),
            (7.68,1.528,body), (7.706,1.534,iron), (7.828,1.534,web),
            (7.853,1.532,black)):
        current = ring(y, radius)
        part(previous+current, [(i,i+1,i+7,i+6) for i in range(5)], finish)
        previous = current

    def face(side):
        # u along the face, d measured from the pillar centre. Local X points
        # toward the adjacent bay on the front, toward the wall on the right.
        def p(u, y, d):
            return (d*side,y,-u*side) if side else (u,y,d)

        def fold(u, y, d, w, h, thickness, finish):
            size = (thickness,h,w) if side else (w,h,thickness)
            box(p(u,y,d-thickness*.5),size,finish)

        def ink(u, y, d, w, h, finish):
            pts = [p(u+i*w, y+j*h, d) for i,j in
                   ((-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5))]
            part(pts, [(0,1,2,3)], finish)

        def stud(u, y, d):
            points = [p(u+.021*cos(j*pi/3), y+.021*sin(j*pi/3), d)
                      for j in range(6)]
            part(points, [tuple(range(6))], bright)

        # Small channels and joints, no extra light sources or arrows.
        mid = -.256*side
        foot_width = 2.39 if side else 2.86
        for s in (-1,1):
            u = mid + s*foot_width/6
            ink(u,.422,1.532,.018,.453,gap)
            ink(u,.704,1.532,.042,.081,body)
        for i in (-1,0,1):
            u = mid+i*foot_width/3
            ink(u,.426,1.532,foot_width/3-.164,.267,black)
            ink(u,.421,1.534,foot_width/3-.199,.22,web)
            for sign in (-1,1):
                stud(u+sign*(foot_width/6-.145),.423,1.536)
        # The narrow returns allow for the difference in wall depth between
        # the east and west mounts. Do not run ribs beyond either rear edge.
        c = -.219*side
        span = .75 if side else 1.023
        for s in (-1,1):
            u = c+s*span
            fold(u,3.844,1.267,.138,5.592,.046,black)
            fold(u,3.844,1.28,.059,5.565,.023,iron)
            for y in (1.223,3.54,6.47):
                fold(u,y,1.288,.173,.106,.034,web)
                stud(u,y,1.29)
        for y in (1.31,5.96):
            ink(c,y,1.23,span*2-.17,.077,black)
            ink(c,y+.024,1.232,span*2-.185,.016,iron)
        if side:
            # Recessed vertical faces on the two returns.
            ink(c,2.43,1.23,1.102,1.64,black)
            ink(c,2.43,1.232,1.06,1.573,body)
            for s in (-1,1):
                fold(c+s*.409,2.44,1.256,.056,1.294,.032,iron)
            return

        # Front inspection hatch with pressed lips, two hinges and a vent.
        fold(0,2.33,1.247,1.489,1.654,.022,black)
        fold(0,2.33,1.262,1.427,1.592,.022,iron)
        fold(0,2.33,1.271,1.372,1.538,.016,gap)
        fold(0,2.33,1.28,1.316,1.482,.017,enamel)
        ink(0,2.601,1.282,1.04,.62,gap)
        for i in range(6):
            fold(0,2.352+i*.098,1.307,.987,.043,.032,iron)
        for s in (-1,1):
            fold(-.67,2.33+s*.477,1.306,.093,.173,.058,web)
            for j in (-1,1):
                stud(s*.586,2.33+j*.668,1.282)
        fold(.54,2.068,1.31,.061,.139,.039,black)
        ink(-.235,1.901,1.282,.544,.144,web)
        for i in range(3):
            ink(-.378+i*.139,1.902,1.284,.092,.032,brass if i==0 else bright)

    for orientation in (-1,0,1):
        face(orientation)


_tunnel_pier()
