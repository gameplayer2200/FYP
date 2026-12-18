# -*- coding: utf-8 -*-
"""Metro 自制模型工具库（在 Blender 内经 MCP 执行）。

坐标约定：所有接口一律传 **Unity 局部坐标**（+X 右 / +Y 上 / +Z 前）。
glTFast 导入时会把 X 轴镜像（右手系 → 左手系，实测 Unity = (-x, y, z)），所以这里预先镜像：
内部换算到 Blender 空间 (bx, by, bz) = (-ux, -uz, uy)，导出 +Y up 后在 Unity 里与作者坐标完全一致。

材质约定：与场景同源——直接采样 PixelDrift Metro 的像素图集
`Assets/Art/Worlds/Metro/Textures/PixelArt---EA01-Metro_Diff_clean.png`（2048²，Point 采样），
每个材质 = 图集里的一个瓦片；UV 两种模式：
  planar —— 按面主轴做平面投影，单位 = 「米 / tm」，一个 1.0 对应瓦片重复一次（可平铺的大面）；
  face   —— 每个面各自把瓦片铺满 0..1（贴花 / 板材 / 海报，从外侧看绝不镜像）。
Unity 侧由 metro_materials.json 自动生成同名 Standard 材质（_MainTex_ST = 瓦片位置）。

用法（每个 build_*.py）：
    K = Kit("MetroCarriage")
    K.box(MAT, (x,y,z), (sx,sy,z))   K.quad(MAT, (x,y,z), (w,h), rot)   # 海报/标牌贴花
    objs = K.finish(col, root)       # 按材质合并网格（控制 draw call）并挂到根节点
"""
import json
import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix

C3 = Matrix(((-1.0, 0.0, 0.0), (0.0, 0.0, -1.0), (0.0, 1.0, 0.0)))  # Unity(作者) -> Blender（含 X 预镜像）
ATLAS = 'PixelArt---EA01-Metro_Diff_clean'
ATLAS_PATH = r'E:\Github\FYP\Assets\Art\Worlds\Metro\Textures\PixelArt---EA01-Metro_Diff_clean.png'
ATLAS_SIZE = 2048.0
_ALL_MATS = {}


def srgb(h):
    """'#RRGGBB' -> 线性 RGB 三元组。"""
    h = h.lstrip('#')
    out = []
    for i in (0, 2, 4):
        c = int(h[i:i + 2], 16) / 255.0
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return tuple(out)


def _inp(bsdf, *names):
    for n in names:
        if n in bsdf.inputs:
            return bsdf.inputs[n]
    return None


