# Style 4 (anime) in six more moments. python gen_anime.py -> anime_1..6.html
import importlib.util
def load(n):
    s=importlib.util.spec_from_file_location(n,n+'.py'); m=importlib.util.module_from_spec(s); s.loader.exec_module(m); return m
g4=load('gen4'); c=load('gen_combate')
I=c.I; b4=c.b4; G='../../galeria/'
SK=''.join(f'<div class="sl" style="width:80px;height:80px"><u style="z-index:2;font-size:17px">{k}</u>{f"<img src={I}{n}.png style=left:11px;top:9px;width:58px>" if n else ""}{c.cool(s,"")}</div>' for k,n,s in c.SK)
IT=''.join(f'<div class="sl" style="width:60px;height:60px"><u>{k}</u><img src={I}{n}.png style="left:9px;top:7px;width:42px"><em>{q}</em></div>' for k,n,q in c.IT)
Y='#ffc83d'; N='rgba(20,29,78,.92)'
CSS=g4.css4+'''.a{position:absolute}body{background-size:cover!important}
.k{display:inline-block;background:#ffc83d;color:#18224f;font:900 22px/34px "Segoe UI";min-width:34px;padding:0 9px;text-align:center;transform:rotate(-4deg);box-shadow:0 3px 0 #a87608;margin-right:12px;text-shadow:none}
.pl{position:absolute;background:rgba(20,29,78,.92);clip-path:polygon(0 0,100% 0,calc(100% - 22px) 100%,0 100%)}.wh{background:#fff;color:#18224f;text-shadow:none}.y{color:#ffd968}.dim{color:#b9c4f5}'''
def page(n,bg,body,shade='rgba(8,10,30,.12)'):
    css=CSS.replace('url(../../galeria/gremio_nuevo/unity_mostrador_nivel3.jpg)','none')+f'body{{background:linear-gradient({shade},{shade}),url({bg}) center/cover!important}}'
    open(f'anime_{n}.html','w',encoding='utf8').write(f'<!doctype html><meta charset=utf-8><style>{css}</style>{body}')
def clock(t,d,moon=False):
    m=f'<div class="a" style="left:214px;top:28px">{g4.big(g4.g.moon)}</div>' if moon else '<div class="a" style="left:222px;top:37px;width:34px;height:34px;border-radius:50%;background:#ffd968;box-shadow:0 0 0 5px rgba(255,217,104,.35)"></div>'
    return f'<div class="sk" style="left:-40px;top:22px;width:330px;height:86px;background:linear-gradient(90deg,#2541c4,#3f6bff);border-right:9px solid {Y}"></div><div class="a big" style="left:30px;top:15px;font-size:58px;line-height:62px">{t}</div><div class="a" style="left:33px;top:74px;font-size:19px">{d}</div>{m}'
def party(rows,top=34):
    o=''
    for i,(n,f,h,st) in enumerate(rows):
        o+=f'''<div class="a" style="left:30px;top:{top+i*96}px;width:330px;height:82px;{"filter:grayscale(1) brightness(.75)" if h==0 else ""}"><img class="a" src="cara_{f}.png" style="left:0;top:0;width:80px;border-radius:50%;border:4px solid {'#ff5a4d' if 0<h<=50 else '#fff'};z-index:1;box-shadow:0 4px 9px rgba(0,0,0,.5)"><div class="a o big" style="left:92px;top:2px;font-size:25px">{n} <span style="font:700 16px 'Segoe UI'">&nbsp;{st}</span></div><div class="a" style="left:82px;top:43px">{b4(200,19,h,'#4fe08a' if h>50 else '#ff5a4d')}</div><div class="a o" style="left:296px;top:38px;font-size:17px">{round(h*1.2)}/120</div></div>'''
    return o
