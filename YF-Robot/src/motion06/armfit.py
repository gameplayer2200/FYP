"""UAL to YF constrained arm fit. Load with kin.py and gesture.py in scope."""


def give_arm(T, m, s):
    """Drive one rigid arm from world-space UAL joint positions in metres.

    Mutates T through axarm and returns the same four controls for comparison.
    Finger poses are left to the caller. No previous-frame state is required.
    """
    import math
    import numpy as np

    if s not in (1, -1):
        raise ValueError('s must be 1 (left) or -1 (right)')
    suffix = '_l' if s > 0 else '_r'
    chest_inv = np.asarray(T['chest'], dtype=float)[:3, :3].T

    def pos(name):
        return np.asarray(m[name+suffix], dtype=float)[:3, 3]

    def unit(a):
        return a / max(1.e-10, np.linalg.norm(a))

    def cross(a, b):
        return np.array((a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2],
                         a[0]*b[1]-a[1]*b[0]))

    def rotate(n, angle):
        x, y, z = n
        c, st = math.cos(angle), math.sin(angle)
        return (c*np.eye(3) + (1.-c)*np.outer(n, n) +
                st*np.array(((0., -z, y), (z, 0., -x), (-y, x, 0.))))

    def rx(a):
        c, st = math.cos(a), math.sin(a)
        return np.array(((1., 0., 0.), (0., c, -st), (0., st, c)))

    # Measured rig segment vectors. The mechanical shoulder's X station
    # cannot change, and the forearm's rest angle is already flexed ~19 deg.
    a, b, c = (np.asarray(Dg(side(k, s)), dtype=float)
               for k in ('upper', 'fore', 'hand'))
    u, v = b-a, c-b
    axis = unit(u)
    x = np.array((1., 0., 0.))
    shoulder, elbow, wrist = pos('upperarm'), pos('lowerarm'), pos('hand')
    U = unit(chest_inv @ (elbow-shoulder))
    V = unit(chest_inv @ (wrist-elbow))
    E = U*np.linalg.norm(u)
    W = E + V*np.linalg.norm(v)

    # The YF chest is wider than the source. Near the ribs keep the wrist
    # outboard, then blend away that restriction as the hand extends.
    reach = min(1., max(0., (abs(W[1])-.145)/.225))
    reach = reach*reach*(3.-2.*reach)
    near = .332 - .258*reach
    offset = s*(a[0]+W[0]) - near
    W[0] = s*(near + .5*(offset+math.hypot(offset, .012))) - a[0]
    # A purely lateral source reach is singular for this shoulder. Carry
    # the unattainable sideways extension into a forward arc continuously.
    overflow = max(0., s*W[0]-.245)
    W[1] -= .80*overflow
    W[2] -= .16*overflow
    W[0] = min(.334, max(-.334, W[0]))

    # Analytical seed: project humerus onto the pitch circle, then estimate
    # axial roll from the forearm's lateral movement at that flexion.
    pitch = math.atan2(E[1]-.37*overflow, -E[2]+.008) - math.atan2(u[1], -u[2])
    if pitch > math.radians(128.):
        pitch -= 2.*math.pi
    flex = (math.acos(max(-1., min(1., U@V))) -
            math.acos(max(-1., min(1., axis@unit(v)))))
    flex = max(0., min(math.radians(109.), flex))
    p = rx(-flex) @ v
    roll = math.asin(max(-.96, min(.96,
                        (W[0]-u[0]-p[0])/min(-.02, cross(axis, p)[0]))))
    lower, upper = np.radians(((-166., -88., 0.), (78., 88., 109.5)))
    q = np.clip((pitch, roll, flex), lower, upper)
    preferred = np.array((q[0], q[1]*.46, q[2]))
    penalty = np.array((.026, .041, .036))**2

    # Three DOF only: housing pitch, axial upper roll and elbow hinge.
    # Derivatives are rotations about the instantaneous axes, in radians.
    def fk(q):
        D = rx(q[0])
        R = D @ rotate(axis, q[1])
        F = R @ rx(-q[2])
        return D @ u, F @ v, R, F

    for _ in range(7):
        e, f, R, F = fk(q)
        w = e+f
        J = np.column_stack((cross(x, w), cross(R@axis, f), -cross(R@x, f)))
        de = cross(x, e)
        H = J.T@J + np.diag(penalty+.00065)
        g = J.T@(W-w) + penalty*(preferred-q)
        H[0, 0] += .24*(de@de)
        g[0] += .24*(de@(E-e))
        # Re-solve at a hard stop so a saturated hinge cannot absorb an
        # adjustment that the other two motors still have room to make.
        dq = np.linalg.solve(H, g)
        for _active in range(2):
            stop = (((q <= lower+1.e-8) & (dq < 0.)) |
                    ((q >= upper-1.e-8) & (dq > 0.)))
            if not stop.any():
                break
            H[stop, :] = np.eye(3)[stop]
            g[stop] = 0.
            dq = np.linalg.solve(H, g)
        candidate = np.clip(q+np.clip(dq, -.34, .34), lower, upper)
        if np.max(np.abs(candidate-q)) < 1.e-5:
            q = candidate
            break
        q = candidate

    # Estimate palm orientation from the source knuckles, independent of
    # the FBX bone-roll convention. Only the wrist is changed here.
    F = fk(q)[3]
    hand = rx(math.radians(2.)) @ rotate((0., 0., 1.), math.radians(s*8.))
    if all(k+suffix in m for k in ('index_01', 'middle_01', 'ring_01')):
        i, j, k = pos('index_01'), pos('middle_01'), pos('ring_01')
        local = F.T @ chest_inv
        d = unit(local @ ((i+j+k)/3.-wrist))
        across = local @ (k-i)
        spread = unit(across - d*(across@d))
        if np.linalg.norm(spread) > .9 and np.linalg.norm(d) > .9:
            n = cross((0., 0., -1.), d)
            angle = min(math.radians(35.), math.atan2(np.linalg.norm(n), -d[2]))
            swing = (rotate(unit(n), angle) if np.linalg.norm(n) > 1.e-7
                     else np.eye(3))
            lateral = swing.T @ spread
            twist = math.atan2(-lateral[0], max(.28, lateral[1]))
            hand = swing @ rotate((0., 0., 1.), twist)
    controls = (*map(math.degrees, q), Matrix(hand.tolist()).to_4x4())
    axarm(T, s, *controls)
    return controls
