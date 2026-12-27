# bash calidad_todo.sh: every piece in the three graphics, compared and exported. CUALES="baja" redoes only that one.
export ESTILO=A MODO=lleno B=${BLENDER:-D:/Blender/blender.exe}
one(){ CALIDAD=$1 NIVEL=${3:0:1} SALA=${3:1:1} ALMACEN=${3:2:1} $B -b --factory-startup --python calidades.py -- guardar $2 > salida/q_$2_$1.log 2>&1; grep -E "Error|line [0-9]+, in" salida/q_$2_$1.log | sed "s/^/$2 $1 /"; }
S="salon3:331 salon1:131 salon2:231 sala1:311 sala2:321 sala3:331 clase:331 almacen1:331 almacen2:332 almacen3:333"
for q in ${CUALES:-alta media baja}; do i=0; for t in $S; do one $q ${t%%:*} ${t##*:} & i=$((i+1)); [ $((i%4)) = 0 ] && wait; done; wait; done
$B -b --factory-startup --python calidades.py -- comparar $(for t in $S; do echo ${t%%:*}; done) 2>&1 | grep -E "PIEZAS|LEJOS|PESADAS|Error|line"
for q in ${CUALES:-alta media baja}; do $B -b --factory-startup --python entregar.py -- $q > salida/ent_$q.log 2>&1 & done; wait; grep -hE "ENTREGA|Error|line [0-9]+, in" salida/ent_*.log
