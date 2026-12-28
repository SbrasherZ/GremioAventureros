# The four styles in a fight, with the party at the side. python gen_combate.py -> combate_2..5.html
import importlib.util
def load(n):
    s=importlib.util.spec_from_file_location(n,n+'.py'); m=importlib.util.module_from_spec(s); s.loader.exec_module(m); return m
g,g4,g5=load('gen'),load('gen4'),load('gen5')
I='../../../Juego/Assets/Resources/Iconos/'
BG='url(fondo_combate.jpg)'
P=[('Mira','mira',74,'','#5fd06a'),('Lyra','lyra',19,'Envenenada','#ff5a4d'),('Sen','sen',0,'Caída · 24 s','#777')]
SK=[(1,'arma_sword',0),(2,'arma_shield',0),(3,'arma_axe',7),(4,'fragmento_raro',0),(5,'',0)]
IT=[(6,'pocion_menor',3),(7,'pan',2),(8,'cantimplora_llena',1)]
FO=[(410,336,100),(912,352,45),(1178,306,80)]
def page(n,css,body): open(f'combate_{n}.html','w',encoding='utf8').write(f'<!doctype html><meta charset=utf-8><style>{css}.a{{position:absolute}}</style>{body}')
def bar(w,h,pct,col,extra='',back='rgba(0,0,0,.55)'): return f'<div style="width:{w}px;height:{h}px;background:{back};{extra}"><div style="width:{pct}%;height:100%;background:{col}"></div></div>'
aim='<div class="a" style="left:796px;top:446px;width:8px;height:8px;border-radius:50%;background:#fff;box-shadow:0 0 4px #000"></div>'
def cool(sec,shape): return f'<div class="a" style="inset:0;{shape};background:rgba(4,8,20,.72);display:grid;place-items:center;font-size:28px;font-weight:700;color:#fff">{sec}</div>' if sec else ''

# 2 system window, navy and gold
css=g.CSS.replace('url(../../galeria/gremio_nuevo/unity_mostrador_nivel3.jpg)',BG)+'.b{border:1px solid #c9a55a;border-radius:4px;overflow:hidden}'
b2=lambda w,h,p,c:bar(w,h,p,c,'border:1px solid #c9a55a;border-radius:4px;overflow:hidden')
R='linear-gradient(#ff8b7a,#b92b2b)';GR='linear-gradient(#86e28a,#2c9140)';BL='linear-gradient(#8cc4ff,#2c62c4)';YE='linear-gradient(#ffe08a,#c78d1e)'
party=''.join(f'''<div class="p" style="left:26px;top:{176+i*84}px;width:262px;height:70px;padding:8px 12px 0 76px;{"filter:grayscale(1) brightness(.75)" if h==0 else ""}"><img class="a" src="cara_{f}.png" style="left:8px;top:7px;width:54px;border-radius:50%;border:2px solid #c9a55a"><div style="display:flex;justify-content:space-between"><span>{n}</span><span style="font-size:16px;color:{'#a8e07a' if 'Env' in st else '#ffd0c8'};line-height:26px">{st}</span></div>{b2(172,14,h,GR if h>50 else R)}</div>''' for i,(n,f,h,st,_) in enumerate(P))
foe=f'<div class="p" style="left:580px;top:22px;width:440px;padding:8px 18px 14px;text-align:center"><div style="font-size:23px">Goblin de élite <span class="g" style="font-size:18px">nv. 9</span></div>{b2(400,18,58,R)}</div>'
heads=''.join(f'<div class="a" style="left:{x-38}px;top:{y}px">{b2(76,8,h,R)}</div>' for x,y,h in FO)
sk=''.join(f'<div class="slot" style="width:72px;height:72px;overflow:hidden">{f"<img src={I}{n}.png style=width:54px>" if n else ""}{cool(c,"")}<u style="font-size:17px">{k}</u></div>' for k,n,c in SK)
it=''.join(f'<div class="slot" style="width:54px;height:54px"><u>{k}</u><img src={I}{n}.png style="width:40px"><em>{c}</em></div>' for k,n,c in IT)
page(2,css,f'''<div class="p" style="left:26px;top:28px;width:392px;height:122px;padding:9px 16px 0 128px"><img class="a" src="cara_yo.png" style="left:12px;top:10px;width:96px;border-radius:50%;border:3px solid #c9a55a"><div class="a" style="left:80px;top:80px;width:32px;height:32px;border-radius:50%;background:#1c3a7c;border:2px solid #c9a55a;text-align:center;line-height:27px">12</div><div style="font-size:23px;margin-bottom:3px">Kaede</div>{b2(244,21,82,GR)}<div style="height:6px"></div>{b2(244,13,60,BL)}<div style="height:6px"></div>{b2(244,13,45,YE)}</div>
{party}{foe}{heads}<div class="p" style="right:26px;top:24px;width:300px;padding:11px 16px"><div class="g" style="font-size:18px">Bosque del Molino</div><div style="font-size:22px">Goblins vencidos <b style="float:right">3 / 8</b></div></div>
<div class="a" style="left:0;right:0;bottom:28px;display:flex;justify-content:center;align-items:flex-end;gap:9px">{sk}<div style="width:22px"></div>{it}</div>{aim}''')

