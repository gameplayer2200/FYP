"""Actual solid viewport stills, captured from evaluated animation frames."""
pics=D/'screenshots'/'v6'
for part in ('gesture','jump','slide','door'): (pics/part).mkdir(parents=True,exist_ok=True)
GESTURE_STILLS=[0,6,10,14,18,22,27,51,60,67,73,78,84,92,100]
def arm_stills():
    for n,f in enumerate(GESTURE_STILLS):
        use_action('Lock',f+1)
        eye.capture(pics/'gesture'/f'{n}.png',(0,-1.57,1.554),(0,-.27,1.399),53.5,1200,1000,scene=sc)
    use_action('Lock',52)
    T=recall()
    c=(pt(T,'thumb.03.L')+pt(T,'thumb.03.R'))*.5
    cap(pics/'three-quarter.png',(0,-.28,1.405),1.14,42,6,1200,1000,scene=sc)
    print('Ready',pics,c)

def hand_detail06():
    use_action('Lock',52);T=recall()
    c=(pt(T,'thumb.03.L')+pt(T,'thumb.03.R'))*.5
    cap(pics/'grip.png',c,.224,15,-6,1200,1000,scene=sc)
    cap(pics/'grip-reverse.png',c,.218,-10,-72,1200,1000,scene=sc)
    cap(pics/'hand.png',c,.412,8,-4,1200,1000,scene=sc)
    use_action('Self',52)
    view_shot(recall(),pics/'first-person.png')
    use_action('Lock',52)