class Mat(object):
    """一套材质参数：Blender 预览与 Unity Standard 材质共用这一份数据。"""

    def __init__(self, name, hexcol='#FFFFFF', metallic=0.0, rough=0.7, emit=None, strength=0.0,
                 tile=None, tm=1.0, uv='planar'):
        self.name = name
        self.hex = hexcol.lstrip('#')
        self.color = srgb(hexcol)
        self.metallic = metallic
        self.rough = rough
        self.emit = emit                 # None | '#RRGGBB' | 'tex'（用贴图颜色发光）
        self.strength = strength
        self.tile = tile                 # (X, Ytop, W, H) 图集像素
        self.tm = tm                     # planar：瓦片长边覆盖的米数（两轴各按像素数换算，纹素保持正方形）
        self.uvmode = (uv if tile else None)
        if tile:
            long_side = float(max(tile[2], tile[3]))
            self.tu = tm * tile[2] / long_side
            self.tv = tm * tile[3] / long_side
        else:
            self.tu = self.tv = tm
        self.blender = None
        _ALL_MATS[name] = self

    def st(self):
        """瓦片在图集里的 (scaleU, scaleV, offsetU, offsetV)，内缩半个纹素防串色。"""
        X, Y, W, H = self.tile
        return ((W - 1) / ATLAS_SIZE, (H - 1) / ATLAS_SIZE,
                (X + 0.5) / ATLAS_SIZE, 1.0 - (Y + H - 0.5) / ATLAS_SIZE)

    def data(self):
        if self.blender is not None:
            return self.blender
        m = bpy.data.materials.get(self.name) or bpy.data.materials.new(self.name)
        m.use_nodes = True
        nt = m.node_tree
        b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
        _inp(b, 'Metallic').default_value = self.metallic
        _inp(b, 'Roughness').default_value = self.rough
        if self.tile:
            img = bpy.data.images.get(ATLAS) or bpy.data.images.load(ATLAS_PATH)
            tc = nt.nodes.new('ShaderNodeTexCoord')
            mp = nt.nodes.new('ShaderNodeMapping')
            tx = nt.nodes.new('ShaderNodeTexImage')
            tx.image = img
            tx.interpolation = 'Closest'
            tx.extension = 'REPEAT'
            su, sv, ou, ov = self.st()
            mp.inputs['Scale'].default_value = (su, sv, 1.0)
            mp.inputs['Location'].default_value = (ou, ov, 0.0)
            nt.links.new(tc.outputs['UV'], mp.inputs['Vector'])
            nt.links.new(mp.outputs['Vector'], tx.inputs['Vector'])
            col_out = tx.outputs['Color']
            if self.hex.lower() != 'ffffff':          # 有色 tint：贴图 × 颜色（对应 Unity 的 _Color）
                mix = nt.nodes.new('ShaderNodeMix')
                mix.data_type = 'RGBA'
                mix.blend_type = 'MULTIPLY'
                mix.inputs['Factor'].default_value = 1.0
                rgba_in = [s for s in mix.inputs if s.type == 'RGBA']
                rgba_in[1].default_value = (*self.color, 1.0)
                nt.links.new(tx.outputs['Color'], rgba_in[0])
                col_out = [s for s in mix.outputs if s.type == 'RGBA'][0]
            nt.links.new(col_out, _inp(b, 'Base Color'))
            if self.emit == 'tex':
                nt.links.new(tx.outputs['Color'], _inp(b, 'Emission Color', 'Emission'))
                _inp(b, 'Emission Strength').default_value = self.strength
            else:
                _inp(b, 'Emission Strength').default_value = 0.0
        else:
            _inp(b, 'Base Color').default_value = (*self.color, 1.0)
            if self.emit and self.emit != 'tex':
                _inp(b, 'Emission Color', 'Emission').default_value = (*srgb(self.emit), 1.0)
                _inp(b, 'Emission Strength').default_value = self.strength
            else:
                _inp(b, 'Emission Strength').default_value = 0.0
        m.diffuse_color = (*self.color, 1.0)
        self.blender = m
        return m

    def to_json(self):
        return {
            'name': self.name, 'color': self.hex, 'metallic': self.metallic, 'roughness': self.rough,
            'emit': (self.emit if isinstance(self.emit, str) else None), 'strength': self.strength,
            'atlas': (ATLAS if self.tile else None),
            'tile': (list(self.tile) if self.tile else None), 'mode': (self.uvmode or 'flat'),
        }


def dump_materials(path):
    """把全部材质参数写成 JSON，供 Unity 侧 MetroSceneDev.Stage8 生成 Standard 材质。"""
    data = [m.to_json() for m in sorted(_ALL_MATS.values(), key=lambda x: x.name)]
    with open(path, 'w', encoding='utf-8') as f:
        json.dump(data, f, ensure_ascii=False, indent=1)
    return len(data)


def rot_u(pitch=0.0, yaw=0.0, roll=0.0):
    """Unity 欧拉角（度，Z-X-Y 顺序）→ Unity 坐标系下的 3x3 旋转矩阵。"""
    p, y, r = (math.radians(a) for a in (pitch, yaw, roll))

    def R(axis, a):
        c, s = math.cos(a), math.sin(a)
        if axis == 'x':
            return Matrix(((1, 0, 0), (0, c, -s), (0, s, c)))
        if axis == 'y':
            return Matrix(((c, 0, s), (0, 1, 0), (-s, 0, c)))
        return Matrix(((c, -s, 0), (s, c, 0), (0, 0, 1)))

    return R('y', y) @ R('x', p) @ R('z', r)