# 3 wood and paper
css=g4.css3.replace('url(../../galeria/gremio_nuevo/unity_mostrador_nivel3.jpg)',BG)
b3=lambda w,h,p,c:bar(w,h,p,c,'border:3px solid #38210f;border-radius:8px;overflow:hidden;box-shadow:0 2px 4px rgba(0,0,0,.5)','#2b1709')
R3='linear-gradient(#e0705a,#96271d)';G3='linear-gradient(#a5c95e,#567a22)';B3='linear-gradient(#7fb2cf,#2f6488)';Y3='linear-gradient(#f0c764,#b57d1c)'
party=''.join(f'''<div class="a" style="left:32px;top:{36+i*106}px;width:300px;height:92px;transform:rotate({(-1,.8,-.6)[i]}deg);background:radial-gradient(circle at 20% 10%,#fdf1d3,#ead1a0);border:1px solid #a8824b;box-shadow:0 6px 12px rgba(0,0,0,.5);padding:10px 14px 0 98px;{"filter:grayscale(.9) brightness(.72)" if h==0 else ""}"><img class="a" src="cara_{f}.png" style="left:11px;top:9px;width:74px;border:3px solid #6b431f"><div style="font-size:24px;line-height:27px">{n}</div>{b3(180,19,h,G3 if h>50 else R3)}<div style="font-size:17px;color:#a3281d;line-height:21px">{st}</div></div>''' for i,(n,f,h,st,_) in enumerate(P))
heads=''.join(f'<div class="a" style="left:{x-40}px;top:{y-3}px">{b3(80,14,h,R3)}</div>' for x,y,h in FO)
sk=''.join(f'<div class="bag" style="width:78px;height:78px"><u style="z-index:2">{k}</u>{f"<img src={I}{n}.png style=width:54px>" if n else ""}{cool(c,"border-radius:9px")}</div>' for k,n,c in SK)
it=''.join(f'<div class="bag" style="width:60px;height:60px"><u>{k}</u><img src={I}{n}.png style="width:40px"><em>{c}</em></div>' for k,n,c in IT)
page(3,css,f'''{party}<div class="rope" style="left:640px;height:26px"></div><div class="rope" style="left:954px;height:26px"></div><div class="wood" style="left:580px;top:18px;width:440px;height:84px;padding:7px 28px;text-align:center"><div style="font-size:25px;line-height:32px">Goblin de élite <span style="font-size:19px;color:#f3cf86">nv. 9</span></div>{b3(378,23,58,R3)}</div>{heads}
<div class="note" style="top:44px;width:310px;transform:rotate(1.2deg)">Goblins vencidos<small>Bosque del Molino</small><b style="font-size:25px">3 / 8</b></div>
<div class="wood" style="left:32px;bottom:28px;width:392px;height:132px;padding:12px 16px 0 134px"><img class="a" src="cara_yo.png" style="left:14px;top:13px;width:98px;border:4px solid #38210f;border-radius:8px"><div class="a" style="left:92px;top:84px;width:36px;height:36px;border-radius:50%;background:#c79a4b;border:3px solid #38210f;color:#2f1a0b;text-shadow:none;text-align:center;line-height:29px">12</div><div style="font-size:24px;line-height:28px">Kaede</div>{b3(228,25,82,G3)}<div style="height:4px"></div>{b3(228,16,60,B3)}<div style="height:4px"></div>{b3(228,16,45,Y3)}</div>
<div class="a" style="left:566px;bottom:28px;display:flex;align-items:flex-end;gap:12px">{sk}<div style="width:14px"></div>{it}</div>{aim}''')

