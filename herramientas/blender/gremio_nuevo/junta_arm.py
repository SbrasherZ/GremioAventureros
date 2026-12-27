import sys
from PIL import Image
v,*ks=sys.argv[1:]
rows=[[Image.open(f"salida/armaduras/{k}_{v}_{l}.png").convert("RGB") for l in("hoy","A","B")] for k in ks]
h=max(r[0].height for r in rows); W=Image.new("RGB",(sum(sum(i.width for i in r)+16 for r in rows),h)); x=0
for r in rows:
    for i in r: W.paste(i,(x,0)); x+=i.width
    x+=16
W.save("salida/armaduras/prueba.jpg",quality=93); print(W.size)