def me(h,mp,st,lv=12):
    col='linear-gradient(90deg,#2fc46f,#86f5a8)' if h>30 else 'linear-gradient(90deg,#e0264f,#ff6a5e)'
    return f'''<div class="a" style="left:30px;bottom:30px;width:480px;height:124px"><img class="a" src="cara_yo.png" style="left:0;top:0;width:122px;border-radius:50%;border:5px solid {Y if h>30 else '#ff3f5e'};z-index:1;box-shadow:0 5px 12px rgba(0,0,0,.6)"><div class="a big" style="left:82px;top:86px;z-index:2;background:{Y};color:#18224f;font-size:21px;padding:0 9px">{lv}</div><div class="a o big" style="left:140px;top:-6px;font-size:32px">Kaede</div><div class="a" style="left:130px;top:42px">{b4(320,29,h,col)}</div><div class="a" style="left:128px;top:78px">{b4(250,15,mp,'#4b8bff')}</div><div class="a" style="left:128px;top:101px">{b4(250,15,st,Y)}</div><div class="a o big" style="left:350px;top:42px;font-size:20px">{round(h*1.3)}/130</div></div>'''
bars=f'<div class="a" style="left:590px;bottom:32px;display:flex;align-items:flex-end;gap:12px">{SK}<div style="width:16px"></div>{IT}</div>'
act=lambda t,top=488,k='E':f'<div class="a" style="left:0;right:0;top:{top}px;display:flex;justify-content:center"><div style="background:{Y};color:#18224f;width:48px;height:48px;font:900 28px/46px \'Segoe UI\';text-align:center;transform:rotate(-5deg);box-shadow:0 4px 0 #a87608">{k}</div><div style="background:{N};height:42px;margin-top:3px;line-height:39px;padding:0 30px 0 18px;clip-path:polygon(0 0,100% 0,calc(100% - 14px) 100%,0 100%);font-size:23px">{t}</div></div>'
quest=lambda t,n,m:f'<div class="sk" style="right:-40px;top:24px;width:430px;height:78px;background:{N};border-left:9px solid {Y}"></div><div class="a" style="right:28px;top:29px;text-align:right">{t}<div class="big" style="font-size:31px;line-height:34px">{n}<span style="font-size:21px;color:#b9c4f5"> / {m}</span></div></div>'

# 1 quiet walk: everything full, so almost nothing on screen
page(1,'fondo_bosque.jpg',clock('9:40','Martes, 2 de Primavera')+quest('Manojos de hierbas medicinales',4,6)+act('Mantener para juntar')+c.aim+f'<div class="a" style="left:0;right:0;bottom:32px;display:flex;justify-content:center;gap:12px">{IT}</div>')

# 2 about to die, a friend on the ground
page(2,'fondo_cueva.jpg','<div class="a" style="inset:0;box-shadow:inset 0 0 150px 18px rgba(255,20,55,.6)"></div>'+party([('Mira','mira',46,''),('Lyra','lyra',68,''),('Sen','sen',0,'(caída)')])
 +act('Arrastrar a Sen',k='F')+c.aim+f'<div class="sk" style="right:-40px;top:24px;width:400px;height:78px;background:{N};border-left:9px solid {Y}"></div><div class="a" style="right:28px;top:29px;text-align:right">Pasaje · quedan 5<div class="dim" style="font-size:19px;line-height:32px">Botín 2<i class="coin s"></i>40<i class="coin c"></i></div></div>'
 +me(14,38,22)+bars)