# 4 bold anime
css=g4.css4.replace('url(../../galeria/gremio_nuevo/unity_mostrador_nivel3.jpg)',BG)
b4=lambda w,h,p,c:bar(w,h,p,c,'transform:skewX(-24deg);border:2px solid #fff;box-shadow:0 2px 6px rgba(0,0,0,.6)','rgba(20,29,78,.85)')
party=''.join(f'''<div class="a" style="left:30px;top:{34+i*96}px;width:330px;height:82px;{"filter:grayscale(1) brightness(.7)" if h==0 else ""}"><img class="a" src="cara_{f}.png" style="left:0;top:0;width:80px;border-radius:50%;border:4px solid {'#fff' if h>50 else '#ff5a4d' if h else '#fff'};z-index:1;box-shadow:0 4px 9px rgba(0,0,0,.5)"><div class="a o big" style="left:92px;top:2px;font-size:25px">{n} <span style="font:700 16px 'Segoe UI';color:{'#b7f06a' if 'Env' in st else '#fff'}">&nbsp;{st}</span></div><div class="a" style="left:82px;top:43px">{b4(200,19,h,'#4fe08a' if h>50 else '#ff5a4d')}</div></div>''' for i,(n,f,h,st,_) in enumerate(P))
heads=''.join(f'<div class="a" style="left:{x-38}px;top:{y-2}px">{b4(76,11,h,"#ff3f5e")}</div>' for x,y,h in FO)
sk=''.join(f'<div class="sl" style="width:80px;height:80px"><u style="z-index:2;font-size:17px">{k}</u>{f"<img src={I}{n}.png style=left:11px;top:9px;width:58px>" if n else ""}{cool(c,"")}</div>' for k,n,c in SK)
it=''.join(f'<div class="sl" style="width:60px;height:60px"><u>{k}</u><img src={I}{n}.png style="left:9px;top:7px;width:42px"><em>{c}</em></div>' for k,n,c in IT)
page(4,css,f'''{party}<div class="a o" style="left:560px;top:20px;width:480px;text-align:center"><span class="big" style="font-size:30px">Goblin de élite</span> <span style="background:#ff3f5e;padding:0 9px;font-weight:900;font-size:19px;text-shadow:none">9</span></div><div class="a" style="left:580px;top:66px">{b4(440,24,58,'linear-gradient(90deg,#e0264f,#ff6a5e)')}</div>{heads}
<div class="sk" style="right:-40px;top:24px;width:340px;height:78px;background:rgba(20,29,78,.88);border-left:9px solid #ffc83d"></div><div class="a" style="right:28px;top:29px;text-align:right">Goblins vencidos<div class="big" style="font-size:31px;line-height:34px">3<span style="font-size:21px;color:#b9c4f5"> / 8</span></div></div>
<div class="a" style="left:30px;bottom:30px;width:480px;height:124px"><img class="a" src="cara_yo.png" style="left:0;top:0;width:122px;border-radius:50%;border:5px solid #ffc83d;z-index:1;box-shadow:0 5px 12px rgba(0,0,0,.6)"><div class="a big" style="left:82px;top:86px;z-index:2;background:#ffc83d;color:#18224f;font-size:21px;padding:0 9px">12</div><div class="a o big" style="left:140px;top:-6px;font-size:32px">Kaede</div><div class="a" style="left:130px;top:42px">{b4(320,29,82,'linear-gradient(90deg,#2fc46f,#86f5a8)')}</div><div class="a" style="left:128px;top:78px">{b4(250,15,60,'#4b8bff')}</div><div class="a" style="left:128px;top:101px">{b4(250,15,45,'#ffc83d')}</div><div class="a o big" style="left:392px;top:42px;font-size:20px">82%</div></div>
<div class="a" style="left:590px;bottom:32px;display:flex;align-items:flex-end;gap:12px">{sk}<div style="width:16px"></div>{it}</div>{aim}''')

