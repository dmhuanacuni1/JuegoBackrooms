using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

/// <summary>
/// Genera el nivel como piezas modulares encajadas en una cuadricula:
/// suelo, techo, paredes, esquinas, intersecciones y salas amplias surgen
/// de abrir o cerrar los lados de cada celda. Tambien coloca luces, objetos,
/// la puerta y expone busqueda de rutas para la entidad.
/// </summary>
public class GeneradorNivel : MonoBehaviour
{
    [System.Serializable]
    public class Celda
    {
        public Vector2Int coord;
        public bool[] abierta = new bool[4];
        public Vector3 Centro => new Vector3(coord.x * Tamano, 0f, coord.y * Tamano);
    }

    public const float Tamano = 6f;

    private static readonly Vector2Int[] Direcciones =
    {
        Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left
    };

    private static readonly Vector3[] Direcciones3 =
    {
        Vector3.forward, Vector3.right, Vector3.back, Vector3.left
    };

    [System.NonSerialized] public Dictionary<Vector2Int, Celda> Celdas = new Dictionary<Vector2Int, Celda>();
    [SerializeField] private List<Celda> celdasSerializadas = new List<Celda>();
    public Vector2Int Inicio = Vector2Int.zero;
    public Vector2Int Salida;
    public Vector3 PuntoSalida;
    public Quaternion RotacionSalida = Quaternion.identity;

    public List<Vector3> PuntosCinta = new List<Vector3>();
    public List<Vector3> PuntosFusible = new List<Vector3>();
    public List<Vector3> PuntosPatrulla = new List<Vector3>();

    private BackroomsGame juego;
    private Transform raiz;

    public void Generar(BackroomsGame juegoJuego)
    {
        juego = juegoJuego;
        Random.InitState(juego.semilla == 0 ? Random.Range(1, 999999) : juego.semilla);

        ConstruirMapa();
        CalcularObjetivos();
        ConstruirGeometria();
        ColocarLuces();
        ColocarPuerta();
        if (Application.isPlaying) Decorar();
    }

    /// <summary>
    /// Recupera el diccionario de celdas despues de recargar la escena guardada.
    /// El editor serializa la lista; el diccionario se reconstruye aqui.
    /// </summary>
    public void ReconstruirDesdeSerializacion()
    {
        Celdas.Clear();
        foreach (Celda celda in celdasSerializadas)
        {
            if (celda != null) Celdas[celda.coord] = celda;
        }

        if (Celdas.Count == 0) return;
        if (!Celdas.ContainsKey(Inicio))
        {
            foreach (Celda celda in Celdas.Values)
            {
                Inicio = celda.coord;
                break;
            }
        }
    }

    private void ConstruirMapa()
    {
        Celdas.Clear();
        if (CampanaBackrooms.Final && Application.isPlaying) {
            for(int z=0;z<90;z++) { var c=new Celda { coord=new Vector2Int(0,z) }; c.abierta[0]=z<89; c.abierta[2]=z>0; Celdas[c.coord]=c; }
            celdasSerializadas = new List<Celda>(Celdas.Values); return;
        }
        Celdas[Inicio] = new Celda { coord = Inicio };
        List<Vector2Int> lista = new List<Vector2Int> { Inicio };

        for (int i = 0; i < juego.pasosGeneracion; i++)
        {
            Vector2Int actual = lista[Random.Range(0, lista.Count)];
            int direccion = Random.Range(0, 4);
            Vector2Int vecino = actual + Direcciones[direccion];

            if (Mathf.Abs(vecino.x) > juego.radioMapa || Mathf.Abs(vecino.y) > juego.radioMapa)
                continue;

            Celdas[actual].abierta[direccion] = true;

            if (!Celdas.ContainsKey(vecino))
            {
                Celdas[vecino] = new Celda { coord = vecino };
                lista.Add(vecino);
            }

            Celdas[vecino].abierta[(direccion + 2) % 4] = true;
        }

        // Unos cuantos atajos para que no sea un laberinto puramente lineal.
        List<Vector2Int> copia = new List<Vector2Int>(Celdas.Keys);
        foreach (Vector2Int celda in copia)
        {
            for (int direccion = 0; direccion < 2; direccion++)
            {
                Vector2Int vecino = celda + Direcciones[direccion];
                if (Celdas.ContainsKey(vecino) && !Celdas[celda].abierta[direccion] && Random.value < 0.14f)
                {
                    Celdas[celda].abierta[direccion] = true;
                    Celdas[vecino].abierta[(direccion + 2) % 4] = true;
                }
            }
        }

        celdasSerializadas.Clear();
        foreach (Celda celda in Celdas.Values)
            celdasSerializadas.Add(celda);
    }