# 3 selling by hand
page(3,G+'demo/gremio_mostrador.jpg',clock('11:20','Martes, 2 de Primavera')+f'''
<div class="a" style="left:300px;right:300px;bottom:40px;height:236px;background:{N};clip-path:polygon(0 0,100% 0,calc(100% - 34px) 100%,34px 100%)"></div>
<div class="a wh big" style="left:330px;bottom:256px;font-size:29px;padding:2px 26px 5px;transform:rotate(-2deg)">Yuki <span style="font:700 18px 'Segoe UI';color:#5566a8">Guerrera, rango F</span></div>
<div class="a" style="left:372px;bottom:196px;font-size:26px">Busca un peto</div>
<div class="a" style="left:372px;bottom:72px;width:104px;height:104px;background:#2c3c92;border-bottom:5px solid {Y}"><img src="{I}armadura_chest.png" style="width:88px;margin:8px"></div>
<div class="a" style="left:496px;bottom:134px;font-size:25px">Peto de acero</div><div class="a dim" style="left:496px;bottom:104px;font-size:20px">Poco común</div><div class="a dim" style="left:496px;bottom:72px;font-size:19px">Su bolsa: 31<i class="coin s"></i> · quedan 3 intentos</div>
<div class="a" style="left:806px;bottom:122px;text-align:center;width:200px"><div class="dim" style="font-size:18px;line-height:22px">Tu precio</div><div class="big" style="font-size:52px;line-height:56px">27<i class="coin s" style="width:30px;height:30px;vertical-align:1px"></i></div></div><div class="a big" style="left:780px;bottom:134px;font-size:30px;background:#3f6bff;width:42px;height:42px;line-height:38px;text-align:center">−</div><div class="a big" style="left:1000px;bottom:134px;font-size:30px;background:#3f6bff;width:42px;height:42px;line-height:38px;text-align:center">+</div><div class="a dim" style="left:806px;bottom:88px;width:200px;text-align:center;font-size:18px">sugerido 25<i class="coin s"></i></div>
<div class="a" style="left:1068px;bottom:140px;font-size:23px"><span class="k">E</span>Ofrecer</div><div class="a" style="left:1068px;bottom:88px;font-size:23px"><span class="k" style="background:#fff;box-shadow:0 3px 0 #8c97c9">Q</span>Guardarla</div>''')

# 4 level up
page(4,G+'gremio_nuevo/unity_sala_clase_alto.jpg',f'''<div class="a" style="left:0;right:0;top:300px;height:250px;transform:skewY(-4deg);background:linear-gradient(90deg,rgba(37,65,196,0),#2541c4 22%,#3f6bff 78%,rgba(63,107,255,0));border-top:7px solid {Y};border-bottom:7px solid {Y}"></div>
<div class="a" style="left:330px;top:296px;width:236px;height:236px;border-radius:50%;background:url(cara_yo.png) center/cover;border:9px solid #fff;box-shadow:0 10px 26px rgba(0,0,0,.5)"></div>
<div class="a o big" style="left:610px;top:306px;font-size:74px;line-height:78px;transform:rotate(-4deg)">¡Subiste de nivel!</div>
<div class="a big" style="left:640px;top:400px;font-size:56px;transform:rotate(-4deg)">12 <span class="y">➜ 13</span></div>
<div class="a" style="left:900px;top:398px;transform:rotate(-4deg);font-size:23px;line-height:32px"><b class="y">+2</b> puntos de atributos<br><b class="y">+1</b> punto de pasiva</div>
<div class="a" style="left:0;right:0;top:640px;text-align:center"><span style="background:{N};padding:9px 24px 11px;font-size:22px"><span class="k">TAB</span>Repartir puntos</span></div>''','rgba(8,10,40,.42)')

# 5 building
cards=''
for i,(n,f,p,on) in enumerate((('Soporte de armas','arma_sword','40<i class="coin c"></i>',0),('Yunque rúnico','yunque','20<i class="coin s"></i>',0),('Fogón de cocina','fogon','12<i class="coin s"></i>',1),('Podio de subastas','podio_subasta','30<i class="coin s"></i>',0))):
    cards+=f'<div style="width:176px;height:148px;position:relative;background:{"#fff" if on else N};color:{"#18224f" if on else "#fff"};border-bottom:7px solid {Y if on else "#3f6bff"};{"transform:translateY(-14px);" if on else ""}text-align:center;padding-top:9px"><img src="{I}{f}.png" style="width:70px;height:70px;object-fit:contain"><div style="font-size:18px;line-height:23px">{n}</div><div class="big" style="font-size:20px;line-height:26px">{p}</div></div>'