class Kit(object):
    def __init__(self, name, node=None, origin=(0.0, 0.0, 0.0)):
        self.name = name
        self.node = node              # None = 主体；否则是带独立原点的子节点（门板 / 拉杆 / 屏幕）
        self.origin = Vector(origin)  # 该节点原心在 Kit 根坐标下的位置
        self.groups = {}
        self.frames = []

    # ---------- 变换栈 ----------
    def _local(self, c, rot):
        Rb = (C3 @ rot_u(*rot) @ C3.inverted()).to_4x4()
        return Matrix.Translation(C3 @ Vector(c)) @ Rb

    def _M(self, c=(0, 0, 0), rot=(0, 0, 0)):
        M = self._local(c, rot)
        for f in reversed(self.frames):
            M = f @ M
        return M

    def _pt(self, p):
        return self._M(p).to_translation()

    def push(self, origin=(0, 0, 0), rot=(0, 0, 0)):
        """之后的所有零件先摆到这个局部坐标系里（整套一起旋转 / 平移）。"""
        self.frames.append(self._local(origin, rot))

    def pop(self):
        self.frames.pop()

    # ---------- 合并 ----------
    def _commit(self, mat, bm):
        if mat.name not in self.groups:
            self.groups[mat.name] = (mat, bmesh.new())
        g = self.groups[mat.name][1]
        tmp = bpy.data.meshes.new('_mc_tmp')
        bm.to_mesh(tmp)
        g.from_mesh(tmp)
        bpy.data.meshes.remove(tmp)
        bm.free()

    # ---------- UV ----------
    @staticmethod
    def _uvplanar(bm, tu, tv):
        uv = bm.loops.layers.uv.verify()
        for f in bm.faces:
            n = f.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            for l in f.loops:
                co = l.vert.co                      # (-ux, -uz, uy)
                if ax == 0:
                    l[uv].uv = (-co.y / tu, co.z / tv)
                elif ax == 1:
                    l[uv].uv = (-co.x / tu, co.z / tv)
                else:
                    l[uv].uv = (-co.x / tu, -co.y / tv)

    @staticmethod
    def _uvface(bm):
        uv = bm.loops.layers.uv.verify()
        for f in bm.faces:
            n = f.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            sgn = 1.0 if n[ax] >= 0.0 else -1.0
            if ax == 0:      # 作者 ±X：u = ±BlenderY(= 作者 -Z), v = BlenderZ(作者Y)
                ua, va, us, vs = 1, 2, sgn, 1.0
            elif ax == 1:    # 作者 ±Z：u = ∓BlenderX, v = BlenderZ
                ua, va, us, vs = 0, 2, -sgn, 1.0
            else:            # 作者 ±Y：u = ∓BlenderX, v = -BlenderY
                ua, va, us, vs = 0, 1, -sgn, -1.0
            usl = [l.vert.co[ua] * us for l in f.loops]
            vsl = [l.vert.co[va] * vs for l in f.loops]
            umin, umax = min(usl), max(usl)
            vmin, vmax = min(vsl), max(vsl)
            du = (umax - umin) or 1.0
            dv = (vmax - vmin) or 1.0
            for l, a, b in zip(f.loops, usl, vsl):
                l[uv].uv = ((a - umin) / du, (b - vmin) / dv)

    def _uv(self, bm, mat):
        if mat.tile is None or mat.uvmode is None:
            return
        bm.normal_update()
        if mat.uvmode == 'face':
            self._uvface(bm)
        else:
            self._uvplanar(bm, mat.tu, mat.tv)

    # ---------- 图元 ----------
    def box(self, mat, c, s, rot=(0, 0, 0), bevel=0.0, seg=1, uv=None):
        """盒子：中心 + 尺寸（米）。uv=None 用材质默认模式；'face'/'planar'/False 可临时覆盖。"""
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.scale(bm, vec=Vector((s[0], s[2], s[1])), verts=bm.verts)
        if bevel > 0:
            bmesh.ops.bevel(bm, geom=bm.verts[:] + bm.edges[:], offset=bevel, offset_type='OFFSET',
                            segments=seg, profile=0.5, affect='EDGES', clamp_overlap=True)
        mode = mat.uvmode if uv is None else (uv or None)
        if mode:
            bm.normal_update()
            if mode == 'face':
                self._uvface(bm)
            else:
                self._uvplanar(bm, mat.tu, mat.tv)
        bmesh.ops.transform(bm, matrix=self._M(c, rot), verts=bm.verts)
        self._commit(mat, bm)

    _AXIS_PRE = {'Y': Matrix.Identity(4), 'X': Matrix.Rotation(math.pi / 2, 4, 'Y'),
                 'Z': Matrix.Rotation(math.pi / 2, 4, 'X')}

    def cyl(self, mat, c, r, h, seg=12, axis='Y', rot=(0, 0, 0), r2=None):
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg,
                              radius1=r, radius2=(r if r2 is None else r2), depth=h)
        bmesh.ops.transform(bm, matrix=self._AXIS_PRE[axis], verts=bm.verts)
        self._uv(bm, mat)
        bmesh.ops.transform(bm, matrix=self._M(c, rot), verts=bm.verts)
        self._commit(mat, bm)

    def sphere(self, mat, c, r, sc=(1.0, 1.0, 1.0), rot=(0, 0, 0), seg=12):
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=max(3, seg // 2), radius=r)
        bmesh.ops.scale(bm, vec=Vector((sc[0], sc[2], sc[1])), verts=bm.verts)
        self._uv(bm, mat)
        bmesh.ops.transform(bm, matrix=self._M(c, rot), verts=bm.verts)
        self._commit(mat, bm)

    def tube(self, mat, p0, p1, r, seg=8):
        """两点之间的圆管（端点传 Unity 坐标）。"""
        a, b = self._pt(p0), self._pt(p1)
        d = b - a
        L = d.length
        if L < 1e-6:
            return
        q = Vector((0.0, 0.0, 1.0)).rotation_difference(d.normalized())
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg,
                              radius1=r, radius2=r, depth=L)
        bmesh.ops.transform(bm, matrix=Matrix.Translation((a + b) * 0.5) @ q.to_matrix().to_4x4(),
                            verts=bm.verts)
        self._commit(mat, bm)

    def cable(self, mat, pts, r, seg=6, closed=False, joints=True):
        """折线缆绳：相邻点连管，中间节点补小球堵缝。"""
        n = len(pts)
        for i in range(n - 1):
            self.tube(mat, pts[i], pts[i + 1], r, seg)
        if closed and n > 2:
            self.tube(mat, pts[-1], pts[0], r, seg)
        if joints:
            rng = range(1, n - 1) if not closed else range(n)
            for i in rng:
                self.sphere(mat, pts[i], r, seg=6)

    def quad(self, mat, c, size, rot=(0, 0, 0), both=False):
        """单面贴花（法线 = 局部 +Z，被 rot 旋转）：UV 0..1 铺满材质瓦片。both=True 背面再补一张。"""
        w, h = size[0] * 0.5, size[1] * 0.5
        pts = [(-w, -h, 0.0), (w, -h, 0.0), (w, h, 0.0), (-w, h, 0.0)]
        # Unity（左手系）里站在作者 +Z 看向 -Z 时「右」= -X：贴花的 u 轴必须朝作者 -X，文字才不镜像
        uvs = [(1.0, 0.0), (0.0, 0.0), (0.0, 1.0), (1.0, 1.0)]
        bm = bmesh.new()
        M = self._M(c, rot)
        vs = [bm.verts.new(M @ (C3 @ Vector(p))) for p in pts]
        f = bm.faces.new(vs)
        bm.normal_update()
        want = M.to_3x3() @ (C3 @ Vector((0.0, 0.0, 1.0)))
        if f.normal.dot(want) < 0.0:
            f.normal_flip()
        uv_of = {vs[i]: uvs[i] for i in range(4)}
        uvl = bm.loops.layers.uv.verify()
        for l in f.loops:
            l[uvl].uv = uv_of[l.vert]
        # 记下「这张贴花该朝哪边」：finish() 里的 recalc_face_normals 对孤立单面会乱翻，
        # 用两个辅助 UV 层把目标法线编码进去（x,y 存 'kn'，z 存 'knz'；非贴花的面保持 (0,0)）
        kn = bm.loops.layers.uv.get('kn') or bm.loops.layers.uv.new('kn')
        kz = bm.loops.layers.uv.get('knz') or bm.loops.layers.uv.new('knz')
        wn = want.normalized()
        for l in f.loops:
            l[kn].uv = (wn.x * 0.5 + 0.5, wn.y * 0.5 + 0.5)
            l[kz].uv = (wn.z * 0.5 + 0.5, 1.0)
        if both:
            f2 = bm.faces.new(list(reversed(vs)))
            for l in f2.loops:
                l[uvl].uv = uv_of[l.vert]
            for l in f2.loops:
                l[kn].uv = (-wn.x * 0.5 + 0.5, -wn.y * 0.5 + 0.5)
                l[kz].uv = (-wn.z * 0.5 + 0.5, 1.0)
        self._commit(mat, bm)

    def prism(self, mat, poly, plane='XY', t0=0.0, t1=0.1, c=(0, 0, 0), rot=(0, 0, 0)):
        """多边形沿第三轴拉伸成实体。poly = 平面内二维点列；plane 为两个在内的轴。"""
        def P(a, b, t):
            if plane == 'XY':
                return (a, b, t)
            if plane == 'XZ':
                return (a, t, b)
            return (t, a, b)
        bm = bmesh.new()
        bot = [bm.verts.new(self._pt(P(a, b, t0))) for (a, b) in poly]
        top = [bm.verts.new(self._pt(P(a, b, t1))) for (a, b) in poly]
        bm.faces.new(bot[::-1])
        bm.faces.new(top)
        n = len(poly)
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((bot[i], bot[j], top[j], top[i]))
        self._uv(bm, mat)
        bmesh.ops.transform(bm, matrix=self._M(c, rot), verts=bm.verts)
        self._commit(mat, bm)

    def lathe(self, mat, profile, c=(0, 0, 0), seg=12, rot=(0, 0, 0), sc=(1.0, 1.0, 1.0), hem_jitter=0.0):
        """绕 Unity Y 轴旋转成体。profile = [(半径, 高度), ...] 自下而上；sc = (X, Y, Z) 椭圆缩放。"""
        bm = bmesh.new()
        rings = []
        for (r, y) in profile:
            if r < 1e-5:
                v = bm.verts.new(self._pt((0.0, y, 0.0)))
                rings.append([v] * seg)
            else:
                ring = []
                for k in range(seg):
                    a = 2.0 * math.pi * k / seg
                    yy = y + (hem_jitter if (k % 2 == 1 and y <= profile[0][1] + 1e-6) else 0.0)
                    ring.append(bm.verts.new(self._pt((r * math.cos(a) * sc[0], yy, r * math.sin(a) * sc[2]))))
                rings.append(ring)
        for i in range(len(rings) - 1):
            A, B = rings[i], rings[i + 1]
            for k in range(seg):
                k2 = (k + 1) % seg
                uq = []
                for v in (A[k], A[k2], B[k2], B[k]):
                    if v not in uq:
                        uq.append(v)
                if len(uq) >= 3:
                    bm.faces.new(uq)
        if profile[0][0] > 1e-5:
            bm.faces.new(rings[0][::-1])
        if profile[-1][0] > 1e-5:
            bm.faces.new(rings[-1])
        self._uv(bm, mat)
        bmesh.ops.transform(bm, matrix=self._M(c, rot), verts=bm.verts)
        self._commit(mat, bm)

    # ---------- 输出 ----------
    def finish(self, col, root):
        objs = []
        for mname in list(self.groups.keys()):
            mat, bm = self.groups[mname]
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            # 贴花面（quad() 写了目标法线的）按记录的方向摆正，不被 recalc 带偏
            kn = bm.loops.layers.uv.get('kn')
            kz = bm.loops.layers.uv.get('knz')
            if kn is not None and kz is not None:
                for f in bm.faces:
                    l0 = f.loops[0]
                    u, v = l0[kn].uv
                    if abs(u) < 1e-6 and abs(v) < 1e-6:
                        continue
                    want = Vector((u * 2.0 - 1.0, v * 2.0 - 1.0, l0[kz].uv[0] * 2.0 - 1.0))
                    if f.normal.dot(want) < 0.0:
                        f.normal_flip()
            me = bpy.data.meshes.new('%s_%s_%s' % (self.name, self.node or 'Body', mname))
            bm.to_mesh(me)
            bm.free()
            me.materials.append(mat.data())
            ob = bpy.data.objects.new('%s_%s_%s' % (self.name, self.node or 'Body', mname), me)
            col.objects.link(ob)
            ob.parent = root
            if self.node:
                ob.location = C3 @ self.origin
            objs.append(ob)
        self.groups = {}
        return objs