    private Dictionary<Vector2Int, int> DistanciasDesdeInicio()
    {
        Dictionary<Vector2Int, int> distancias = new Dictionary<Vector2Int, int>();
        Queue<Vector2Int> cola = new Queue<Vector2Int>();
        distancias[Inicio] = 0;
        cola.Enqueue(Inicio);

        while (cola.Count > 0)
        {
            Vector2Int celda = cola.Dequeue();
            for (int direccion = 0; direccion < 4; direccion++)
            {
                if (!Celdas[celda].abierta[direccion]) continue;
                Vector2Int vecino = celda + Direcciones[direccion];
                if (Celdas.ContainsKey(vecino) && !distancias.ContainsKey(vecino))
                {
                    distancias[vecino] = distancias[celda] + 1;
                    cola.Enqueue(vecino);
                }
            }
        }
        return distancias;
    }

    private void CalcularObjetivos()
    {
        Dictionary<Vector2Int, int> distancias = DistanciasDesdeInicio();

        Salida = Inicio;
        int mejorDistancia = -1;
        foreach (KeyValuePair<Vector2Int, int> par in distancias)
        {
            if (par.Value > mejorDistancia)
            {
                mejorDistancia = par.Value;
                Salida = par.Key;
            }
        }

        List<Vector2Int> candidatos = new List<Vector2Int>();
        foreach (KeyValuePair<Vector2Int, int> par in distancias)
        {
            if (par.Value >= 3 && par.Key != Salida)
                candidatos.Add(par.Key);
        }

        if (candidatos.Count == 0) candidatos.Add(Inicio);

        for (int i = candidatos.Count - 1; i > 0; i--)
        {
            int otro = Random.Range(0, i + 1);
            Vector2Int temporal = candidatos[i];
            candidatos[i] = candidatos[otro];
            candidatos[otro] = temporal;
        }

        PuntosCinta.Clear();
        PuntosFusible.Clear();
        int total = juego.cintasNecesarias + juego.fusiblesNecesarios;

        for (int i = 0; i < total; i++)
        {
            Vector2Int celda = candidatos[i % candidatos.Count];
            Vector3 punto = Celdas[celda].Centro + new Vector3(
                Random.Range(-1.6f, 1.6f), 0f, Random.Range(-1.6f, 1.6f));

            if (i < juego.cintasNecesarias)
                PuntosCinta.Add(punto);
            else
                PuntosFusible.Add(punto);
        }

        PuntosPatrulla.Clear();
        foreach (Celda celda in Celdas.Values)
            PuntosPatrulla.Add(celda.Centro);
    }

    private void ConstruirGeometria()
    {
        raiz = new GameObject("NivelGenerado").transform;
        HashSet<string> bordesYaCreados = new HashSet<string>();

        foreach (Celda celda in Celdas.Values)
        {
            Vector3 centro = celda.Centro;

            CrearBloque("Suelo", new Vector3(centro.x, -0.15f, centro.z),
                new Vector3(Tamano, 0.3f, Tamano), CampanaBackrooms.Superficie("suelo", UtilidadesBackrooms.MatAlfombra));

            CrearBloque("Techo", new Vector3(centro.x, 3.15f, centro.z),
                new Vector3(Tamano, 0.3f, Tamano), CampanaBackrooms.Superficie("techo", UtilidadesBackrooms.MatTecho));

            for (int direccion = 0; direccion < 4; direccion++)
            {
                if (celda.abierta[direccion]) continue;

                Vector2Int vecino = celda.coord + Direcciones[direccion];
                string clave = ClaveBorde(celda.coord, vecino);
                if (!bordesYaCreados.Add(clave)) continue;

                Vector3 medio = (centro + new Vector3(vecino.x * Tamano, 0f, vecino.y * Tamano)) * 0.5f;
                bool esNorteSur = direccion == 0 || direccion == 2;

                Vector3 escalaPared = esNorteSur
                    ? new Vector3(Tamano, 3.2f, 0.22f)
                    : new Vector3(0.22f, 3.2f, Tamano);

                CrearBloque("Pared", new Vector3(medio.x, 1.5f, medio.z), escalaPared,
                    CampanaBackrooms.Superficie("pared", UtilidadesBackrooms.MatPared));

                Vector3 escalaZocalo = esNorteSur
                    ? new Vector3(Tamano, 0.34f, 0.26f)
                    : new Vector3(0.26f, 0.34f, Tamano);

                CrearBloque("Zocalo", new Vector3(medio.x, 0.17f, medio.z), escalaZocalo,
                    UtilidadesBackrooms.MatZocalo);
            }
        }

        AplicarEstructuraPorNivel();
    }

