"""Blender MCP build entry. Append a local v05 review model in an empty session.
No operators run on import. Write products only under this project's YF-Robot.
"""
from pathlib import Path
import bpy, os, math, json, types, hashlib
from math import degrees,radians,cos,sin,acos,sqrt,atan2,pi
from mathutils import Matrix, Vector, Quaternion
import numpy as np
D=Path('E:/Github/FYP/YF-Robot')
M=D/'src'/'motion06'
work=D/'work'/'06'
BASE_SHA='7ba8d9eee5b1a9a624e0eb72ee015fea4a4d5210ef42337fa07a3307722213ce'
def _part06(path,namespace):
    exec(compile(path.read_text(encoding='utf-8-sig'),str(path),'exec'),namespace)
def mod(name):
    p=M/(name+'.py')
    module=types.ModuleType('YF06_'+name)
    module.__file__=str(p)
    _part06(p,module.__dict__)
    return module
def run(name):_part06(M/(name+'.py'),globals())
def src(name):_part06(D/'src'/(name+'.py'),globals())
def side(name,s):return name+('.L' if s>0 else '.R')
def prepare(file=None):
    global win,sc,rig,base_actions,texts,skel,rest,cap
    win=bpy.context.window
    assert win and not bpy.app.is_job_running('RENDER')
    assert not any(ob.name.startswith('YF') for ob in bpy.data.objects),'Use a separate empty scene with no YF loaded'
    file=Path(file) if file else work/'before'/'YF robot.blend'
    assert hashlib.sha256(file.read_bytes()).hexdigest()==BASE_SHA,'Use the verified revision 05 model'
    work.mkdir(parents=True,exist_ok=True)
    with bpy.data.libraries.load(str(file),link=False) as (inp,out):
        assert len(inp.armatures)==1 and len(inp.actions)==5 and len(inp.scenes)==1
        out.scenes=list(inp.scenes);out.actions=list(inp.actions);out.texts=list(inp.texts)
    sc=out.scenes[0];texts=list(out.texts)
    win.scene=sc
    sc.name='YF | Motion 06';sc['revision']='Motion_06'
    sc.render.fps=30;sc.render.fps_base=1
    base_actions=[next(a for a in out.actions if a.name.startswith('YF • '+prefix)) for prefix in ('WALK','SQUAT','RUN','Field test','18 Expressions')]
    rig=next(o for o in sc.objects if o.type=='ARMATURE')
    skel={b.name:(b.head_local.copy(),b.tail_local.copy(),b.parent.name if b.parent else None) for b in rig.data.bones}
    rest={b.name:b.matrix_local.copy() for b in rig.data.bones}
    assert len(skel)==18
    cap=mod('viewport').capture
    src('motion')
    run('source');receive();sample_source()
    run('setup');bind()
    run('kin');run('bearing');mount()
def slideT(f):
    return drives(default_hands(slide.transforms(f/60,skel,shift,rx,ry,rz,roller,sole)))
def controls():
    global shoe,eye,slide,G,FP,U1
    assert win.scene==sc and sc['revision']=='Motion_06'
    shoe=mod('sole_check').SoleCheck(geo,roller=roller)
    eye=mod('eye');slide=mod('slide_low')
    for name in ('linkage','gesture','self_view','jump','getup','armfit','grasp','door','locomotion','locotest','retarget','polish','settle','author','takes','review','screen_dynamics','atlas','live_review','verify_play','precision','sampling','camera_auto','release'):
        run(name)
    fixwire()
    G={f/4:gesture(f/4) for f in range(401)}
    FP={f/4:view_lock(f/4) for f in range(401)}
    U1={f:drives(default_hands(getup(f))) for f in range(47)}
    first_pack();view_action()
def transfer():
    global bank,smooth,takes,opening
    bank=retarget_bank()
    smooth=stage06(bank)
    takes=game_takes(smooth)
    takes['Dead']=settle_track(smooth['Dead'],4)
    opening=door_take(smooth)
    assemble_player(takes,opening)
    use_action('Lock',52)
    assert report_player()['ok']
    legacy_review()
    assert len(newacts)==28 and len(base_actions)==5
def review_stills():
    arm_stills();hand_detail06();ground_stills();door_stills();cards06()
    use_action('Lock',52)

def build06(v05=None):
    # Only produce a new review candidate. The published model is never replaced.
    candidate=work/'rebuilt.blend'
    if candidate.exists():raise FileExistsError(candidate)
    prepare(v05)
    controls()
    transfer()
    return file06(candidate)