page(5,G+'gremio_nuevo/unity_recepcion_alto.jpg',f'''<svg class="a" style="left:0;top:0" width="1600" height="900"><path d="M660 560L950 560L1000 664L612 664Z" fill="rgba(79,224,138,.38)" stroke="#8df0b0" stroke-width="4"/><path d="M660 560V452H950V560M612 664V530H1000V664M612 530L660 452M1000 530L950 452" fill="none" stroke="#8df0b0" stroke-width="3" stroke-dasharray="10 7"/></svg>

<div class="sk" style="left:-40px;top:24px;width:350px;height:66px;background:linear-gradient(90deg,#2541c4,#3f6bff);border-right:9px solid {Y}"></div><div class="a big" style="left:30px;top:29px;font-size:35px">Construir</div>
<div class="sk" style="right:-40px;top:24px;width:340px;height:78px;background:{N};border-left:9px solid {Y}"></div><div class="a" style="right:28px;top:29px;text-align:right"><span class="dim" style="font-size:19px">Caja del gremio</span><div class="big" style="font-size:31px;line-height:36px">45<i class="coin s"></i>80<i class="coin c"></i></div></div>
<div class="a" style="right:30px;top:300px;font-size:20px;line-height:49px;background:{N};padding:10px 24px 12px 20px"><div><span class="k">Clic</span>Colocar</div><div><span class="k">R</span>Girar</div><div><span class="k">F</span>Otra variante</div><div><span class="k">B</span>Salir</div></div>
<div class="a" style="left:0;right:0;bottom:34px;display:flex;justify-content:center;gap:12px">{cards}</div>''')

# 6 back from the job: the sheet the game already shows, same lines
def mate(i,f,n,st,pay,xp,b): return f'<div class="a" style="left:640px;top:{246+i*92}px;width:530px;height:82px;background:rgba(255,255,255,.12)"><img src="cara_{f}.png" class="a" style="left:12px;top:7px;width:68px;border-radius:50%;border:4px solid {b}"><div class="a big" style="left:96px;top:8px;font-size:23px">{n}</div><div class="a" style="left:96px;top:42px;font-size:18px;color:{b}">{st}</div><div class="a big" style="right:18px;top:8px;font-size:23px">+{pay}<i class="coin s" style="margin-right:0"></i></div><div class="a dim" style="right:18px;top:43px;font-size:18px">+{xp} exp</div></div>'
page(6,G+'gremio_nuevo/unity_fuera_entrada_alto.jpg',f'''<div class="a" style="left:330px;top:150px;width:930px;height:600px;background:{N};clip-path:polygon(0 0,100% 0,calc(100% - 60px) 100%,0 100%)"></div>
<div class="a" style="left:300px;top:112px;transform:rotate(-3deg);background:{Y};color:#18224f;font:italic 900 50px/68px 'Segoe UI Black';padding:0 34px 8px 26px">¡Encargo cumplido!</div>
<div class="a" style="left:850px;top:176px;font-size:24px"><b class="y">[F]</b> Goblins del molino</div>
<div class="a big" style="left:372px;top:230px;font-size:25px">Objetivos <span class="y">2/2</span></div><div class="a" style="left:372px;top:270px;font-size:20px;line-height:34px">Campamento: 8/8<br>Pertrechos quemados: 2/2</div>
<div class="a big" style="left:372px;top:400px;font-size:25px">Sobrante</div><div class="a dim" style="left:372px;top:436px;font-size:18px">A tu mochila</div>
<div class="a" style="left:372px;top:470px;display:flex;gap:10px">{''.join(f'<div style="width:72px;height:72px;background:#2c3c92;border-bottom:4px solid #b9c4f5;position:relative"><img src="{I}{f}.png" style="width:56px;margin:8px"><b class="a" style="right:5px;bottom:0;font-size:18px">{q}</b></div>' for f,q in(('oreja_goblin',8),('hierbas',2)))}</div>
{mate(0,'yo','Kaede (tú)','volvió',6,240,'#ffc83d')}{mate(1,'mira','Mira','volvió',6,180,'#8df0b0')}{mate(2,'lyra','Lyra','volvió',6,180,'#8df0b0')}{mate(3,'sen','Sen','volvió inconsciente',6,90,'#ff9a92')}
<div class="a" style="left:372px;top:678px;font-size:22px"><span class="k">E</span>Continuar</div>''','rgba(8,10,40,.38)')