    /// <summary>
    /// Da una forma propia a cada nivel sin alterar la rejilla ni anadir
    /// enemigos: cambia los bloques que se construyen sobre la cuadricula.
    /// El Lobby se deja como esta porque es la base que ya funciona.
    /// </summary>
    private void AplicarEstructuraPorNivel()
    {
        switch (CampanaBackrooms.Indice)
        {
            case 1: EstructuraPiscinas(); break;
            case 2: EstructuraLucesFuera(); break;
            case 3: EstructuraFun(); break;
            case 4: EstructuraCorredor(); break;
        }
    }

    private bool EsInicioOSalida(Celda celda)
    {
        return celda.coord == Inicio || celda.coord == Salida;
    }

    private static Material MatEstructura(string nombre, Color color, bool emisivo = false)
    {
        return UtilidadesBackrooms.CrearMaterial(nombre, color, null, emisivo);
    }

    /// <summary>Piscinas: aguas delimitadas, pasarelas secas, columnas y vigas.</summary>
    private void EstructuraPiscinas()
    {
        Material agua = MatEstructura("AguaPiscina", new Color(.18f, .62f, .72f));
        Material borde = MatEstructura("BordePiscina", new Color(.88f, .95f, .97f));
        Material linea = MatEstructura("LineaAgua", new Color(.35f, .85f, 1f), true);
        Material columna = MatEstructura("ColumnaPiscina", new Color(.78f, .86f, .9f));
        Material pasarela = MatEstructura("PasarelaPiscina", new Color(.62f, .72f, .76f));

        foreach (Celda celda in Celdas.Values)
        {
            if (EsInicioOSalida(celda)) continue;
            Vector3 v = celda.Centro;
            bool piscina = (celda.coord.x * 3 + celda.coord.y * 5) % 4 != 0;

            if (piscina)
            {
                CrearBloque("Agua", v + Vector3.up * .035f, new Vector3(5.9f, .05f, 5.9f), agua, false);

                for (int i = 0; i < 4; i++)
                {
                    if (celda.abierta[i]) continue;
                    Vector3 medio = v + Direcciones3[i] * 2.85f;
                    bool ns = i == 0 || i == 2;

                    CrearBloque("BordePiscina", medio + Vector3.up * .12f,
                        ns ? new Vector3(5.7f, .24f, .3f) : new Vector3(.3f, .24f, 5.7f), borde, false);
                    CrearBloque("LineaAgua", medio + Vector3.up * .3f,
                        ns ? new Vector3(5.5f, .07f, .06f) : new Vector3(.06f, .07f, 5.5f), linea, false);
                }

                if ((celda.coord.x + celda.coord.y) % 5 == 0)
                {
                    float x = celda.coord.x % 2 == 0 ? -2.3f : 2.3f;
                    float z = celda.coord.y % 2 == 0 ? -2.3f : 2.3f;
                    CrearBloque("ColumnaPiscina", v + new Vector3(x, 1.5f, z),
                        new Vector3(.5f, 3f, .5f), columna);
                }
            }
            else
            {
                CrearBloque("Pasarela", v + Vector3.up * .04f,
                    new Vector3(5.7f, .08f, 5.7f), pasarela, false);
            }

            CrearBloque("VigaPiscina", v + Vector3.up * 2.9f,
                new Vector3(5.8f, .12f, .22f), borde, false);
        }
    }

