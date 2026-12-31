SLIDE_STILLS=[0,4,8,11,13,17,24,29,32,35,39,47,60]
JUMP_STILLS=[0,7,12,16,21,26,32,38,39,44,58]
DOOR_STILLS=[0,5,10,15,38,59,64,69,78]
def slide_stills():
    for n,f in enumerate(SLIDE_STILLS):
        use_action('Slide',1+f);T=recall()
        y=pt(T,'root').y
        cap(pics/'slide'/f'{n}.png',(0,y-.04,.997),2.42,68,5,1296,864,scene=sc)
        if f==17:
            cap(pics/'slide-detail.png',(0,y+.06,.537),1.53,58,5,1320,880,scene=sc)
def jump_stills():
    for n,f in enumerate(JUMP_STILLS):
        use_action('Leap',1+f);T=recall()
        z=pt(T,'root').z
        cap(pics/'jump'/f'{n}.png',(0,-.02,1.745),3.91,-66,4,1296,864,scene=sc)
def door_stills():
    for n,f in enumerate(DOOR_STILLS):
        use_action('Door',1+f)
        cap(pics/'door'/f'{n}.png',(0,-.145,1.04),2.28,52,4,1296,864,scene=sc)

    door_detail06()
def door_detail06():
    use_action('Door',37)
    cap(pics/'door-detail.png',(0,-.255,1.405),1.32,64,6,1152,832,scene=sc)
def jump_board():
    shots=[]
    for f in (8,12,26,39,44,58):
        use_action('Leap',f+1)
        shots.append(cap(work/'J-item.png',(0,0,1.75),3.91,-65,4,340,630,scene=sc,raw=True))
    mod('board').sheet(pics/'jump-strip.png',shots,340,630,cols=6)
def ground_stills():
    total=len(sc.objects)
    with mod('strip').strip(sc):
        slide_stills();jump_stills();jump_board()
    assert len(sc.objects)==total
    use_action('Lock',52)
