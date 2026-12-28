# Tailor's table: sketch of the menu (sew, result, book) and of the furniture. python gen_sastreria.py <figure sheet.jpg> -> menu_s*.html
import sys,os
src=open('gen_menus2.py',encoding='utf8').read().split('# r1 roster')[0]; exec(src)
from PIL import Image,ImageDraw
sheet=Image.open(sys.argv[1]).convert('RGB')
def cut(name,box,tol=40):
    im=sheet.crop(box).convert('RGBA');p=im.load();w,h=im.size
    from collections import deque
    q=deque([(x,0) for x in range(w)]+[(0,y) for y in range(h)]+[(w-1,y) for y in range(h)]);seen=set()
    while q:
        x,y=q.popleft()
        if (x,y) in seen or not(0<=x<w and 0<=y<h): continue
        seen.add((x,y));r,g,b,_=p[x,y]
        if not(b>=r+4 and abs(r-g)<22 and 55<g<175): continue
        p[x,y]=(0,0,0,0);q.extend([(x+1,y),(x-1,y),(x,y+1),(x,y-1)])
    im.resize((w*3,h*3),Image.LANCZOS).save(name)
cut('fig_s1.png',(150,14,320,445));cut('fig_s2.png',(150,940,320,1372))
BGR=G+'gremio_nuevo/unity_almacen_alto.jpg'
T=['Coser','Libro de diseños','Ropero']
COL=['#e0d6bc','#33508c','#9e2929','#2e6b3d','#52382a','#24242a','#6b6e75','#7a3f7d','#c9862e','#3d8f96']
GAR=[('armadura_head','Gorro de lana',14),('armadura_head','Sombrero de paja',14),('armadura_chest','Camisa',30),('armadura_chest','Jubón',30),('armadura_chest','Túnica de trabajo',30),('armadura_legs','Pantalón',26),('armadura_legs','Falda tableada',26),('armadura_feet','Botas',28),('armadura_hands','Guantes',14)]
def shell(on): return win('Mesa de sastre',T,on).replace('left:520px','left:560px')
def fig(f,x=640,y=212): return f'<div class="a" style="left:{x-20}px;top:680px;width:260px;height:46px;border-radius:50%;border:2px solid {C};box-shadow:0 0 16px {C}"></div><img class="a" src="{f}" style="left:{x}px;top:{y}px;height:500px">'
sw=lambda x,y,on:''.join(f'<div class="a" style="left:{x+j%5*62}px;top:{y+j//5*54}px;width:50px;height:42px;transform:skewX(-10deg);background:{c};border:{"3px solid #ffc83d" if j==on else "1px solid rgba(255,255,255,.35)"}"></div>' for j,c in enumerate(COL))
b=shell('Coser')
for i,(a,n,p) in enumerate(GAR):
    x,y=214+i%3*134,200+i//3*176;on=i==2
    b+=box(x,y,124,164,Y if on else 'rgba(111,220,255,.4)','rgba(255,200,61,.18)' if on else 'rgba(111,220,255,.08)')+f'<img class="a" src="{I}{a}.png" style="left:{x+26}px;top:{y+10}px;width:72px;height:72px;object-fit:contain"><div class="a" style="left:{x}px;top:{y+86}px;width:124px;text-align:center;font-size:15px;line-height:18px">{n}</div><div class="a B y" style="left:{x}px;top:{y+132}px;width:124px;text-align:center;font-size:18px">≈{K(p)}</div>'
b+=fig('fig_s1.png')+tx(640,730,'arrastra para girar',14,'dim')
b+=tx(930,196,'Camisa',34,'',1)+tx(930,240,'Forma nueva: sale distinta cada vez',16,'dim')
b+='<div class="h" style="left:930px;top:282px;width:446px">Color</div>'+sw(934,322,0)+bt(1256,322,120,'Otro…','n',42,16)
b+='<div class="h" style="left:930px;top:446px;width:446px">Hace falta</div>'+box(930,486,446,50,V)+tx(948,498,'4 lino',19)+f'<div class="a v" style="right:236px;top:499px">tienes 9</div>'+box(930,544,446,50,V)+tx(948,556,f'Uso de la mesa {K(2)}',19)
b+=bt(930,640,446,'Coser','g',54,26)+tx(930,706,'Después sigues la costura con A y D',15,'dim')
page('s1_coser',BGR,b)
b=shell('Coser')+fig('fig_s2.png',300)+tx(300,730,'arrastra para girar',14,'dim')
b+=tx(640,206,'¡Camisa terminada!',38,'y',1)+tx(640,258,'Tela roja, cuello con cordón, un poco gastada en los puños',17)+tx(640,288,f'Vale ≈{K(30)}',17,'dim')
b+='<div class="h" style="left:640px;top:338px;width:736px">¿Te gusta cómo quedó?</div>'+box(640,380,736,120,Y,'rgba(255,200,61,.1)')+tx(660,392,'Guárdala en el libro para volver a hacerla igual',17)+'<div class="a" style="left:660px;top:430px;width:480px;height:48px;background:rgba(4,12,38,.8);border:1px solid #6fdcff;padding:11px 14px;font-size:19px">Camisa del domingo<span class="y">|</span></div>'+bt(1164,430,190,'Guardar diseño','g',48,19)
b+=bt(640,540,236,'Ponérmela','',48,20)+bt(890,540,236,'Al ropero','',48,20)+bt(1140,540,236,'Coser otra','n',48,20)
page('s2_resultado',BGR,b)
b=shell('Libro de diseños')
for i,(n,t,m,c) in enumerate([('Camisa del domingo','Camisa','4 lino',2),('Azul del gremio','Jubón','4 lino',1),('Para el barro','Pantalón','3 lino',4),('Fiesta','Falda tableada','3 lino',5)]):
    y=204+i*92;on=i==0
    b+=box(214,y,420,80,Y if on else 'rgba(111,220,255,.4)','rgba(255,200,61,.18)' if on else 'rgba(111,220,255,.08)')+f'<div class="a" style="left:230px;top:{y+16}px;width:44px;height:44px;transform:skewX(-10deg);background:{COL[c]};border:1px solid #fff6"></div>'+tx(296,y+12,n,21,'',1)+tx(296,y+44,f'{t} · {m}',15,'dim')
