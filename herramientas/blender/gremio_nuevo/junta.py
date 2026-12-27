import sys
from PIL import Image
v=sys.argv[1:]; q=[[Image.open(f"salida/rincon/{n}_{k}.png").convert("RGB").resize((1000,562)) for k in "AB"] for n in v]
W=Image.new("RGB",(2000,562*len(v)))
for j,r in enumerate(q):
    for i,x in enumerate(r): W.paste(x,(i*1000,j*562))
W.save("salida/rincon/prueba.jpg",quality=92)
