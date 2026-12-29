assert not records and not trouble_04 and not audit_05 and not sweep_05 and not lum_05 and not lum_05x
assert all(len(a)>=20 or all(not geo[n][1].startswith('v5_') for n in a) for a in probe)
print('motion and geometry bounds verified')

assert len(actions)==4
emote_reel()
print('Reel ready',len(actions))
use('v5_capture')
assert sum(bool(o.get('yf_round_fitting')) for o in sc.objects)==37
probe=islands(.0007)
rig.animation_data.action=actions[4]
rig['表情编号']=0;rig.update_tag()
rig.animation_data.action=actions[3]
sc.frame_set(17)
flex_expected=check_flex()
results3=verify_bake(True,2)
wavetest=check_greeting()
assert not wavetest['intersections']
assert not flex_expected
assert not results3['cross_link_pairs']
assert not sum(viscounts.values())
finish_v3()
print('Final mesh and driver checks OK')
use("diskcheck");report_reloaded=reread(D/'work/verified-v5.blend')
print('end review',sc.get('revision'),sc.frame_current,bpy.app.is_job_running('RENDER'))
report05={'revision':sc['revision'],'objects':len(sc.objects),'new':len([k for k,g in geo.items() if g[1].startswith('v5_')]),
 'boundary_or_degenerate':audit_05,'self_contacts':trouble_04,
 'left_hip_sweep':{'samples':101,'range':[-76,24],'contacts':sweep_05},
 'lumbar_samples':{'pitch':[-2,19],'poses_including_repeats':396,'unique_poses':374,
  'sample_set_1':{'roll':[-2,0,2],'yaw':[-4,0,4],'contacts':lum_05},
  'sample_set_2':{'roll':[-4,0,4],'yaw':[-6,0,6],'contacts':lum_05x}},
 'greeting':wavetest,'body_motion':results3,'reload':report_reloaded,'render_job':bpy.app.is_job_running("RENDER")}
(D/'work/05/verification.json').write_text(json.dumps(report05,ensure_ascii=False,indent=2),encoding='utf-8')
print('05 VERIFIED',report05['objects'],report05['new'],len(probe))