    /// <summary>Luces Fuera: marcos de puerta, placas de techo y rejillas.</summary>
    private void EstructuraLucesFuera()
    {
        Material metal = MatEstructura("EstructuraOscura", new Color(.09f, .1f, .12f));
        Material rejilla = MatEstructura("RejillaOscura", new Color(.14f, .15f, .17f));
        Material baliza = MatEstructura("BalizaOscura", new Color(.35f, .45f, .6f), true);
        HashSet<string> marcos = new HashSet<string>();

        foreach (Celda celda in Celdas.Values)
        {
            Vector3 v = celda.Centro;

            for (int i = 0; i < 4; i++)
            {
                if (!celda.abierta[i]) continue;
                Vector2Int vecino = celda.coord + Direcciones[i];
                if (!Celdas.ContainsKey(vecino)) continue;
                if (!marcos.Add(ClaveBorde(celda.coord, vecino))) continue;

                Vector3 medio = v + Direcciones3[i] * (Tamano * .5f);
                bool ns = i == 0 || i == 2;

                for (int lado = -1; lado <= 1; lado += 2)
                {
                    Vector3 poste = medio + (ns ? Vector3.right : Vector3.forward) * (2.7f * lado);
                    CrearBloque("MarcoOscuro", poste + Vector3.up * 1.5f,
                        new Vector3(.18f, 3f, .18f), metal, false);
                }
                CrearBloque("DintelOscuro", medio + Vector3.up * 2.9f,
                    ns ? new Vector3(5.6f, .22f, .24f) : new Vector3(.24f, .22f, 5.6f), metal, false);
                CrearBloque("UmbralOscuro", medio + Vector3.up * .03f,
                    ns ? new Vector3(5.4f, .04f, .08f) : new Vector3(.08f, .04f, 5.4f), baliza, false);
            }

            if ((celda.coord.x + celda.coord.y) % 3 == 0)
                CrearBloque("PlacaTecho", v + Vector3.up * 2.45f,
                    new Vector3(3.4f, .14f, 3.4f), metal, false);

            for (int j = -1; j <= 1; j++)
                CrearBloque("RejillaSuelo", v + new Vector3(0f, .02f, j * 1.7f),
                    new Vector3(5.6f, .04f, .09f), rejilla, false);
        }
    }

    /// <summary>Fun: tarimas de colores, arcos, columnas y guirnaldas.</summary>
    private void EstructuraFun()
    {
        Material rosa = MatEstructura("FunRosa", new Color(.95f, .53f, .72f));
        Material amarillo = MatEstructura("FunAmarillo", new Color(1f, .86f, .5f), true);
        Material cian = MatEstructura("FunCian", new Color(.45f, .85f, .92f));
        Material[] colores = { rosa, amarillo, cian };
        HashSet<string> arcos = new HashSet<string>();

        foreach (Celda celda in Celdas.Values)
        {
            if (EsInicioOSalida(celda)) continue;
            Vector3 v = celda.Centro;
            int tono = Mathf.Abs(celda.coord.x * 2 + celda.coord.y * 3) % colores.Length;

            CrearBloque("TarimaFiesta", v + Vector3.up * .045f,
                new Vector3(5.7f, .09f, 5.7f), colores[tono], false);

            for (int i = 0; i < 4; i++)
            {
                if (!celda.abierta[i]) continue;
                Vector2Int vecino = celda.coord + Direcciones[i];
                if (!Celdas.ContainsKey(vecino)) continue;
                if (!arcos.Add(ClaveBorde(celda.coord, vecino))) continue;

                Vector3 medio = v + Direcciones3[i] * (Tamano * .5f);
                bool ns = i == 0 || i == 2;

                for (int lado = -1; lado <= 1; lado += 2)
                {
                    Vector3 poste = medio + (ns ? Vector3.right : Vector3.forward) * (2.7f * lado);
                    CrearBloque("ArcoFiesta", poste + Vector3.up * 1.5f,
                        new Vector3(.2f, 3f, .2f), colores[(tono + 1) % colores.Length], false);
                }
                CrearBloque("CintaArco", medio + Vector3.up * 2.85f,
                    ns ? new Vector3(5.6f, .18f, .26f) : new Vector3(.26f, .18f, 5.6f), amarillo, false);
            }

            if ((celda.coord.x + celda.coord.y) % 4 == 0)
            {
                float x = celda.coord.x % 2 == 0 ? -2.35f : 2.35f;
                float z = celda.coord.y % 2 == 0 ? -2.35f : 2.35f;
                CrearBloque("ColumnaFiesta", v + new Vector3(x, 1.5f, z),
                    new Vector3(.42f, 3f, .42f), colores[(tono + 2) % colores.Length]);
            }

            CrearBloque("Guirnalda", v + Vector3.up * 2.72f,
                (celda.coord.x + celda.coord.y) % 2 == 0
                    ? new Vector3(5.6f, .1f, .12f)
                    : new Vector3(.12f, .1f, 5.6f), amarillo, false);
        }
    }

