# -*- coding: utf-8 -*-
"""一键构建全部 Metro 自制模型：build_all.main(do_export)。
do_export=True：导出 14 个 GLB 到 Assets/Art/Props/MetroCustom/ 并写出 metro_materials.json。
do_export=False：只在 Blender 场景里沿 X 轴排开供 look 预览。"""
import sys
sys.dont_write_bytecode = True

import importlib
import metro_kit
import build_p0
import build_p1
import build_p2
import build_p3
import build_p4
for m in (metro_kit, build_p0, build_p1, build_p2, build_p3, build_p4):
    importlib.reload(m)

EXPORT_DIR = r'E:\Github\FYP\Assets\Art\Props\MetroCustom'


def main(do_export=False):
    metro_kit._ALL_MATS.clear()
    lines, roots = [], []
    for mod in (build_p0, build_p1, build_p2, build_p3, build_p4):
        out, rs = mod.build(do_export)
        lines += out
        roots += rs
    if do_export:
        n = metro_kit.dump_materials(EXPORT_DIR + r'\metro_materials.json')
        lines.append('materials json: %d entries' % n)
    else:
        metro_kit.park(roots, gap=6.5)
    return '\n'.join(lines)
