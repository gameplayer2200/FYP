"""Player action index built from the actual saved actions' solid viewports."""
HERO06={
'Idle':(10,10),'Walk':(22,61),'Run':(7,65),'Backward':(3,-60),
'CrouchIdle':(4,27),'CrouchWalk':(40,61),'JumpStart':(14,-41),
'JumpLoop':(25,-70),'JumpLand':(6,51),'Charging':(18,58),
'TorchIdle':(18,29),'PickUp':(8,55),'SpellEnter':(14,56),
'SpellExit':(8,45),'Hit':(0,38),'Dead':(59,48),'Interact':(23,50),
'SitIdle':(15,51),'Dance':(19,-8),'Roll':(17,72),'GetUp':(19,55)}
def hero06(st,tiny=False):
    f,az=HERO06[st]
    use_action('P'+st,f+1)
    high={'JumpStart':1.12,'JumpLoop':1.06,'CrouchIdle':.80,'CrouchWalk':.79,
           'Dead':.24,'GetUp':.66,'Roll':.856,'SitIdle':.832,'JumpLand':.825}.get(st,1.002)
    h={'Dead':2.18,'CrouchIdle':1.857,'CrouchWalk':1.89,'SitIdle':1.91,
       'GetUp':1.86,'Roll':2.12,'JumpStart':2.53,'JumpLoop':2.408,'JumpLand':1.981}.get(st,2.30)
    y=.118 if st in ('Dead','GetUp') else -.035 if st!='Roll' else -.062
    el=36 if st=='Dead' else 12 if st=='GetUp' else 8 if st=='Roll' else 4.2
    w=324 if tiny else 864
    path=work/'atlas_temp.png' if tiny else pics/'player'/(st+'.png')
    return cap(path,(0,y,high),h,az,el,w,w,scene=sc,raw=True)
def cards06(sts=None):
    sts=sts or list(src_meta.keys())
    (pics/'player').mkdir(exist_ok=True,parents=True)
    board=mod('board')
    with mod('strip').strip(sc):
        for k in sts:hero06(k)
        for j,keys in enumerate([list(src_meta.keys())[:12],list(src_meta.keys())[12:]]):
            board.sheet(work/('atlas%d.png'%j),[hero06(k,True) for k in keys],324,324,cols=4 if j==0 else 3,gutter=3)
        keys=['Walk','Run','CrouchWalk','JumpLoop','SpellEnter','Interact','PickUp','TorchIdle','Roll','Dead','GetUp','Dance']
        board.sheet(pics/'player-sheet.png',[hero06(k,True) for k in keys],324,324,cols=4,gutter=4)
    use_action('Lock',52)