    /// <summary>Corredor final: costillas, tuberias y franjas de alerta.</summary>
    private void EstructuraCorredor()
    {
        Material acero = MatEstructura("CorredorAcero", new Color(.24f, .26f, .28f));
        Material tubo = MatEstructura("CorredorTubo", new Color(.3f, .32f, .34f));
        Material alerta = MatEstructura("CorredorAlerta", new Color(1f, .23f, .28f), true);

        foreach (Celda celda in Celdas.Values)
        {
            Vector3 v = celda.Centro;

            if (celda.coord.y % 3 == 0)
            {
                for (int lado = -1; lado <= 1; lado += 2)
                    CrearBloque("CostillaCorredor", v + new Vector3(2.75f * lado, 1.5f, 0f),
                        new Vector3(.32f, 3.2f, .34f), acero);

                CrearBloque("VigaCorredor", v + Vector3.up * 3f,
                    new Vector3(6f, .3f, .34f), acero, false);
            }

            for (int lado = -1; lado <= 1; lado += 2)
                CrearBloque("TuboCorredor", v + new Vector3(1.8f * lado, 2.85f, 0f),
                    new Vector3(.16f, .16f, 6f), tubo, false);

            CrearBloque("RejillaCorredor", v + Vector3.up * .02f,
                new Vector3(5.6f, .04f, .1f), acero, false);

            if (celda.coord.y % 6 == 0)
                CrearBloque("FranjaAlerta", v + Vector3.up * .03f,
                    new Vector3(5.8f, .05f, .28f), alerta, false);
        }
    }

    private void Decorar()
    {
        int nivel = CampanaBackrooms.Indice;
        if (nivel == 1 || nivel == 3 || nivel == 4) {
            Material fiesta=UtilidadesBackrooms.CrearMaterial("Mesa fiesta",new Color(.8f,.24f,.45f));
            Material hospital=UtilidadesBackrooms.CrearMaterial("Camilla",new Color(.8f,.84f,.86f));
            foreach(var c in Celdas.Values) {
                if(c.coord==Inicio || c.coord==Salida) continue;
                Vector3 v=c.Centro;
                if(nivel==3 && Random.value<.4f) { CrearBloque("Mesa de fiesta",v+new Vector3(1.8f,.65f,1.8f),new Vector3(1.1f,1.3f,1.1f),fiesta); for(int j=0;j<3;j++){ var globo=GameObject.CreatePrimitive(PrimitiveType.Sphere); globo.transform.SetParent(raiz); globo.transform.position=v+new Vector3(1.5f+j*.35f,2.4f,1.8f); globo.transform.localScale=new Vector3(.3f,.45f,.3f); globo.GetComponent<Renderer>().sharedMaterial=fiesta; globo.GetComponent<Collider>().enabled=false; } }
                if(nivel==4 && c.coord.y%3==0) { float x=c.coord.y%2==0 ? -1.65f:1.65f; CrearBloque("Camilla hospital",v+new Vector3(x,.5f,0),new Vector3(2.3f,1f,1.8f),hospital); }
            }
            return;
        }
        Material metal = UtilidadesBackrooms.CrearMaterial("DetalleMetal", new Color(.23f,.25f,.26f));
        Material alerta = UtilidadesBackrooms.CrearMaterial("DetalleAlerta"+nivel, CampanaBackrooms.Luz[nivel], null, true);
        foreach (Celda celda in Celdas.Values)
        {
            if (celda.coord == Inicio || celda.coord == Salida) continue;
            for (int i=0;i<4;i++)
            {
                if (celda.abierta[i] || Random.value > .42f) continue;
                Vector3 d = Direcciones3[i];
                Vector3 pos = celda.Centro + d * 2.75f;
                bool ns = i == 0 || i == 2;
                // Detalles pegados a paredes, sin bloquear los caminos ni los objetos.
                if (nivel == 1 || nivel == 3)
                {
                    for (int j=0;j<3;j++)
                        CrearBloque(nivel == 1 ? "Estante industrial" : "Panel de oficina", pos + Vector3.up*(.45f+j*.75f), ns ? new Vector3(2.1f,.12f,.35f) : new Vector3(.35f,.12f,2.1f), metal);
                }
                else if (nivel == 2 || nivel == 4)
                {
                    CrearBloque("Conducto superior", pos+Vector3.up*2.45f, ns ? new Vector3(5.6f,.30f,.35f) : new Vector3(.35f,.30f,5.6f), metal);
                    CrearBloque("Indicador de emergencia", pos+Vector3.up*1.9f, ns ? new Vector3(.4f,.18f,.18f) : new Vector3(.18f,.18f,.4f), alerta);
                }
                else CrearBloque("Moldura", pos+Vector3.up*1.15f, ns ? new Vector3(5.5f,.08f,.10f) : new Vector3(.10f,.08f,5.5f), metal);
            }
        }
    }