def collection(name):
    """取得（并清空重建）一个场景集合，保证重复构建幂等。"""
    col = bpy.data.collections.get(name)
    if col is not None:
        for ob in list(col.all_objects):
            me = ob.data if ob.type == 'MESH' else None
            bpy.data.objects.remove(ob, do_unlink=True)
            if me is not None and me.users == 0:
                bpy.data.meshes.remove(me)
        bpy.data.collections.remove(col)
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    return col


def make_root(name, col):
    root = bpy.data.objects.new(name, None)
    col.objects.link(root)
    return root


def tris(objs):
    return sum(len(p.vertices) - 2 for ob in objs if ob.type == 'MESH' for p in ob.data.polygons)


def park(roots, gap=6.0):
    """预览用：把各套模型的子物体沿 X 轴平移排开（导出前必须 unpark 归位）。"""
    for i, r in enumerate(roots):
        for ob in r.children:
            if ob.type != 'MESH':
                continue
            if '_mc_home' not in ob:
                ob['_mc_home'] = list(ob.location)
            home = ob['_mc_home']
            ob.location = (home[0] + i * gap, home[1], home[2])


def unpark(roots):
    for r in roots:
        for ob in r.children:
            if ob.type == 'MESH' and '_mc_home' in ob:
                h = ob['_mc_home']
                ob.location = (h[0], h[1], h[2])


