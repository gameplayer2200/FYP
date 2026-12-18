# -*- coding: utf-8 -*-
"""命令行 / 无界面导出（不需要开 Blender 界面，也不需要 MCP）：
    "E:\\Steam\\steamapps\\common\\Blender\\blender.exe" -b --python run_headless.py -- all
参数（可选）：all（默认，导出全部 GLB + metro_materials.json）| p3（只导出 v2 轨道规则的三件）。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
os.chdir(HERE)
sys.dont_write_bytecode = True

import bpy  # noqa: E402,F401
import metro_kit  # noqa: E402
import build_all  # noqa: E402
import build_p3  # noqa: E402

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
which = argv[0] if argv else 'all'

if which == 'p3':
    out, _ = build_p3.build(True)
    print('\n'.join(out))
else:
    print(build_all.main(True))
print('HEADLESS EXPORT DONE')