    private void CrearBloque(string nombre, Vector3 posicion, Vector3 escala, Material material, bool conCollider = true)
    {
        GameObject bloque = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bloque.name = nombre;
        bloque.transform.SetParent(raiz);
        bloque.transform.position = posicion;
        bloque.transform.localScale = escala;
        bloque.GetComponent<Renderer>().sharedMaterial = material;
        if (!conCollider) bloque.GetComponent<Collider>().enabled = false;
        bloque.isStatic = true;
    }

    private static string ClaveBorde(Vector2Int a, Vector2Int b)
    {
        if (a.x < b.x || (a.x == b.x && a.y <= b.y))
            return a.x + ":" + a.y + "-" + b.x + ":" + b.y;
        return b.x + ":" + b.y + "-" + a.x + ":" + a.y;
    }

    private void ColocarLuces()
    {
        if (Application.isPlaying && CampanaBackrooms.Indice == 2) return;
        foreach (Celda celda in Celdas.Values)
        {
            if (!CampanaBackrooms.Final && celda.coord != Inicio && Random.value > 0.55f - CampanaBackrooms.Indice * .045f) continue;

            Vector3 posicion = celda.Centro + Vector3.up * 2.82f;

            GameObject soporte = new GameObject("Fluorescente");
            soporte.transform.SetParent(raiz);
            soporte.transform.position = posicion;

            Light luz = soporte.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.lightUnit = LightUnit.Candela;
            luz.color = CampanaBackrooms.Luz[CampanaBackrooms.Indice];
            luz.intensity = Random.Range(7f, 11f);
            luz.range = Random.Range(7f, 10f);
            luz.shadows = celda.coord == Inicio ? LightShadows.Soft : LightShadows.None;

            if (Random.value < 0.5f)
            {
                LuzParpadeante parpadeo = soporte.AddComponent<LuzParpadeante>();
                parpadeo.probabilidadParpadeo = Random.Range(0.12f, 0.3f);
            }

            GameObject tubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tubo.name = "Tubo";
            tubo.transform.SetParent(raiz);
            tubo.transform.position = posicion - Vector3.up * 0.04f;
            tubo.transform.localScale = new Vector3(1.1f, 0.06f, 0.24f);
            tubo.GetComponent<Renderer>().sharedMaterial = UtilidadesBackrooms.CrearMaterial("Luz nivel"+CampanaBackrooms.Indice, CampanaBackrooms.Luz[CampanaBackrooms.Indice], null, true);
        }
    }