def export(objs, filename, export_dir):
    """把 objs（含根节点）导出成 GLB（Y up、仅选中对象、不内嵌贴图——Unity 侧用图集材质）。"""
    os.makedirs(export_dir, exist_ok=True)
    path = os.path.join(export_dir, filename)
    for ob in bpy.context.view_layer.objects:
        ob.select_set(False)
    for ob in objs:
        ob.select_set(True)
    kw = dict(filepath=path, export_format='GLB', use_selection=True, export_apply=True,
              export_yup=True, export_materials='EXPORT', export_image_format='NONE',
              export_cameras=False, export_lights=False, export_texcoords=True,
              export_normals=True, export_animations=False)
    valid = set(bpy.ops.export_scene.gltf.get_rna_type().properties.keys())
    bpy.ops.export_scene.gltf(**{k: v for k, v in kw.items() if k in valid})
    return path, os.path.getsize(path)


# ---------- 图集瓦片表（X, Ytop, W, H；坐标见 PortalDumps/metro_atlas_tiles.png）----------
TILES = {
    'asphalt': (72, 744, 240, 184), 'walldark': (218, 1202, 120, 72), 'panel': (106, 1560, 106, 228),
    'panel_b': (212, 1560, 113, 320), 'steel': (736, 325, 170, 88), 'vent': (736, 452, 170, 96),
    'crate': (1286, 1459, 103, 100), 'crate_b': (1074, 1746, 115, 108), 'door': (1270, 866, 160, 240),
    'train': (1424, 1464, 116, 346), 'ad_a': (1576, 22, 304, 158), 'ad_b': (1576, 462, 304, 158),
    'ad_t': (1576, 240, 304, 165), 'exit_g': (1430, 368, 120, 62), 'exit_r': (1692, 1926, 194, 90),
    'tri': (905, 225, 100, 66), 'logo': (1442, 864, 147, 180), 'hazard': (1646, 1469, 50, 345),
    'tool': (900, 672, 124, 88), 'oicon': (704, 672, 84, 88), 'cyan': (608, 28, 92, 112),
    'teal': (672, 835, 132, 128), 'wood': (952, 835, 128, 128), 'clock': (1212, 1746, 164, 86),
    'bricks': (1072, 1864, 512, 160), 'barrel': (1439, 1274, 97, 130), 'fan': (1099, 700, 140, 135),
}
T = TILES