# 5 isekai system
css=g5.CSS.replace('url(../../galeria/gremio_nuevo/unity_mostrador_nivel3.jpg)',BG)
def sbar(w,h,p,c,hi): # the long bar with its slanted end
    k=h*.8; q=w*p/100
    return f'<svg width="{w+4}" height="{h+4}" viewBox="-2 -2 {w+4} {h+4}" style="display:block;filter:drop-shadow(0 0 5px {c})"><path d="M0 0H{w}L{w-k} {h}H0z" fill="rgba(5,16,40,.82)" stroke="#cdf3ff" stroke-width="1.5"/>'+(f'<path d="M0 0H{q}L{max(0,q-k)} {h}H0z" fill="{c}"/><path d="M0 0H{q}L{max(0,q-k*.35)} {h*.35}H0z" fill="{hi}" opacity=".8"/>' if p else '')+'</svg>'
hexface=lambda f,s:f'<div class="a" style="left:0;top:0;width:{s}px;height:{s*1.12:.0f}px;filter:drop-shadow(0 0 6px rgba(90,205,255,.95))"><div style="width:100%;height:100%;background:#8fe5ff;clip-path:polygon(50% 0,100% 25%,100% 75%,50% 100%,0 75%,0 25%)"><div style="position:absolute;inset:3px;background:url(cara_{f}.png) center/cover;clip-path:polygon(50% 0,100% 25%,100% 75%,50% 100%,0 75%,0 25%)"></div></div></div>'
party=''.join(f'''<div class="a" style="left:46px;top:{176+i*80}px;width:330px;height:70px;{"filter:grayscale(1) brightness(.72)" if h==0 else ""}">{hexface(f,56)}<div class="a glow" style="left:68px;top:1px;font-weight:600">{n} <span style="font-size:17px;font-weight:400;color:{'#b7f06a' if 'Env' in st else '#fff'}">&nbsp;{st}</span></div><div class="a" style="left:66px;top:32px">{sbar(200,14,h,'#5fdc7c' if h>50 else '#ff5d55','#e4ffe9' if h>50 else '#ffd8d4')}</div></div>''' for i,(n,f,h,st,_) in enumerate(P))
heads=''.join(f'<div class="a" style="left:{x-38}px;top:{y-2}px">{sbar(76,8,h,"#ff5d55","#ffd8d4")}</div>' for x,y,h in FO)
sk=''.join(g5.hexs(k,n,'',x) for (k,n,c),x in zip(SK,range(520,960,86)))
it=''.join(g5.hexs(k,n,c,x) for (k,n,c),x in zip(IT,range(984,1250,86)))
cd='<div class="a glow" style="left:692px;bottom:26px;width:84px;height:92px;background:rgba(3,9,24,.72);clip-path:polygon(50% 3%,95% 26%,95% 74%,50% 97%,5% 74%,5% 26%);display:grid;place-items:center;font-size:30px;font-weight:700">7</div>'
page(5,css,f'''<div class="a" style="left:30px;top:26px;width:520px;height:120px">{hexface('yo',104)}<div class="a" style="left:78px;top:86px;background:#0b2c52;border:1.5px solid #6fdcff;font-weight:700;padding:0 8px;z-index:2">12</div><div class="a glow" style="left:118px;top:-2px;font-size:25px;font-weight:600">Kaede</div><div class="a" style="left:114px;top:32px">{sbar(330,24,82,'#5fdc7c','#e4ffe9')}</div><div class="a" style="left:114px;top:65px">{sbar(250,12,60,'#4aa8ff','#dff0ff')}</div><div class="a" style="left:114px;top:86px">{sbar(250,12,45,'#ffc861','#fff3d6')}</div><div class="a glow" style="left:376px;top:62px;font-size:19px">107 / 130</div></div>{party}{heads}
<svg class="a" style="left:690px;top:176px;filter:drop-shadow(0 0 5px rgba(255,90,80,1))" width="200" height="140"><path d="M4 124L62 46H190" fill="none" stroke="#ff9a92" stroke-width="2"/><circle cx="4" cy="124" r="5" fill="#fff"/></svg><div class="win" style="left:752px;top:138px;width:330px;padding:12px 18px 14px;--l:#ff8078;--g:255,90,80"><div style="font-size:22px;font-weight:600;margin-bottom:7px">Goblin de élite <span style="float:right;font-weight:400;font-size:18px;line-height:27px">Nv. 9</span></div>{sbar(290,16,58,'#ff5d55','#ffd8d4')}</div>
<div class="win" style="right:40px;top:30px;width:330px"><div class="tag">MISIÓN</div><div style="font-size:23px;margin-top:5px">Goblins vencidos <b style="float:right;color:#8fe5ff">3 / 8</b></div></div>{sk}{cd}{it}{aim}''')