    private void ColocarPuerta()
    {
        Celda celda = Celdas[Salida];
        int direccionSalida = 0;
        for (int i = 0; i < 4; i++)
        {
            if (!celda.abierta[i])
            {
                direccionSalida = i;
                break;
            }
        }

        Vector3 direccion = Direcciones3[direccionSalida];
        PuntoSalida = celda.Centro + direccion * (Tamano * 0.42f) + Vector3.up * 1.2f;
        RotacionSalida = Quaternion.LookRotation(-direccion);

        GameObject puerta = GameObject.CreatePrimitive(PrimitiveType.Cube);
        puerta.name = "PuertaSalida";
        puerta.transform.SetParent(raiz);
        puerta.transform.position = PuntoSalida;
        puerta.transform.rotation = RotacionSalida;
        puerta.transform.localScale = new Vector3(1.7f, 2.4f, 0.28f);
        puerta.GetComponent<Renderer>().sharedMaterial = UtilidadesBackrooms.MatPuerta;
        puerta.AddComponent<PuertaSalida>();

        GameObject letrero = GameObject.CreatePrimitive(PrimitiveType.Cube);
        letrero.name = "LetreroSalida";
        letrero.transform.SetParent(raiz);
        letrero.transform.position = PuntoSalida + Vector3.up * 1.35f;
        letrero.transform.rotation = RotacionSalida;
        letrero.transform.localScale = new Vector3(1.85f, 0.14f, 0.32f);
        Material verde = UtilidadesBackrooms.CrearMaterial(
            "SalidaVerde", new Color(0.15f, 1f, 0.45f), null, true);
        letrero.GetComponent<Renderer>().sharedMaterial = verde;
    }

    public Vector2Int CeldaMasCercana(Vector3 posicion)
    {
        Vector2Int aproximada = new Vector2Int(
            Mathf.RoundToInt(posicion.x / Tamano),
            Mathf.RoundToInt(posicion.z / Tamano));

        if (Celdas.ContainsKey(aproximada)) return aproximada;

        Vector2Int mejor = Inicio;
        float mejorDistancia = float.MaxValue;
        foreach (Vector2Int celda in Celdas.Keys)
        {
            float distancia = (celda - aproximada).sqrMagnitude;
            if (distancia < mejorDistancia)
            {
                mejorDistancia = distancia;
                mejor = celda;
            }
        }
        return mejor;
    }

    /// <summary>Busqueda por amplitud sobre las celdas conectadas (equivalente a un NavMesh de cuadricula).</summary>
    public List<Vector3> Ruta(Vector2Int desde, Vector2Int hasta)
    {
        List<Vector3> resultado = new List<Vector3>();

        if (!Celdas.ContainsKey(desde)) desde = Inicio;
        if (!Celdas.ContainsKey(hasta)) hasta = desde;

        if (desde == hasta)
        {
            resultado.Add(Celdas[desde].Centro);
            return resultado;
        }

        Dictionary<Vector2Int, Vector2Int> anterior = new Dictionary<Vector2Int, Vector2Int>();
        Queue<Vector2Int> cola = new Queue<Vector2Int>();
        anterior[desde] = desde;
        cola.Enqueue(desde);
        bool encontrado = false;

        while (cola.Count > 0 && !encontrado)
        {
            Vector2Int celda = cola.Dequeue();
            for (int direccion = 0; direccion < 4; direccion++)
            {
                if (!Celdas[celda].abierta[direccion]) continue;
                Vector2Int vecino = celda + Direcciones[direccion];

                if (Celdas.ContainsKey(vecino) && !anterior.ContainsKey(vecino))
                {
                    anterior[vecino] = celda;
                    if (vecino == hasta)
                    {
                        encontrado = true;
                        break;
                    }
                    cola.Enqueue(vecino);
                }
            }
        }

        if (!encontrado)
        {
            resultado.Add(Celdas[desde].Centro);
            return resultado;
        }

        List<Vector2Int> camino = new List<Vector2Int>();
        Vector2Int actual = hasta;
        while (actual != desde)
        {
            camino.Add(actual);
            actual = anterior[actual];
        }
        camino.Reverse();

        foreach (Vector2Int celda in camino)
            resultado.Add(Celdas[celda].Centro);

        return resultado;
    }
}
