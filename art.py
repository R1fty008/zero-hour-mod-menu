# Draws all the artwork for the mod menu. Sizes are in the 2212 x 1659 design space.
import cairocffi as C, numpy as np, cv2, math
W,H=2212,1659
rng=np.random.default_rng(7)
AMB=(1,.70,.28); ORG=(.93,.49,.13); PALE=(1,.86,.50); TXT=(.91,.90,.86); DIM=(.62,.67,.68); LINE=(.31,.38,.39)
def surf(w=W,h=H):
    s=C.ImageSurface(C.FORMAT_ARGB32,w,h); return s,C.Context(s)
def arr(s): return np.frombuffer(s.get_data(),np.uint8).reshape(s.get_height(),s.get_width(),4).copy()
def over(b,a,k=1.0):   # premultiplied over
    al=a[...,3:4].astype(np.float32)/255*k
    b[:]=np.clip(a.astype(np.float32)*k+b.astype(np.float32)*(1-al),0,255).astype(np.uint8)
def add(b,a,k=1.0): b[...,:3]=np.clip(b[...,:3].astype(np.float32)+a[...,:3].astype(np.float32)*k,0,255).astype(np.uint8)
def blur(a,r):
    q=max(1,int(r//6)); h,w=a.shape[:2]
    if q>1:
        t=cv2.resize(a,(w//q,h//q),interpolation=cv2.INTER_AREA); t=cv2.GaussianBlur(t,(0,0),r/q); return cv2.resize(t,(w,h),interpolation=cv2.INTER_LINEAR)
    return cv2.GaussianBlur(a,(0,0),r)
def cham(c,x0,y0,x1,y1,k,k2=None):
    k2=k if k2 is None else k2
    c.move_to(x0+k,y0); c.line_to(x1-k,y0); c.line_to(x1,y0+k2); c.line_to(x1,y1-k2); c.line_to(x1-k,y1); c.line_to(x0+k,y1); c.line_to(x0,y1-k2); c.line_to(x0,y0+k2); c.close_path()
def rr(c,x0,y0,x1,y1,r):
    c.new_sub_path(); c.arc(x1-r,y0+r,r,-math.pi/2,0); c.arc(x1-r,y1-r,r,0,math.pi/2); c.arc(x0+r,y1-r,r,math.pi/2,math.pi); c.arc(x0+r,y0+r,r,math.pi,1.5*math.pi); c.close_path()
def grad(x0,y0,x1,y1,*st):
    g=C.LinearGradient(x0,y0,x1,y1)
    for p,col in st: g.add_color_stop_rgba(p,*(col if len(col)==4 else (*col,1)))
    return g
def text(c,s,x,y,size,font,col=None,ls=0,w=None):
    c.select_font_face(font); c.set_font_size(size)
    if w:
        n=c.text_extents(s)[4]+ls*(len(s)-1); f=w/n
    else: f=1
    c.save(); c.translate(x,y); c.scale(f if w else 1,1); px=0
    for ch in s:
        c.move_to(px,0); c.text_path(ch); px+=c.text_extents(ch)[4]+ls
    c.restore()
    if col is not None:
        c.set_source(col) if not isinstance(col,tuple) else c.set_source_rgba(*(col if len(col)==4 else (*col,1))); c.fill()
    return px*f
def slim(c,s,x,y,size,w,t):   # shave the outline so the heavy stencil face matches the design
    text(c,s,x,y,size,'Saira Stencil One',None,0,w); c.set_operator(C.OPERATOR_CLEAR); c.set_line_width(t); c.stroke(); c.set_operator(C.OPERATOR_OVER)
def noise(h,w,scale,amp):
    n=rng.normal(0,1,(max(2,h//scale),max(2,w//scale))).astype(np.float32); return cv2.resize(n,(w,h),interpolation=cv2.INTER_CUBIC)*amp
def screw(c,x,y,r=14):
    c.arc(x,y+1.5,r+2,0,7); c.set_source_rgba(0,0,0,.55); c.fill()
    c.arc(x,y,r,0,7); c.set_source(grad(x-r,y-r,x+r,y+r,(0,(.50,.55,.55)),(1,(.17,.20,.20)))); c.fill()
    c.arc(x,y,r*.66,0,7); c.set_source(grad(x-r,y-r,x+r,y+r,(0,(.20,.23,.23)),(1,(.36,.40,.40)))); c.fill()
    c.set_source_rgba(.04,.06,.06,.95); c.set_line_width(r*.24)
    for a in (.4,.4+math.pi/2): c.move_to(x-math.cos(a)*r*.46,y-math.sin(a)*r*.46); c.line_to(x+math.cos(a)*r*.46,y+math.sin(a)*r*.46); c.stroke()
def chev(c,x,y,h,w,t,d):  # d=1 points right
    c.move_to(x,y-h/2); c.line_to(x+d*t,y-h/2); c.line_to(x+d*(t+w),y); c.line_to(x+d*t,y+h/2); c.line_to(x,y+h/2); c.line_to(x+d*w,y); c.close_path()

# ---------- background
metal=np.zeros((H,W,4),np.uint8); g=np.linspace(0,1,H)[:,None]
base=62-14*g+noise(H,W,90,2.6)+noise(H,W,7,1.5)+rng.normal(0,1.5,(H,W))
for i,k in enumerate((1.02,1.0,.90)): metal[...,i]=np.clip(base*k,0,255)
metal[...,3]=255
s,c=surf()
for _ in range(95):   # scratches near the frame
    x,y=rng.integers(0,W),rng.choice([rng.integers(88,122),rng.integers(1625,1659),rng.integers(0,86)]); a=rng.uniform(-.5,.5); l=rng.uniform(8,60)
    c.move_to(x,y); c.line_to(x+l*math.cos(a),y+l*math.sin(a)); c.set_source_rgba(*((.8,.85,.85,.09) if rng.random()<.6 else (0,0,0,.28))); c.set_line_width(1.3); c.stroke()
for x in (0,W):  # rust
    for y in (170,560,1330):
        r=C.RadialGradient(x,y,4,x,y,110); r.add_color_stop_rgba(0,.42,.22,.08,.20); r.add_color_stop_rgba(1,.42,.22,.08,0); c.set_source(r); c.paint()
# title bar
c.rectangle(0,0,W,84); c.set_source(grad(0,0,0,84,(0,(.27,.31,.32,.85)),(.08,(.21,.255,.26,.85)),(1,(.15,.19,.19,.85)))); c.fill()
c.rectangle(0,84,W,8); c.set_source_rgba(.03,.045,.045,1); c.fill(); c.rectangle(0,92,W,2.5); c.set_source_rgba(.48,.54,.54,.7); c.fill(); c.rectangle(0,0,W,2.5); c.set_source_rgba(.5,.56,.56,.7); c.fill()
# side carbon panels
for sx in (0,1):
    c.save()
    if sx: c.translate(W,0); c.scale(-1,1)
    c.move_to(0,590); c.line_to(28,618); c.line_to(28,1100); c.line_to(0,1136); c.close_path(); c.set_source_rgb(.055,.068,.07); c.fill_preserve(); c.clip()
    c.set_line_width(2.2)
    for k in range(-40,620,7): c.move_to(0,590+k); c.line_to(30,604+k); c.set_source_rgba(.28,.32,.32,.5); c.stroke()
    c.restore(); c.save()
    if sx: c.translate(W,0); c.scale(-1,1)
    for pts in ([(0,560),(40,612),(40,630),(0,586)],[(0,1140),(40,1088),(40,1108),(0,1162)]):
        c.move_to(*pts[0]); [c.line_to(*p) for p in pts[1:]]; c.close_path(); c.set_source_rgba(.30,.35,.35,.8); c.fill()
    c.restore()
# hazard notch at the top right
c.move_to(1752,93); c.line_to(2016,93); c.line_to(1998,110); c.line_to(1770,110); c.close_path(); c.save(); c.clip(); c.set_source_rgb(.06,.075,.075); c.paint()
for x in range(1740,2040,22): c.move_to(x,112); c.line_to(x+12,112); c.line_to(x+26,92); c.line_to(x+14,92); c.close_path(); c.set_source_rgba(.26,.30,.30,1); c.fill()
c.restore()
over(metal,arr(s)); bg=metal
# inner opening: bevel, then dark glass
s,c=surf(); cham(c,38,112,W-38,1640,58); c.set_source_rgba(.02,.03,.03,1); c.fill(); m=arr(s); over(bg,blur(m,7),.9)
s,c=surf(); cham(c,40,116,W-40,1636,56); c.set_source(grad(0,116,0,1636,(0,(.15,.185,.19)),(1,(.40,.46,.46)))); c.set_line_width(7); c.stroke()
cham(c,48,124,W-48,1628,52); c.set_source_rgb(.035,.05,.052); c.set_line_width(10); c.stroke(); over(bg,arr(s))
s,c=surf(); cham(c,52,128,W-52,1624,50); c.set_source_rgb(1,1,1); c.fill(); mask=arr(s)[...,3:4].astype(np.float32)/255
yy,xx=np.mgrid[0:H,0:W].astype(np.float32); d=np.sqrt(((xx-W*.5)/(W*.62))**2+((yy-H*.42)/(H*.72))**2); v=np.clip(1.12-d*.50,.5,1.1)
gl=np.zeros((H,W,4),np.float32); n=noise(H,W,120,1.2)+rng.normal(0,.9,(H,W))
for i,k in enumerate((39,37,23)): gl[...,i]=k*v+n
gl[...,3]=255; bg[:]=np.clip(gl*mask+bg*(1-mask),0,255)
s,c=surf(); cham(c,52,128,W-52,1624,50); c.clip()
c.set_line_width(1.4)
for x in range(128,W,82): c.move_to(x,120); c.line_to(x,1630); c.set_source_rgba(.45,.58,.58,.075); c.stroke()
for y in range(206,1640,82): c.move_to(40,y); c.line_to(W-40,y); c.set_source_rgba(.45,.58,.58,.075); c.stroke()
# thin inner outline with brighter corners
cham(c,70,149,W-70,1607,32); c.set_source_rgba(.36,.44,.45,.75); c.set_line_width(2.5); c.stroke()
c.set_source_rgba(.50,.58,.58,.95); c.set_line_width(5)
for fx in (0,1):
    for fy in (0,1):
        c.save()
        if fx: c.translate(W,0); c.scale(-1,1)
        if fy: c.translate(0,1756); c.scale(1,-1)
        c.move_to(71,236); c.line_to(71,181); c.line_to(103,150); c.line_to(154,150); c.stroke(); c.restore()
# side rulers
for x,sg in ((80,1),(2132,-1)):
    for i,y in enumerate([650,695,748,774,803,822,831,848,865,884,911,938,965,992] if sg>0 else [725,782,795,808,822,838,852,911,992,1031,1071,1101,1125,1138,1153]):
        c.move_to(x,y); c.line_to(x+sg*(13 if i%3 else 8),y); c.set_source_rgba(.5,.58,.58,.45); c.set_line_width(2); c.stroke()
over(bg,arr(s))
# technical drawing, top right
s,c=surf(); c.set_source_rgba(.55,.64,.64,.30); c.set_line_width(2)
for pts in ([(1560,438),(1610,390),(1740,390),(1784,346),(1800,346)],[(1800,332),(1885,332),(1885,358),(1800,358),(1800,332)],[(1885,338),(1970,338)],[(1840,356),(1943,356),(1943,420),(1852,420),(1852,400),(1838,390),(1838,368),(1840,356)],[(1852,400),(1880,374),(1918,408)],[(1880,374),(1880,356)],[(1918,408),(1918,438)]):
    c.move_to(*pts[0]); [c.line_to(*p) for p in pts[1:]]; c.stroke()
for x,y in ((1803,346),(1970,338),(1918,408)): c.arc(x,y,4,0,7); c.fill()
c.set_source_rgba(.55,.64,.64,.16); cham(c,1842,358,1941,418,3); c.fill()
over(bg,arr(s))
# title art
s,c=surf(); c.set_source_rgba(.72,.46,.20,.9); c.set_line_width(3)
c.move_to(912,215); c.line_to(1100,215); c.line_to(1119,235); c.line_to(1119,248); c.stroke(); c.move_to(912,206); c.line_to(912,225); c.stroke()
c.move_to(1119,330); c.line_to(1119,340); c.line_to(1099,359); c.line_to(1088,359); c.stroke(); c.move_to(290,351); c.line_to(1057,351); c.set_source_rgba(.60,.40,.18,.8); c.stroke()
for x in (1067,1077): c.move_to(x,342); c.line_to(x,360); c.stroke()
c.move_to(1125,291); c.line_to(1143,291); c.set_source_rgba(.72,.46,.20,.9); c.stroke(); over(bg,arr(s))
s,c=surf(); c.move_to(138,347); c.line_to(281,347); c.line_to(275,356); c.line_to(138,356); c.close_path(); c.rectangle(1116,259,8,62); c.set_source_rgb(*AMB); c.fill(); a=arr(s); add(bg,blur(a,12),.9); over(bg,a)
s,c=surf(); text(c,'COMMAND & CONQUER: GENERALS',138,233,50,'Saira Stencil One',None,0,748); c.set_source(grad(0,196,0,236,(0,(.86,.88,.88)),(1,(.62,.65,.65)))); c.fill(); slim(c,'COMMAND & CONQUER: GENERALS',138,233,50,748,1.0); a=arr(s); sh=np.zeros_like(a); sh[...,3]=a[...,3]; over(bg,blur(np.roll(sh,3,0),3),.8); over(bg,a)
def amber_text(target,s_,x,y,size,w,top,bot,glow=1.0):
    s,c=surf(); text(c,s_,x,y,size,'Saira Stencil One',None,0,w); c.set_source_rgb(1,.50,.12); c.fill(); a=arr(s); add(target,blur(a,26),.62*glow); add(target,blur(a,9),.50*glow)
    s,c=surf(); text(c,s_,x,y,size,'Saira Stencil One',None,0,w); p=c.copy_path(); c.set_source(grad(0,top,0,bot,(0,(1,.84,.47)),(.45,(.98,.68,.28)),(1,(.90,.45,.13)))); c.fill(); slim(c,s_,x,y,size,w,1.8); t=arr(s)
    f=1+noise(H,W,5,.05)+noise(H,W,2,.03); t[...,:3]=np.clip(t[...,:3]*f[...,None],0,255); t[...,:3]=np.minimum(t[...,:3],t[...,3:4]); over(target,t)
amber_text(bg,'ZERO HOUR MOD MENU',138,321,88,944,257,321)
s,c=surf()
text(c,'OPERATION TERMINAL ▪'.replace(' ▪',''),1161,286,30,'ZHMenu Text',(.85,.58,.28),.3); c.rectangle(1443,273,7,7); c.fill()
text(c,'PICK WHAT TO LOAD, THEN PRESS PLAY',1161,320,30,'ZHMenu Text',(.85,.58,.28),.2,482)
# emblems: a winged star and a ringed star
def star(c,x,y,r,ri=.4,a0=-math.pi/2):
    for k in range(10):
        q=r if k%2==0 else r*ri; a=a0+k*math.pi/5; (c.move_to if k==0 else c.line_to)(x+q*math.cos(a),y+q*math.sin(a))
    c.close_path()
def wings(c,x,y,k):
    for sg in (1,-1):
        for i in range(5):
            a=i*9; c.move_to(x+sg*13*k,y+(-6+a*.9)*k); c.line_to(x+sg*(50-i*6)*k,y+(-32+a*1.25)*k); c.line_to(x+sg*(47-i*6.5)*k,y+(-21+a*1.25)*k); c.line_to(x+sg*14*k,y+(3+a*.9)*k); c.close_path()
c.set_source_rgba(.52,.60,.60,.62); wings(c,1781,242,.95); c.fill()
c.move_to(1763,226); c.line_to(1799,226); c.line_to(1799,252); c.curve_to(1799,266,1788,273,1781,278); c.curve_to(1774,273,1763,266,1763,252); c.close_path(); c.fill()
for x,y,r in ((1761,208,7),(1781,201,8),(1801,208,7)): star(c,x,y,r); c.fill()
c.set_source_rgba(.09,.13,.13,1); star(c,1781,248,15); c.fill()
c.set_source_rgba(.52,.60,.60,.62); c.set_line_width(4.5); star(c,1910,243,47,.56); c.stroke(); c.arc(1910,243,27,0,7); c.set_line_width(4); c.stroke(); star(c,1910,243,19); c.fill()
over(bg,arr(s))
# window icon in the title bar
s,c=surf(); c.set_source(grad(0,22,0,66,(0,(.74,.77,.77)),(1,(.42,.46,.46)))); wings(c,61,44,.52); c.fill(); c.move_to(58,18); c.line_to(64,18); c.line_to(63,66); c.line_to(61,71); c.line_to(59,66); c.close_path(); c.fill()
star(c,61,47,17,.45); c.set_source(grad(0,30,0,64,(0,(1,.86,.48)),(1,(.86,.50,.12)))); c.fill_preserve(); c.set_source_rgb(.30,.17,.04); c.set_line_width(1.6); c.stroke(); a=arr(s); over(bg,a); icon=a[12:76,29:93]
s,c=surf()
for x,y in ((33,122),(2179,122),(30,1631),(2181,1631)): screw(c,x,y)
# list box outline and the footer line
rr(c,138,440,2074,1165,16); c.set_source_rgba(.03,.05,.052,.42); c.fill_preserve(); c.set_source_rgba(.33,.40,.42,.95); c.set_line_width(3); c.stroke()
c.move_to(137,1499); c.line_to(1375,1499); c.set_source_rgba(.36,.44,.45,.8); c.set_line_width(2.5); c.stroke()
over(bg,arr(s))
cv2.imwrite('art/back.jpg',bg[...,:3],[cv2.IMWRITE_JPEG_QUALITY,93])

# ---------- sprites: cut from a transparent full-size canvas
def save(name,a,x0,y0,x1,y1):
    t=a[y0:y1,x0:x1].astype(np.float32); al=t[...,3:4]/255; t[...,:3]=np.where(al>0,t[...,:3]/np.maximum(al,1e-4),0); cv2.imwrite(f'art/{name}.png',np.clip(t,0,255).astype(np.uint8))
def glow_under(a,g,k):   # glow as a translucent amber layer
    L=np.clip(g[...,2:3].astype(np.float32)/255*k,0,1); o=np.zeros_like(a); col=np.array([40,140,255],np.float32); o[...,:3]=col*L; o[...,3:4]=255*L; over(a,o)
def plate(name,x0,x1,label,icon,state):
    y0,y1=1217,1310; o=2 if state=='down' else 0; b={'normal':1.0,'over':1.35,'down':.8}[state]; a=np.zeros((H,W,4),np.uint8)
    s,c=surf(); cham(c,x0,y0+5,x1,y1+7,12); c.set_source_rgba(0,0,0,.75); c.fill(); over(a,blur(arr(s),6))
    s,c=surf(); cham(c,x0,y0,x1,y1,12); c.set_source(grad(0,y0,0,y1,(0,(.36*b,.41*b,.42*b)),(.12,(.22*b,.26*b,.265*b)),(1,(.13*b,.16*b,.165*b)))); c.fill()
    cham(c,x0+1.5,y0+1.5,x1-1.5,y1-1.5,12); c.set_source(grad(0,y0,0,y1,(0,(.55,.61,.61)),(1,(.10,.12,.12)))); c.set_line_width(3); c.stroke()
    cham(c,x0+9,y0+9,x1-9,y1-9,9); c.set_source_rgb(.06,.08,.082); c.set_line_width(4); c.stroke()
    cham(c,x0+12,y0+12,x1-12,y1-12,8); c.set_source(grad(0,y0,0,y1,(0,(.20*b,.24*b,.245*b)),(1,(.245*b,.285*b,.29*b)))); c.fill_preserve(); c.set_source_rgba(*( (1,.70,.28,.9) if state=='over' else (.40,.46,.46,.8))); c.set_line_width(2); c.stroke()
    for x in (x0+23,x1-23):
        for y in (y0+22,y1-22): c.arc(x,y,4.5,0,7); c.set_source_rgba(.40,.46,.46,1); c.fill(); c.arc(x,y+1,2.6,0,7); c.set_source_rgba(.07,.09,.09,1); c.fill()
    t=arr(s); t[...,:3]=np.clip(t[...,:3]*(1+noise(H,W,3,.035))[...,None],0,255); t[...,:3]=np.minimum(t[...,:3],t[...,3:4]); over(a,t)
    s,c=surf(); c.translate(0,o); col=PALE if state=='over' else TXT; ix=x0+60; iy=1265; c.set_line_width(3.6); c.set_source_rgb(*( col if state=='over' else (.72,.76,.76)))
    if icon=='add': rr(c,ix-16,iy-16,ix+16,iy+16,4); c.stroke(); c.move_to(ix-8,iy); c.line_to(ix+8,iy); c.move_to(ix,iy-8); c.line_to(ix,iy+8); c.stroke()
    if icon=='folder':
        c.move_to(ix-20,iy+15); c.line_to(ix-20,iy-15); c.line_to(ix-6,iy-15); c.line_to(ix-1,iy-10); c.line_to(ix+14,iy-10); c.line_to(ix+14,iy-5); c.line_to(ix-11,iy-5); c.close_path(); c.fill(); c.move_to(ix-9,iy-2); c.line_to(ix+21,iy-2); c.line_to(ix+13,iy+15); c.line_to(ix-18,iy+15); c.close_path(); c.fill()
    if icon=='screen': rr(c,ix-19,iy-17,ix+19,iy+9,3); c.stroke(); c.move_to(ix,iy+9); c.line_to(ix,iy+16); c.move_to(ix-11,iy+17); c.line_to(ix+11,iy+17); c.stroke()
    tx=x0+(96 if icon!='screen' else 98); text(c,label,tx,1278,37,'ZHMenu Bold',col,0,x1-40-tx); over(a,arr(s)); save(f'{name}_{state}',a,x0-20,y0-15,x1+20,y1+25)
for st in ('normal','over','down'):
    plate('add',137,452,'ADD A MOD','add',st); plate('folder',479,937,'OPEN MODS FOLDER','folder',st); plate('desktop',964,1374,'PUT ON DESKTOP','screen',st)

def gear(c,x,y,r):
    n=8
    for k in range(n):
        a=k*2*math.pi/n
        for da,q in ((-.28,r*.76),(-.19,r),(.19,r),(.28,r*.76)): (c.move_to if k==0 and da==-.28 else c.line_to)(x+q*math.cos(a+da),y+q*math.sin(a+da))
    c.close_path(); c.new_sub_path(); c.arc_negative(x,y,r*.36,0,-2*math.pi); c.close_path()
for st,b in (('normal',1),('over',1.35),('down',.8)):
    a=np.zeros((H,W,4),np.uint8); s,c=surf(); rr(c,1995,199,2073,277,10); c.set_source(grad(0,199,0,277,(0,(.23*b,.28*b,.29*b)),(1,(.15*b,.19*b,.195*b)))); c.fill_preserve(); c.set_source_rgb(*(AMB if st=='over' else (.42,.48,.49))); c.set_line_width(3); c.stroke()
    gear(c,2034,238,25); c.set_source_rgb(*(PALE if st=='over' else (.76,.79,.79))); c.fill(); over(a,arr(s)); save('gear_'+st,a,1985,189,2083,287)

def play(state):
    dis=state=='off'; b={'normal':1,'over':1.28,'down':.82,'off':.55}[state]; a=np.zeros((H,W,4),np.uint8); x0,y0,x1,y1=1451,1214,2075,1562
    if not dis:
        s,c=surf(); cham(c,x0+30,y0+30,x1-30,y1-30,30); c.set_source_rgb(1,1,1); c.fill(); glow_under(a,blur(arr(s),30),.34*b)
    s,c=surf(); cham(c,x0,y0+8,x1,y1+10,34); c.set_source_rgba(0,0,0,.8); c.fill(); over(a,blur(arr(s),10))
    s,c=surf()
    c.move_to(x0+34,y0); 
    for p in ((x0+118,y0),(x0+140,y0+14),(x1-140,y0+14),(x1-118,y0),(x1-34,y0),(x1,y0+34),(x1,y0+96),(x1-12,y0+112),(x1-12,y1-112),(x1,y1-96),(x1,y1-34),(x1-34,y1),(x1-118,y1),(x1-140,y1-14),(x0+140,y1-14),(x0+118,y1),(x0+34,y1),(x0,y1-34),(x0,y1-96),(x0+12,y1-112),(x0+12,y0+112),(x0,y0+96),(x0,y0+34)): c.line_to(*p)
    c.close_path(); c.set_source(grad(x0,y0,x0+120,y1,(0,(.36,.41,.42)),(.5,(.21,.25,.255)),(1,(.27,.31,.31)))); c.fill_preserve(); c.set_source(grad(0,y0,0,y1,(0,(.58,.64,.64)),(.5,(.25,.29,.29)),(1,(.10,.12,.12)))); c.set_line_width(3); c.stroke()
    for yy0,yy1 in ((1217,1239),(1537,1559)):
        c.save(); c.move_to(1578,yy0); c.line_to(1948,yy0); c.line_to(1928,yy1) if yy0<1300 else c.line_to(1948,yy1); c.line_to(1598,yy1) if yy0<1300 else c.line_to(1578,yy1); c.close_path(); c.clip(); c.set_source_rgb(.10,.10,.085); c.paint()
        for x in range(1560,1980,34): c.move_to(x,yy1); c.line_to(x+17,yy1); c.line_to(x+37,yy0); c.line_to(x+20,yy0); c.close_path(); c.set_source_rgb(.60*b,.44*b,.17*b); c.fill()
        c.restore()
    for sx in (0,1):
        c.save()
        if sx: c.translate(2*1763,0); c.scale(-1,1)
        c.move_to(1458,1324); c.line_to(1480,1346); c.line_to(1480,1428); c.line_to(1458,1452); c.set_source_rgba(.04,.055,.055,.9); c.set_line_width(6); c.stroke(); c.restore()
    for x,y in ((1482,1245),(2043,1245),(1482,1530),(2043,1530)): screw(c,x,y,13)
    t=arr(s); t[...,:3]=np.clip(t[...,:3]*(1+noise(H,W,4,.05)+noise(H,W,40,.05))[...,None],0,255); t[...,:3]=np.minimum(t[...,:3],t[...,3:4]); over(a,t)
    X0,Y0,X1,Y1=1500,1263,2026,1511
    s,c=surf(); cham(c,X0-8,Y0-8,X1+8,Y1+8,20); c.set_source_rgb(.03,.04,.04); c.fill(); cham(c,X0,Y0,X1,Y1,15); c.save(); c.clip()
    c.set_source_rgb(.17*b,.12*b,.035*b); c.paint(); q=C.RadialGradient(1763,1387,10,1763,1387,320); q.add_color_stop_rgba(0,.50*b,.33*b,.07*b,1); q.add_color_stop_rgba(1,.20*b,.13*b,.03*b,0); c.set_source(q); c.paint()
    for y in range(Y0,Y1,7): c.rectangle(X0,y,X1-X0,2.4); c.set_source_rgba(0,0,0,.20); c.fill()
    c.restore(); over(a,arr(s))
    edge=(.35,.36,.33) if dis else AMB
    s,c=surf(); cham(c,X0+2,Y0+2,X1-2,Y1-2,14); c.set_source_rgb(*edge); c.set_line_width(4.5); c.stroke()
    if not dis:
        c.set_source_rgb(1,.80,.40)
        for y in (Y0+9,Y1-9): c.move_to(1622,y-5 if y<1300 else y+5); c.line_to(1904,y-5 if y<1300 else y+5); c.line_to(1890,y+5 if y<1300 else y-5); c.line_to(1636,y+5 if y<1300 else y-5); c.close_path(); c.fill()
        for x in (X0+5,X1-5): c.rectangle(x-4,1338,8,98); c.fill()
    g_=arr(s)
    if not dis: glow_under(a,blur(g_,16),.95*b); glow_under(a,blur(g_,5),.7*b)
    over(a,g_)
    s,c=surf(); c.set_source_rgba(*((.5,.5,.46,.6) if dis else (.95,.68,.28,.85))); c.set_line_width(4)
    for sx in (0,1):
        for sy in (0,1):
            c.save()
            if sx: c.translate(2*1763,0); c.scale(-1,1)
            if sy: c.translate(0,2*1387); c.scale(1,-1)
            c.move_to(1521,1307); c.line_to(1521,1292); c.line_to(1530,1283); c.line_to(1547,1283); c.stroke(); c.restore()
    o=3 if state=='down' else 0; k=(.55,.55,.50) if dis else (1,.74,.30)
    for x,al in ((1528,.38),(1556,1)):
        for d_ in (1,-1): chev(c,x if d_==1 else 2*1763-x,1385+o,70,27,13,d_); c.set_source_rgba(*k,al); c.fill()
    g_=arr(s)
    if not dis: glow_under(a,blur(g_,10),.5*b)
    over(a,g_)
    if dis:
        s,c=surf(); text(c,'PLAY',1627,1411,122,'Saira Stencil One',(.50,.51,.47),0,272); over(a,arr(s))
    else:
        tmp=np.zeros((H,W,4),np.uint8); s,c=surf(); text(c,'PLAY',1627,1411+o,122,'Saira Stencil One',(1,1,1),0,272); glow_under(a,blur(arr(s),22),.55*b); glow_under(a,blur(arr(s),7),.45*b)
        s,c=surf(); text(c,'PLAY',1627,1411+o,122,'Saira Stencil One',None,0,272); c.set_source(grad(0,1322,0,1411,(0,(1,.90,.56)),(.5,(1,.77,.36)),(1,(.95,.57,.16)))); c.fill(); slim(c,'PLAY',1627,1411+o,122,272,1.6); over(a,arr(s))
    s,c=surf(); text(c,'LAUNCH ZERO HOUR',1613,1453+o,32,'ZHMenu Bold',(.50,.51,.47) if dis else (.97,.75,.38),0,300); over(a,arr(s))
    save('play_'+state,a,1391,1154,2135,1622)
for st in ('normal','over','down','off'): play(st)

# mod picture for the selected row
def badge(name,kind):
    a=np.zeros((H,W,4),np.uint8); s,c=surf(); x,y=1525,889; rr(c,1482,846,1568,932,10); c.save(); c.clip(); c.set_source(grad(0,846,0,932,(0,(.13,.18,.21)),(1,(.06,.08,.09)))); c.paint()
    q=C.RadialGradient(x,y,4,x,y,58); q.add_color_stop_rgba(0,1,.45,.10,.75); q.add_color_stop_rgba(1,1,.4,.1,0); c.set_source(q); c.paint()
    c.set_source(grad(0,850,0,930,(0,(.66,.71,.73)),(1,(.28,.32,.34)))); wings(c,x,y+2,.80); c.fill()
    c.move_to(x,y-31); c.line_to(x+24,y); c.line_to(x,y+33); c.line_to(x-24,y); c.close_path(); c.set_source(grad(0,y-30,0,y+30,(0,(.98,.55,.18)),(1,(.55,.17,.05)))); c.fill_preserve(); c.set_source_rgb(.15,.08,.05); c.set_line_width(3); c.stroke()
    if kind=='bolt': c.move_to(x+5,y-21); c.line_to(x-10,y+4); c.line_to(x-1,y+4); c.line_to(x-5,y+22); c.line_to(x+11,y-5); c.line_to(x+2,y-5); c.close_path()
    else: star(c,x,y+1,17,.42)
    c.set_source_rgb(1,.93,.70); c.fill(); c.restore(); rr(c,1482,846,1568,932,10); c.set_source_rgb(*AMB); c.set_line_width(3.5); c.stroke(); g_=arr(s); over(a,g_); save(name,a,1472,836,1578,942)
badge('badge_bolt','bolt'); badge('badge_star','star')
# side arrows beside the selected row
s,c=surf()
for x,al in ((106,.45),(124,1)):
    chev(c,x,889,68,23,10,1); c.set_source_rgba(1,.70,.28,al); c.fill()
a=np.zeros((H,W,4),np.uint8); g_=arr(s); glow_under(a,blur(g_,9),.8); over(a,g_); save('arrows',a,86,829,178,949); cv2.imwrite('art/arrows_right.png',cv2.imread('art/arrows.png',-1)[:,::-1])
import PIL.Image as P
P.fromarray(cv2.cvtColor(np.clip(np.where(icon[...,3:4]>0,icon/np.maximum(icon[...,3:4]/255.,1e-4),0)*[1,1,1,0]+icon*[0,0,0,1],0,255).astype(np.uint8),cv2.COLOR_BGRA2RGBA)).resize((256,256),P.LANCZOS).save('art/menu.ico',sizes=[(16,16),(32,32),(48,48),(64,64)])