def palette():
    """Metro 自制材质总表。图集瓦片材质名以 _Face 结尾的按面铺满，其余 planar 平铺。"""
    P = Mat
    pal = {
        # —— 图集瓦片 ——
        'MC_DarkPanel': P('MC_DarkPanel', tile=T['walldark'], tm=1.45),          # 深藏青墙砖（纹素 ≈1.2cm）
        'MC_BodyPanel': P('MC_BodyPanel', tile=T['panel'], tm=2.5),              # 蓝灰钢板（车壳 / 柜体）
        'MC_BodyPanelB': P('MC_BodyPanelB', tile=T['panel_b'], tm=3.4),
        'MC_TrainPanel': P('MC_TrainPanel', tile=T['train'], tm=4.0),            # 带竖槽的深色车侧板
        'MC_Roof': P('MC_Roof', tile=T['asphalt'], tm=4.4),
        'MC_Floor': P('MC_Floor', tile=T['asphalt'], tm=3.6),
        'MC_SteelFace': P('MC_SteelFace', tile=T['steel'], uv='face'),
        'MC_VentFace': P('MC_VentFace', tile=T['vent'], uv='face'),
        'MC_Crate': P('MC_Crate', tile=T['crate'], uv='face'),
        'MC_CrateB': P('MC_CrateB', tile=T['crate_b'], uv='face'),
        'MC_DoorFace': P('MC_DoorFace', '#8A9099', tile=T['door'], uv='face'),   # 图集钢板门，压暗避免夜里过亮
        'MC_Hazard': P('MC_Hazard', tile=T['hazard'], tm=3.6),                 # 斜纹警示带（可平铺）
        'MC_AdA': P('MC_AdA', tile=T['ad_a'], uv='face', emit='tex', strength=0.5),
        'MC_AdB': P('MC_AdB', tile=T['ad_b'], uv='face', emit='tex', strength=0.5),
        'MC_AdT': P('MC_AdT', tile=T['ad_t'], uv='face', emit='tex', strength=0.5),
        'MC_ExitG': P('MC_ExitG', tile=T['exit_g'], uv='face', emit='tex', strength=0.9),
        'MC_ExitR': P('MC_ExitR', tile=T['exit_r'], uv='face', emit='tex', strength=0.9),
        'MC_Tri': P('MC_Tri', tile=T['tri'], uv='face'),
        'MC_Logo': P('MC_Logo', tile=T['logo'], uv='face', emit='tex', strength=0.6),
        'MC_Tool': P('MC_Tool', tile=T['tool'], uv='face'),
        'MC_Oicon': P('MC_Oicon', tile=T['oicon'], uv='face', emit='tex', strength=0.4),
        'MC_CyanFace': P('MC_CyanFace', tile=T['cyan'], uv='face', emit='tex', strength=0.8),
        'MC_BrickFace': P('MC_BrickFace', tile=T['bricks'], tm=6.0),
        'MC_Clock': P('MC_Clock', tile=T['clock'], uv='face', emit='tex', strength=0.8),   # 站钟钟面（微发光）
        'MC_ArcadeScreen': P('MC_ArcadeScreen', '#05070A', 0.0, 0.35, emit='#39F2C8', strength=0.6),  # 街机屏幕（运行时换自发光贴图）
        'MC_ArcadeMarquee': P('MC_ArcadeMarquee', tile=T['ad_t'], uv='face', emit='tex', strength=0.6),  # 街机灯箱（Unity 里换成生成的标题图）
        # —— 纯色（对齐图集调色板）——
        'MC_Steel': P('MC_Steel', '#1B202A', 0.5, 0.6),
        'MC_SteelMid': P('MC_SteelMid', '#4A5566', 0.55, 0.5),
        'MC_Yellow': P('MC_Yellow', '#D9A21B', 0.05, 0.6),
        'MC_Orange': P('MC_Orange', '#E5891F', 0.0, 0.65),
        'MC_Glass': P('MC_Glass', '#070A10', 0.4, 0.1),
        'MC_Seat': P('MC_Seat', '#6E2438', 0.0, 0.8),
        'MC_Brass': P('MC_Brass', '#A8894F', 0.85, 0.4),
        'MC_Copper': P('MC_Copper', '#B87333', 0.9, 0.35),
        'MC_Ceramic': P('MC_Ceramic', '#D8D2C4', 0.0, 0.4),
        'MC_Cream': P('MC_Cream', '#D9CFB4', 0.0, 0.7),
        'MC_Rubber': P('MC_Rubber', '#0E0F11', 0.0, 0.8),
        'MC_Rust': P('MC_Rust', '#6B3A22', 0.1, 0.92),
        'MC_WoodDark': P('MC_WoodDark', '#4A331E', 0.0, 0.9),
        'MC_Knob': P('MC_Knob', '#B3261E', 0.0, 0.5),
        'MC_TealPaint': P('MC_TealPaint', '#1F4A46', 0.15, 0.6),
        'MC_Shadow': P('MC_Shadow', '#05070A', 0.0, 1.0),
        'MC_Cable': P('MC_Cable', '#B3261E', 0.05, 0.6),
        # —— 自发光 ——
        'MC_LampWarm': P('MC_LampWarm', '#FFF0C2', 0.0, 0.4, emit='#FFE2A8', strength=1.0),
        'MC_LampRed': P('MC_LampRed', '#FF2D1E', 0.0, 0.4, emit='#FF2D1E', strength=1.0),
        'MC_LampAmber': P('MC_LampAmber', '#FFB347', 0.0, 0.4, emit='#FFB347', strength=1.0),
        'MC_LampCyan': P('MC_LampCyan', '#9FF3FF', 0.0, 0.4, emit='#9FF3FF', strength=1.0),
        'MC_Screen': P('MC_Screen', '#39F2C8', 0.0, 0.35, emit='#39F2C8', strength=1.0),
        'MC_Bulb': P('MC_Bulb', '#EFFFFA', 0.0, 0.4, emit='#CFFFEF', strength=1.0),
        'MC_FloppyBody': P('MC_FloppyBody', '#1B2438', 0.1, 0.6, emit='#0C2A3A', strength=0.9),
        'MC_FloppyGlow': P('MC_FloppyGlow', '#39F2C8', 0.0, 0.4, emit='#39F2C8', strength=1.0),
    }
    return pal