b+=fig('fig_s2.png',690)+tx(980,206,'Camisa del domingo',28,'',1)+tx(980,246,'La misma forma y los mismos detalles.<br>Puedes cambiarle el color.',16,'dim')+sw(984,312,2)+box(980,436,396,50,V)+tx(998,448,'4 lino',19)+'<div class="a v" style="right:236px;top:449px">tienes 9</div>'+box(980,494,396,50,V)+tx(998,506,f'Uso de la mesa {K(2)}',19)+bt(980,590,396,'Coser igual','g',54,24)+bt(980,662,190,'Cambiar nombre','n',38,15)+bt(1186,662,190,'Borrar','x',38,15)
page('s3_libro',BGR,b)
# the furniture, front and from above
W=lambda x,y,w,h,f,e='':f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{f}" stroke="#24170d" stroke-width="3" {e}/>'
roll=lambda x,y,c:f'<circle cx="{x}" cy="{y}" r="25" fill="{c}" stroke="#24170d" stroke-width="3"/><circle cx="{x}" cy="{y}" r="15" fill="none" stroke="#0004" stroke-width="2"/><circle cx="{x}" cy="{y}" r="6" fill="#6b4423"/>'
t=lambda x,y,s,a='middle',z=22:f'<text x="{x}" y="{y}" font-size="{z}" text-anchor="{a}" fill="#f2faff">{s}</text>'
front=W(150,430,560,30,'#8a5a30')+W(170,460,34,270,'#6b4423')+W(656,460,34,270,'#6b4423')+W(204,640,452,22,'#7a4e29')+W(470,462,170,70,'#7a4e29')+'<circle cx="555" cy="497" r="7" fill="#d8b45a"/>'+''.join(roll(x,613,c) for x,c in((245,'#e0d6bc'),(300,'#33508c'),(355,'#9e2929'),(410,'#2e6b3d')))
front+=W(150,190,20,240,'#6b4423')+W(690,190,20,240,'#6b4423')+W(150,190,560,18,'#7a4e29')+''.join(f'<rect x="{x}" y="222" width="24" height="42" rx="5" fill="{c}" stroke="#24170d" stroke-width="2"/>' for x,c in zip(range(200,680,46),COL))+'<path d="M170 264H690" stroke="#6b4423" stroke-width="8"/>'
front+='<path d="M210 428q90-26 210-8l70 8z" fill="#e0d6bc" stroke="#24170d" stroke-width="3"/><path d="M520 424l66-26M520 400l66 24" stroke="#c9d3dc" stroke-width="7"/><circle cx="512" cy="398" r="9" fill="none" stroke="#c9d3dc" stroke-width="5"/><circle cx="512" cy="424" r="9" fill="none" stroke="#c9d3dc" stroke-width="5"/><ellipse cx="640" cy="415" rx="28" ry="16" fill="#9e2929" stroke="#24170d" stroke-width="3"/><path d="M630 404l-5-20M642 401l2-22M652 405l8-18" stroke="#e8eef4" stroke-width="3"/>'
front+='<path d="M150 760H710M150 748v24M710 748v24M740 430V730M728 430h24M728 730h24" stroke="#6fdcff" stroke-width="3" fill="none"/>'+t(430,792,'1,8 m')+t(766,588,'0,9 m','start')+t(430,160,'De frente',z=28)
top=W(960,300,470,210,'#8a5a30')+'<path d="M1000 480q60-120 200-140l60 90q-120 0-160 60z" fill="#e0d6bc" stroke="#24170d" stroke-width="3"/><path d="M960 318h470" stroke="#6b4423" stroke-width="16"/><circle cx="1195" cy="610" r="42" fill="#ffc83d"/>'+t(1195,618,'1').replace('#f2faff','#18224f')+t(1195,690,'quien cose, uno por vez')+'<g fill="none" stroke="#6fdcff" stroke-width="3" stroke-dasharray="8 7"><circle cx="1330" cy="650" r="30"/><circle cx="1410" cy="690" r="30"/></g>'+t(1385,760,'los demás esperan',z=19)+t(1195,160,'Desde arriba',z=28)+t(1195,282,'0,8 m de fondo',z=19)
b=f'<div class="win" style="left:60px;top:90px;width:1480px;height:750px"></div><div class="ttl" style="left:42px;top:62px">Mesa de sastre</div><svg class="a" width="1600" height="900" font-family="K">{front}{top}</svg>'
page('s4_mueble',BGR,b)
for f in ('figura_oso.png',): pass
