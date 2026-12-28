# HUD mock-up, drawn over a real capture of the hall. python gen.py  -> maqueta_tranquilo.html, maqueta_avisos.html
CSS='''
@font-face{font-family:P;src:url(../../../Juego/Assets/Resources/Interfaz/texgyrepagella-regular.otf)}
*{box-sizing:border-box;margin:0}body{width:1600px;height:900px;overflow:hidden;font:20px P;color:#eef4ff;background:url(../../galeria/gremio_nuevo/unity_mostrador_nivel3.jpg)}
.p{position:absolute;background:linear-gradient(180deg,rgba(17,33,72,.90),rgba(9,19,44,.90));border:1.5px solid #c9a55a;border-radius:7px;box-shadow:0 0 0 3px rgba(9,19,44,.85),0 0 0 4px rgba(201,165,90,.45),0 6px 18px rgba(0,0,0,.45)}
.g{color:#f0cf86}.d{color:#a9bbdc}.k{display:inline-block;min-width:30px;text-align:center;border:1.5px solid #c9a55a;border-radius:5px;background:#1c3a7c;color:#fff;font-size:19px;line-height:27px;padding:0 6px}
.coin{display:inline-block;width:17px;height:17px;border-radius:50%;vertical-align:-2px;margin:0 9px 0 4px;border:1.5px solid rgba(0,0,0,.45)}
.s{background:radial-gradient(circle at 35% 30%,#fff,#9fabbd)}.c{background:radial-gradient(circle at 35% 30%,#ffc08a,#b8622b)}
.o{text-shadow:0 0 4px #000,0 1px 3px #000,0 0 9px #000}
.item{display:flex;gap:13px;align-items:center;padding:10px 14px;border-top:1px solid rgba(201,165,90,.28)}.item:first-of-type{border:0}
.i{width:38px;height:38px;flex:none;border-radius:50%;border:1.5px solid #c9a55a;background:#1c3a7c;display:grid;place-items:center}
.t{height:4px;background:rgba(255,255,255,.16);border-radius:2px;margin-top:5px}.t b{display:block;height:100%;border-radius:2px;background:#f0cf86}
.slot{width:62px;height:62px;border:1.5px solid rgba(201,165,90,.8);border-radius:7px;background:rgba(12,24,54,.82);position:relative;display:grid;place-items:center}
.slot img{width:46px}.slot u{position:absolute;left:5px;top:1px;font-size:15px;text-decoration:none;color:#f0cf86}.slot em{position:absolute;right:5px;bottom:0;font-style:normal;font-size:17px}
'''
crest='''<svg width="74" height="84" viewBox="0 0 74 84"><path d="M4 5h66v36c0 21-15 33-33 40C19 74 4 62 4 41z" fill="#7d2030" stroke="#e2c27c" stroke-width="4"/><path d="M37 7v71c17-7 31-18 31-37V7z" fill="#234a96"/><path d="M37 20l6 14 15 1-12 10 4 15-13-8-13 8 4-15-12-10 15-1z" fill="#f0cf86"/></svg>'''
ic=lambda p:f'<svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="#f3dca5" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round">{p}</svg>'
moon=ic('<path d="M20 14A8.5 8.5 0 1 1 10 4a7 7 0 0 0 10 10z"/>');group=ic('<circle cx="8" cy="8" r="3.4"/><circle cx="17" cy="9" r="2.7"/><path d="M2 20c0-4 3-6 6-6s6 2 6 6M15 14c4 0 7 2 7 5"/>');bag=ic('<path d="M5 8h14l1 13H4zM9 8c0-6 6-6 6 0"/>')
def guild(hour,sun):
    return f'''<div style="position:absolute;left:0;right:0;top:16px;text-align:center" class="o"><svg width="190" height="42" viewBox="0 0 190 42"><path d="M12 38Q95-22 178 38" fill="none" stroke="#c9a55a" stroke-width="2" opacity=".85"/><circle cx="{sun[0]}" cy="{sun[1]}" r="8.5" fill="{sun[2]}" stroke="#fff" stroke-width="1.5"/></svg><div style="margin-top:-16px;font-size:25px">{hour}</div><div style="font-size:18px;color:#dfe8fb">Lunes, 1 de Primavera</div></div>'''
def bar(hungry):
    I='../../../Juego/Assets/Resources/Iconos/'
    s=''.join(f'<div class="slot"><u>{k}</u>{f"<img src={I}{n}.png><em>{c}</em>" if n else ""}</div>' for k,n,c in((6,'pocion_menor',3),(7,'pan',2),(8,'cantimplora_llena',1),(9,'',0)))
    need=f'''<div style="position:absolute;left:-84px;top:3px;width:56px;height:56px"><svg width="56" height="56" viewBox="0 0 56 56"><circle cx="28" cy="28" r="24" fill="rgba(12,24,54,.86)" stroke="rgba(255,255,255,.2)" stroke-width="5"/><circle cx="28" cy="28" r="24" fill="none" stroke="#f0a03c" stroke-width="5" stroke-dasharray="42 151" transform="rotate(-90 28 28)" stroke-linecap="round"/></svg><img src={I}pan.png style="position:absolute;left:12px;top:12px;width:32px"></div>''' if hungry else ''
    return f'<div style="position:absolute;left:662px;bottom:30px;display:flex;gap:9px">{need}{s}</div>'
act=lambda t:f'<div class="o" style="position:absolute;left:0;right:0;top:496px;text-align:center;font-size:23px"><span class="k">E</span>&nbsp; {t}</div><div style="position:absolute;left:797px;top:447px;width:6px;height:6px;border-radius:50%;background:#fff;box-shadow:0 0 4px #000"></div>'
calm=guild('10:20',(75,11,'#ffd76a'))+act('Atender la recepción')+bar(False)
todo=f'''<div class="p" style="right:26px;top:24px;width:392px;padding:4px 0">
<div class="item"><div class="i">{bag}</div><div style="flex:1"><div>Tobias pide un <span class="g">peto</span></div><div class="d" style="font-size:17px">Te espera en la tienda</div><div class="t"><b style="width:62%"></b></div></div></div>
<div class="item"><div class="i">{group}</div><div style="flex:1"><div>Grupo de 3 pide permiso</div><div class="d" style="font-size:17px">Mazmorra E, riesgo moderado</div><div class="t"><b style="width:35%"></b></div></div></div>
<div class="item"><div class="i">{moon}</div><div style="flex:1"><div>Mazmorra nocturna abierta</div><div class="d" style="font-size:17px">Hay que cerrarla antes de las 6:00</div></div></div></div>'''
log='''<div class="o" style="position:absolute;left:30px;bottom:32px;font-size:20px;line-height:30px;width:560px"><div style="opacity:.6">Mira volvió de la cueva: éxito</div><div style="opacity:.85">Haruto se levanta para la mazmorra nocturna</div><div><span class="g">+</span> 27<i class="coin s"></i>a la caja del gremio</div></div>'''
busy=guild('21:05',(165,29,'#dfe8ff'))+todo+log+act('Atender la recepción')+bar(True)
for n,b in(('tranquilo',calm),('avisos',busy)): open(f'maqueta_{n}.html','w',encoding='utf8').write(f'<!doctype html><meta charset=utf-8><style>{CSS}</style>{b}')
