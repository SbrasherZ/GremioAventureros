using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Light isekai chatter between idling adventurers. Slots: {o} speaker gender suffix, {nombre} listener, {mision} speaker's last mission.
    public static class SmallTalk
    {
        public const double MissionLineChance = 0.25;
        const int NameRetries = 5;

        public static readonly string[] Lines =
        {
            "¿Notaste que hoy las nubes tienen forma de slime?",
            "Un slime azul me miró raro ayer y todavía no entiendo qué quería.",
            "El pan subió otra vez; a este paso cazo solo para desayunar.",
            "Un goblin me debe veinte cobres desde el martes y dice que se los comió su lobo.",
            "Soñé que un dragón me pedía la hora y me olvidé el reloj.",
            "¿Tú entiendes la letra de la recepcionista o también adivinas el rango?",
            "Dicen que mañana llueve, aunque el mago del clima siempre erra por dos días.",
            "Si ves un slime con sombrero, no preguntes: ya tiene dueño.",
            "Compré pan tan duro que sirve de escudo hasta rango E.",
            "Un goblin intentó pagarme con una piedra brillante; resultó ser un nabo pintado.",
            "Anoche soñé que mi espada hablaba y solo se quejaba de la humedad.",
            "La recepcionista escribió «mazmorra» o «manzana», y ahora no sé qué llevar.",
            "Qué calor hace hoy; hasta mi capa pide un descanso a la sombra.",
            "Un slime verde se quedó pegado a mi bota tres calles enteras.",
            "Por el precio de dos panes casi me compro una poción dudosa.",
            "Aquel goblin jura que me pagará cuando encuentre el tesoro del rey demonio.",
            "Soñé con un dragón dormido encima de mi bolsa de monedas.",
            "En el tablón hay un encargo con tres tachones y una carita feliz.",
            "Este viento norte trae olor a lluvia... o a fogata de trasgos.",
            "Juro que un slime me guiñó un ojo antes de saltar al río.",
            "El panadero dice que la harina mágica está cara, pero el bollo encogió.",
            "Un goblin me pidió fiado para comprarse una daga de madera.",
            "Soñé que me invocaban a otro mundo y me tocaba limpiar la taberna.",
            "La recepcionista anotó mi nombre con tanta prisa que parezco un hechizo.",
            "Si el cielo sigue así de gris, las botas no se nos secan hasta el verano.",
            "Vi dos slimes apilados haciéndose pasar por un barril de cerveza.",
            "Entre el pan y el agua de camino, la recompensa se va en la merienda.",
            "Todavía busco al goblin que apostó conmigo y salió corriendo en zig-zag.",
            "Soñé que un dragón me invitaba a tomar té, pero solo tenía agua tibia.",
            "¿Esto en la nota de la recepcionista es un tres, un ocho o un garabato?",
            "Hoy sopla brisa fresca; buen día para no tropezar con ninguna trampa.",
            "Un slime rosado olía a fresa y casi me convence de adoptarlo.",
            "Con lo que cuesta una hogaza ahora, mejor aprendo a conjurar tostadas.",
            "Un goblin me dijo «apúntalo en mi cuenta», como si tuviera cuenta en el gremio.",
            "Soñé que volaba sobre un dragón, pero tenía miedo a las alturas.",
            "La tinta de la recepcionista debe venir de un calamar con muy mal genio.",
            "¿Alguien más siente que las mañanas de primavera duran diez minutos?",
            "Me crucé con un slime tan redondo que parecía un cojín de posada.",
            "Si el pan sigue subiendo, los aventureros vamos a cobrar en migajas.",
            "Un dragón en mi sueño me dijo que dejara de roncar en la tienda.",
            "El tablón tiene más encargos de ratas que de dragones, qué decepción.",
            "Hoy desayuné pan y agua; el menú de siempre, pero con ganas.",
            "En la taberna sirvieron un guiso que se movía; pedí otro igual.",
            "Dicen que hay un ogro cerca del río que solo quiere que lo dejen en paz.",
            "Los lobos de la colina aúllan siempre a la misma hora, como si tuvieran turno.",
            "Alguien vendió un mapa del tesoro en la plaza; el tesoro era un balde.",
            "Una cueva nueva se abrió al norte; huele a humedad y a posibles monedas.",
            "Dicen que las mazmorras cambian de lugar cuando uno no mira.",
            "Un ogro me pidió indicaciones y yo, por las dudas, le dije que sí.",
            "El pueblo crece tan rápido que ayer me perdí en una calle que no existía.",
            "Están levantando otra casa junto a la plaza; el ruido no deja dormir.",
            "La tienda de pociones puso un cartel nuevo; el precio, mejor ni lo miro.",
            "Escuché un rumor: el Jefe esconde un cofre debajo de su escritorio.",
            "El Jefe hoy tiene cara de que hay que hacer papeleo.",
            "Dicen que el Jefe una vez derrotó a un ogro con una sola mirada.",
            "La recepcionista me sonrió hoy; no sé si es buena señal o mala.",
            "Sube de rango, dicen; yo apenas subo las escaleras sin cansarme.",
            "Me faltan dos misiones para el siguiente rango y cuatro para el siguiente sueño.",
            "Mi espada ya tiene nombre, pero todavía no se lo dije.",
            "Llevo semanas ahorrando para un escudo y siempre me alcanza para un pan.",
            "El herrero cobra caro, pero afila como si te debiera un favor.",
            "Anoche la luna estaba tan grande que parecía un queso.",
            "Con esta noche tan clara se ven hasta las luciérnagas del bosque.",
            "Hoy amaneció helado; hasta los slimes andan más lentos.",
            "Si llueve mañana, mejor me quedo a contar monedas en seco.",
            "Un goblin me vendió una poción de «fuerza»; era jugo de manzana.",
            "Los slimes del camino viejo ahora vienen en tres colores nuevos.",
            "Creo que un slime me siguió hasta la puerta; le dejé un pedazo de pan.",
            "Hay un goblin en el mercado que regatea mejor que cualquiera de nosotros.",
            "Los trasgos de la cueva tienen su propio idioma; nadie lo entiende, ni ellos.",
            "{nombre}, ¿viste el cartel nuevo de la entrada?",
            "{nombre}, ¿vos tampoco dormiste bien anoche?",
            "Che {nombre}, ¿sabes si abrieron la panadería nueva?",
            "{nombre}, ¿te enteraste de lo del ogro de la colina?",
            "¿Viste el agua del pozo, {nombre}? Hoy sale más fresca.",
            "Oí que {nombre} pasó anoche por la taberna y salió cantando.",
            "El camino al bosque quedó lleno de huellas raras; mejor no seguirlas.",
            "Mi mochila pesa más que mi conciencia, y eso que casi no llevo nada.",
            "Por fin arreglaron el techo del gremio; ahora gotea en otro lugar.",
            "Una vez comí un hongo del bosque y vi bailar a mi bota.",
            "Hoy no hay encargos fáciles; todos huelen a barro y a problemas.",
            "Dicen que hay un hechizo para no tener hambre, pero cuesta más que el pan.",
            "El campanario del pueblo suena diez minutos tarde, y nadie dice nada.",
            "Ayer encontré una moneda en la calle y la gasté antes de pensarlo.",
            "Me gustaría tener una casa con jardín; con un jardín de slimes, mejor.",
            "El carpintero dice que mi parcela ya tiene paredes; yo solo veo palos.",
            "Desde la ventana de mi casa se ve la plaza; el ruido, también.",
            "Dicen que van a abrir otra tienda de armas; ojalá bajen los precios.",
            "El tabernero ahora vende sopa de lobo; juro que es de pollo.",
            "Mi bolsa de monedas hace menos ruido que mi estómago.",
            "Llevo una semana sin ver un dragón; empiezo a extrañarlos.",
            "Hay una cueva al este donde el eco te contesta con otra voz.",
            "El mercado huele a pan recién hecho; es un peligro para mi presupuesto.",
            "Los lobos de ayer no mordían, solo querían compañía.",
            "Un mago ambulante me ofreció un hechizo de limpieza; mi capa lo agradece.",
            "El río amaneció tan claro que hasta los slimes se miraban en él.",
            "Dicen que alguien vio un ogro comprando verduras; nadie se animó a preguntar.",
            "Me pidieron que cuidara un cofre y todavía no sé de quién era.",
            "La mazmorra del sur tiene un cartel que dice «cerrado por inventario».",
            "Cada vez que paso por la tienda de pociones me dan ganas de gastar.",
            "Mi capa tiene tantos remiendos que ya no sé cuál es la original.",
            "Hoy toca llevar agua en la mochila; el sol está de mal humor.",
            "Los goblins tienen una banda de música; suenan mal, pero con convicción.",
            "Hay noches en que el gremio suena como un hormiguero; hoy está tranquilo.",
            "Me dijeron que el pan de la panadería nueva tiene forma de espada.",
            "Una cueva sin antorchas es solo un cuarto oscuro con mala fama.",
            "Si el Jefe pregunta, yo estuve todo el día en el salón.",
            "La recepcionista tiene un libro entero con nuestros nombres mal escritos.",
            "Hoy vi pasar a alguien de rango A y casi me olvido de respirar.",
            "Cada vez que subo de nivel siento que me crece un poco la espada.",
            "Mi sueño es llegar a rango S y no volver a lavar mi propio plato.",
            "El aire de la tarde huele a leña y a posibles aventuras.",
            "Los murciélagos de la cueva vuelan en fila, como si fueran guardias.",
            "Una vez perdí una bota en un pantano y todavía la extraño.",
            "Las estrellas de esta noche están tan nítidas que dan ganas de ponerles nombre.",
            "Los slimes se multiplican más rápido que los encargos que cobro.",
            "El carro del mercader trae telas, pan y noticias de tres pueblos.",
            "Un tipo vendía «agua de manantial»; el manantial era un balde.",
            "En el pueblo hay más casas que ayer, y menos lugar para mis botas.",
            "{nombre}, ¿cuántas monedas llevás hoy? Yo, ni para un pan.",
            "¿Te acordás, {nombre}, de aquel slime gigante? Hoy el recuerdo me dio hambre."
        };

        public static readonly string[] PositiveLines =
        {
            "¡Qué bien nos entendemos cuando salimos juntos de misión!",
            "Si te falta pan en la próxima salida, comparto el mío.",
            "Contigo en la vanguardia hasta un dragón parece más chico.",
            "Me alegra encontrarte en el salón; hoy el día pinta bien.",
            "Te guardé una poción extra por si el sendero se complica.",
            "Trabajar codo a codo contigo hace fácil cualquier encargo.",
            "Cuando volvamos de la mazmorra, te invito una jarra en la taberna.",
            "Tu capa nueva queda genial; parece de aventurero rango A.",
            "Si aparece un slime gigante, tú distráelo y yo le doy el golpe final.",
            "Qué suerte tener alguien de confianza en este gremio.",
            "La recepcionista debería anotarnos siempre en el mismo grupo.",
            "Contigo cerca hasta el pan duro de la posada sabe mejor.",
            "{nombre}, sos de lo mejor que le pasó a este gremio.",
            "Qué bueno que estés, {nombre}; el salón es otro con vos.",
            "Si vas a la taberna, {nombre}, guardame un lugar al lado tuyo.",
            "{nombre}, ¿te cuento un secreto? Me caés bien, aunque ronques en el campamento.",
            "Con vos de compañero hasta el ogro más grande me da risa.",
            "Te traje un pan de la panadería nueva; todavía está tibio.",
            "Me gusta cómo peleás, {nombre}; parece que bailás con la espada.",
            "Eh, {nombre}, ¿vamos a pasear después? Invito yo.",
            "Si algún día tengo casa, ya sabes que tu cuarto está listo.",
            "Me hacés reír más que cualquier trovador del pueblo.",
            "Hoy estoy de buen humor, y creo que es por tu culpa.",
            "Gracias por el vendaje de ayer, {nombre}; ya me siento nuev{o}.",
            "Qué lindo se siente tener a alguien que te cubra las espaldas.",
            "Si me quedo sin monedas, sé que vos me prestás hasta el pan.",
            "Tus botas están limpias hoy; eso sí que es un milagro, {nombre}.",
            "Cuando subas de rango yo voy a ser el primero en aplaudirte.",
            "Hay gente que cae bien de entrada, y vos sos de esas, {nombre}.",
            "Me quedé pensando en lo que dijiste ayer; tenías razón, {nombre}.",
            "Con vos, hasta una cueva oscura se siente como un lugar seguro.",
            "Siempre me alegra verte la cara, {nombre}; me contagiás las ganas.",
            "Me dio gusto verte en el tablón; seguro elegiste algo a mi medida.",
            "Si hay estrellas esta noche, ¿las miramos juntos desde la plaza?",
            "Che, {nombre}, tienes una sonrisa que espanta a los goblins.",
            "El Jefe habló bien de vos hoy; yo ya lo sabía.",
            "Me animo a cualquier misión si la hacemos juntos, {nombre}.",
            "Tu risa se escucha desde la cocina y alegra a todo el gremio.",
            "Cuando me ven con vos, hasta la recepcionista me sonríe más.",
            "Qué bueno cruzarte justo cuando necesitaba un amigo.",
            "Hacés que los lunes del gremio duelan menos, {nombre}.",
            "Si yo fuera un slime, te elegiría para dueño.",
            "Te guardé la mejor parte del botín; no se lo digas a nadie.",
            "Mi casa en construcción tendrá un banco para que te sientes, {nombre}.",
            "Cuando el pueblo termine de crecer, quiero tener un vecino como vos.",
            "Dicen que los buenos compañeros son raros; yo te encontré a vos.",
            "El agua de hoy sabe mejor, y creo que es porque la compartimos.",
            "Gracias por escucharme, {nombre}; hay días que lo necesito.",
            "Prometo no robarte el pan de la próxima misión, {nombre}.",
            "Aunque me ganes en todo, me da gusto verte avanzar de rango.",
            "Con vos en el grupo, hasta la cueva más fea es un paseo.",
            "Hoy me puse la capa buena por si te cruzaba, {nombre}.",
            "Cuando sonreís, el salón se siente más cálido.",
            "El Jefe dice que el gremio es una familia, y creo que es verdad.",
            "Me pareció verte de lejos y se me alegró el día.",
            "Brindo por vos en la taberna, {nombre}, con cerveza o con agua.",
            "Cuando te necesite, sé que vas a llegar a tiempo.",
            "Con vos aprendí que una derrota se aguanta mejor entre dos.",
            "Qué orgullos{o} me siento de ser tu compañer{o} de gremio.",
            "A tu lado hasta el ogro más gruñón se pone de buen humor.",
            "Guardé unos cobres para invitarte algo; elegí lo que quieras.",
            "Si algún día me nombran capitán, vos serás mi mano derecha, {nombre}.",
            "Una charla con vos vale más que una poción de vida.",
            "Me alegra que el pueblo tenga gente como vos, {nombre}.",
            "Dicen que el amor es un hechizo; vos sos más bien un buen amigo.",
            "Con tu ayuda, mi parcela va a quedar preciosa.",
            "Cada vez que te veo me dan ganas de hacer una misión larga.",
            "Qué lindo es tener a alguien con quien reírse de los goblins.",
            "Con vos, hasta lavar los platos de la taberna es divertido.",
            "Hoy encontré una flor en el camino y pensé en vos; no se lo cuentes a nadie.",
            "No cambies nunca, {nombre}; el gremio te necesita así.",
            "Tu forma de planear una misión me tranquiliza, {nombre}.",
            "Si pierdo la espada, que me quede al menos tu compañía.",
            "Con vos cerca, los lobos no me asustan tanto."
        };

        public static readonly string[] NegativeLines =
        {
            "¿Otra vez dejaste tus botas llenas de barro junto a la mesa?",
            "La próxima vez que veas un cofre, mira primero si no es un mímico.",
            "Me parece que ayer contaste mal tu parte del botín.",
            "Si sigues roncando así en el campamento, ni los trasgos se acercan.",
            "Claro, para ti siempre es culpa del slime y nunca de tu puntería.",
            "No me mires así: esa poción era mía y tenía mi nombre en el corcho.",
            "Cada vez que eliges el camino corto terminamos en un pantano.",
            "¿En serio llamas a eso una finta? Un goblin con sueño esquiva mejor.",
            "A ver si hoy dejas algo de pan para los que llegamos después.",
            "Discutir contigo cansa más que subir tres pisos de mazmorra.",
            "No necesito consejos de alguien que confundió un nabo con una gema.",
            "En la próxima misión, tú por tu lado y yo por el mío.",
            "{nombre}, otra vez te comiste mi pan; lo sé por las migas.",
            "Si vas a quejarte del ogro, {nombre}, primero deja de hacerle caras.",
            "Cada vez que me hablás de tu rango siento ganas de dormir.",
            "{nombre}, tu forma de afilar la espada me pone los pelos de punta.",
            "No te dije nada de tu capa, pero huele a establo.",
            "Ayer te llevaste mi taza de la taberna, {nombre}; la quiero de vuelta.",
            "¿Otra vez llegaste tarde? El encargo ya se enfrió, como mi paciencia.",
            "No me mires con esa cara, {nombre}; el goblin se escapó por tu culpa.",
            "Con vos no se puede hacer una misión sin discusión previa.",
            "Siempre eliges las misiones fáciles y dejás las feas para el resto.",
            "Me debés tres cobres desde la semana pasada, {nombre}; no se me olvidó.",
            "Dijiste que la cueva era segura, y casi me caigo en un pozo.",
            "Qué raro, {nombre}: hoy no te quejaste de nada. Falta poco.",
            "Si el pan está duro, seguro que lo tocaste vos primero.",
            "No te enojes, pero tu canto en la taberna asusta a los lobos.",
            "Cada vez que hablás de dragones, {nombre}, se me quitan las ganas de salir.",
            "Me tiraste el agua encima; no digas que fue casualidad.",
            "Siempre llegás cuando el botín ya está repartido, qué curioso.",
            "Tu plan de la última misión era peor que un slime con zapatos.",
            "Otra vez ocupaste mi cama; el salón es grande, pero mi paciencia no.",
            "Con ese humor que tienes, hasta el ogro se muda de cueva.",
            "No pienso prestarte mi escudo; la última vez lo devolviste abollado.",
            "El pueblo crece y mis ganas de verte a vos, no.",
            "Ni la recepcionista aguanta cuando te ponés a hablar de tus hazañas.",
            "{nombre}, la próxima vez que me pises una bota te anoto en el tablón.",
            "Dicen que sos valiente, pero huiste de un slime del tamaño de un gato.",
            "Mi parcela está en obras por tu culpa; tiraste los ladrillos al lado.",
            "No me hables de rangos; vos subiste porque el Jefe se confundió.",
            "Si te toca guardia nocturna, avisame; quiero dormir tranquil{o}.",
            "Qué le vamos a hacer, {nombre}; hay gente que nace para molestar.",
            "Dejaste la puerta abierta otra vez; los slimes entran como si fuera suyo.",
            "Tu historia del ogro ya la contaste cuatro veces, y cada una es más larga.",
            "No sé qué le ven a tus chistes; yo me río por educación.",
            "Cuando termino una misión con vos, necesito dos días de descanso.",
            "Hoy no tengo ganas de hablar con nadie, y menos con vos, {nombre}.",
            "Si me vas a pedir fiado otra vez, mejor ahorrate las palabras.",
            "El agua del pozo está turbia, y creo que sé quién metió las botas.",
            "Cada vez que me ayudás, termino trabajando el doble.",
            "Tu mapa estaba al revés, {nombre}; por eso nos perdimos.",
            "Qué casualidad que siempre desaparecés cuando hay que cargar el botín.",
            "Me caés bien, pero hoy preferiría que estuvieras lejos.",
            "El tabernero me dijo que rompiste otra silla; yo no digo nada.",
            "No pienso volver a salir con vos hasta que me pidas disculpas.",
            "Anoche roncaste tan fuerte que los lobos aullaron en respuesta.",
            "Siempre te quedás con la mejor cama del campamento, qué casualidad.",
            "Esas botas son mías; ya me di cuenta de que me las cambiaste.",
            "Si el Jefe me pregunta, voy a decir que la culpa fue tuya.",
            "Tu manera de contar el botín es muy creativa; yo cuento distinto.",
            "Me quitaste el último pan del cesto; eso no se hace, {nombre}.",
            "Dijiste que ibas a limpiar las armas y solo limpiaste las tuyas.",
            "No es por criticar, pero tu puntería es un tanto optimista.",
            "La mazmorra era más corta hasta que vos elegiste el camino.",
            "Si el slime ganó, fue porque estabas distraíd{o}, {nombre}.",
            "A veces pienso que el ogro tenía razón en no querer hablar con vos.",
            "Con tanto ruido que hacés, los goblins nos oyeron a tres calles.",
            "La recepcionista anotó tu nombre mal a propósito, y no la culpo.",
            "Todavía espero que me devuelvas mi cuerda de la cueva, {nombre}.",
            "Si seguís dejando tus cosas en mi parcela, cobro alquiler.",
            "Qué lástima que el pan no tenga memoria; el tuyo ya me debe disculpas.",
            "Hoy estoy de mal humor; no es por vos, pero algo tienes que ver.",
            "Cada vez que te veo con la espada, busco dónde esconderme.",
            "Mi casa lleva meses en obra y vos solo opinás desde la puerta.",
            "No me hagas hablar de lo que pasó en la última cueva, {nombre}.",
            "Si quieres buscar pelea, la taberna es grande y mi paciencia es chica.",
            "El ogro de la colina te manda saludos; dice que sos más pesad{o} que él."
        };

        public static readonly string[] MissionLines =
        {
            "Todavía me duelen los pies de «{mision}».",
            "Aún sueño con «{mision}»; no sé si fue buena o mala idea.",
            "Después de «{mision}», el pan me sabe a gloria.",
            "En «{mision}» me llevé más sustos que botín.",
            "La última, «{mision}», casi me cuesta una bota.",
            "Si me preguntan por «{mision}», digo que fue fácil, aunque no.",
            "Terminé «{mision}» y todavía me zumban los oídos.",
            "«{mision}» me dejó la capa hecha un desastre.",
            "Fue larga «{mision}», pero valió cada cobre.",
            "Después de «{mision}» prometí no volver a comer en el camino.",
            "En «{mision}» aprendí que los mapas mienten.",
            "Me acuerdo de «{mision}» y me dan ganas de dormir una semana.",
            "Pensé que «{mision}» sería rápida; me equivoqué por tres días.",
            "«{mision}» tuvo más barro que lo esperado.",
            "Nadie me dijo que «{mision}» incluía tantos bichos.",
            "Hice «{mision}» sin un solo rasguño; le debo un brindis a mi suerte.",
            "De «{mision}» me traje un recuerdo: una picadura enorme.",
            "Con «{mision}» subí un poquito más de rango, o eso creo.",
            "Todavía huelo a cueva desde «{mision}».",
            "«{mision}» fue más difícil de lo que decía el tablón.",
            "La recepcionista anotó «{mision}» con mi nombre mal escrito.",
            "Cobré poco por «{mision}», pero la experiencia no tiene precio.",
            "En «{mision}» vi un monstruo que ni el Jefe conocía.",
            "Después de «{mision}», necesito un baño y una siesta.",
            "Una cosa te digo de «{mision}»: nunca más sin antorchas.",
            "Con «{mision}» el pueblo respira más tranquilo, y yo también.",
            "Para «{mision}» me hubiera venido bien un compañero más.",
            "De «{mision}» volví con más dudas que monedas.",
            "Dicen que «{mision}» era para rango más alto; yo no me enteré.",
            "La poción que me sobró de «{mision}» sabe a calcetín.",
            "«{mision}» me dejó pensando en cambiar de oficio.",
            "En «{mision}» casi me caigo en un pozo; por suerte había un slime blando.",
            "Qué recuerdos me trae «{mision}»; algunos buenos, otros mojados.",
            "Gracias a «{mision}» pude ahorrar para mi casa.",
            "Lo mejor de «{mision}» fue el pan que me dieron al terminar.",
            "«{mision}» me enseñó a no fiarme de ningún cofre.",
            "Dormí dos días seguidos después de «{mision}».",
            "Cuando cuento «{mision}», todos se ríen; yo no tanto.",
            "En «{mision}» conocí a un goblin simpático; después me robó el queso.",
            "Mi espada todavía huele a «{mision}»."
        };

        public static readonly string[] StrollLines =
        {
            "Qué lindo está quedando el barrio.",
            "Hoy da gusto caminar por la plaza.",
            "Mira cuánto creció el pueblo.",
            "Esa casa nueva tiene muy buena pinta.",
            "Un paseo de estos arregla cualquier mal día.",
            "Huele a pan recién hecho por acá.",
            "El aire del pueblo siempre me despeja.",
            "Algún día voy a vivir en una calle como esta.",
            "Qué tranquilo está todo hoy.",
            "Hay más gente que ayer en la plaza.",
            "Voy a ver qué trajeron al mercado.",
            "Alguien arregló la fuente; ahora sí funciona.",
            "Siempre descubro un rincón nuevo en este pueblo.",
            "Ojalá hoy encuentre una moneda en el camino.",
            "La tienda nueva tiene un cartel precioso.",
            "Qué bien huele la taberna desde afuera.",
            "Un pasito más y me compro algo rico.",
            "Cada día este lugar se parece más a un hogar.",
            "Los vecinos nuevos parecen simpáticos.",
            "A ver si hoy algún tendero me hace precio.",
            "Me gusta ver cómo levantan las paredes.",
            "Un paseo, un pan y listo; esa es mi misión de hoy.",
            "Qué bien suena el pueblo a esta hora."
        };

        // Only by day and with no clouds over the town.
        public static readonly string[] SunnyStrollLines =
        {
            "Me encanta cómo brilla la plaza al mediodía.",
            "Con este solcito da ganas de no volver.",
        };

        public static readonly string[] BackLines =
        {
            "Qué ganas de un buen plato caliente.",
            "Por fin en casa; las botas ya no dan más.",
            "Qué lindo es volver al gremio.",
            "Necesito una jarra y una silla.",
            "Si alguien pregunta, todo salió perfecto.",
            "Casi no la cuento, pero acá estoy.",
            "Que alguien me traiga pan, por favor.",
            "Primero un baño, después el informe.",
            "El salón huele a hogar.",
            "Qué bien se siente pisar piso firme.",
            "Estoy tan cansad{o} que podría dormir parad{o}.",
            "Qué largo se hizo el camino de vuelta.",
            "Prometo no salir otra vez hasta mañana.",
            "Hay que contarle esto a alguien.",
            "Esta vez sí fue difícil.",
            "Qué bueno ver caras conocidas.",
            "El camino de regreso siempre es el más bonito.",
        };

        // Only for whoever comes back unhurt from a mission that went well.
        public static readonly string[] WonBackLines =
        {
            "¡Volví de una pieza!",
            "Misión cumplida, ahora a descansar.",
            "Otra misión menos en el tablón.",
            "A cobrar, que me lo gané.",
            "Me duele todo, pero valió la pena.",
            "Ya quiero ver cuánto me pagan.",
            "Un día más, un monstruo menos.",
            "Me merezco un postre.",
        };

        public static string Line(Random rng) => Line(ChatTone.Neutral, rng);

        public static string Line(ChatTone tone, Random rng, string speakerGenderSuffix = "o", string listener = null, string lastMission = null)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            string line = null;
            for (int i = 0; i < NameRetries; i++)
            {
                line = PickLine(tone, rng, lastMission);
                if (listener != null || !line.Contains("{nombre}")) break;
            }
            return Fill(line, speakerGenderSuffix, listener, lastMission);
        }

        public static string Stroll(Random rng, string suffix = "o", bool sunny = false) => PickWith(StrollLines, sunny ? SunnyStrollLines : null, rng, suffix);

        public static string Back(Random rng, string suffix = "o", bool won = false) => PickWith(BackLines, won ? WonBackLines : null, rng, suffix);

        static string PickWith(string[] lines, string[] more, Random rng, string suffix)
        {
            int i = rng.Next(lines.Length + (more?.Length ?? 0));
            return Fill(i < lines.Length ? lines[i] : more[i - lines.Length], suffix, null, null);
        }

        static string PickLine(ChatTone tone, Random rng, string lastMission)
        {
            var pool = lastMission != null && rng.NextDouble() < MissionLineChance ? MissionLines
                : tone == ChatTone.Positive ? PositiveLines
                : tone == ChatTone.Negative ? NegativeLines
                : Lines;
            return pool[rng.Next(pool.Length)];
        }

        static string Fill(string line, string suffix, string listener, string mission) =>
            Conversations.FillSlots(line, new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["o"] = suffix ?? "o", ["nombre"] = listener ?? "", ["mision"] = mission ?? "una misión",
            });
    }
}
