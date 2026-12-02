using UnityEngine;

public class HUDBackrooms : MonoBehaviour
{
    private BackroomsGame juego;
    private GUIStyle estiloTexto;
    private GUIStyle estiloTitulo;
    private Texture2D textoBlanco;

    public void Iniciar(BackroomsGame juegoJuego)
    {
        juego = juegoJuego;

        textoBlanco = UtilidadesBackrooms.TexturaSolida(Color.white);
    }

    private void PrepararEstilos()
    {
        estiloTexto = new GUIStyle(GUI.skin.label);
        estiloTexto.fontSize = 17;
        estiloTexto.normal.textColor = new Color(0.93f, 0.93f, 0.82f);

        estiloTitulo = new GUIStyle(GUI.skin.label);
        estiloTitulo.fontSize = 34;
        estiloTitulo.fontStyle = FontStyle.Bold;
        estiloTitulo.alignment = TextAnchor.MiddleCenter;
        estiloTitulo.normal.textColor = Color.white;

        textoBlanco = UtilidadesBackrooms.TexturaSolida(Color.white);
    }

    void OnGUI()
    {
        if (juego == null || juego.Jugador == null) return;

        if (estiloTexto == null) PrepararEstilos();
        float ancho = Screen.width;
        float alto = Screen.height;

        // Punto de mira.
        GUI.DrawTexture(new Rect(ancho * 0.5f - 1f, alto * 0.5f - 1f, 2f, 2f), textoBlanco);

        // Objetivo.
        string objetivo = CampanaBackrooms.Final ? "SALIDA: " + Mathf.CeilToInt(juego.DistanciaRestante) + " m" : juego.Objetivo;
        GUI.DrawTexture(new Rect(14f, 12f, 440f, 76f), UtilidadesBackrooms.TexturaSolida(new Color(.025f,.03f,.035f,.86f)));
        GUI.Label(new Rect(24f, 17f, 430f, 30f), "NIVEL " + CampanaBackrooms.Etiquetas[CampanaBackrooms.Indice] + "   |   " + CampanaBackrooms.Nombres[CampanaBackrooms.Indice], estiloTexto);
        GUI.Label(new Rect(24f, 48f, 420f, 30f), objetivo, estiloTexto);

        float bateriaMax = 100f;
        DibujarBarra(new Rect(24f, alto - 78f, 230f, 18f),
            juego.Jugador.Estamina / Mathf.Max(1f, juego.Jugador.estaminaMaxima),
            new Color(0.88f, 0.75f, 0.26f), "ESTAMINA");
        DibujarBarra(new Rect(24f, alto - 42f, 230f, 18f),
            juego.Jugador.Bateria / bateriaMax,
            new Color(0.35f, 0.85f, 0.82f), "BATERIA");

        GUI.Label(new Rect(ancho - 430f, alto - 38f, 410f, 26f),
            "WASD mover  |  Shift correr  |  F linterna  |  E usar", estiloTexto);

#if UNITY_EDITOR
        // Pista permanente para que se vea que cada nivel es distinto.
        GUIStyle pistaEditor = new GUIStyle(estiloTexto) { fontSize = 13 };
        pistaEditor.normal.textColor = new Color(1f, 0.93f, 0.55f);
        GUI.Label(new Rect(24f, 92f, 640f, 24f),
            "EDITOR: 1 Lobby   2 Poolrooms   3 Luces Fuera   4 Fun   5 Corredor", pistaEditor);
#endif

        if (!string.IsNullOrEmpty(juego.PromptActual) && !juego.JuegoTerminado)
        {
            Rect caja = new Rect(ancho * 0.5f - 170f, alto * 0.5f + 42f, 340f, 34f);
            GUI.DrawTexture(caja, UtilidadesBackrooms.TexturaSolida(new Color(0f, 0f, 0f, 0.55f)));
            GUIStyle prompt = new GUIStyle(estiloTexto) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(caja, juego.PromptActual, prompt);
        }

        if (Time.time < juego.FinMensaje && !juego.JuegoTerminado)
        {
            Rect caja = new Rect(ancho * 0.5f - 300f, 74f, 600f, 40f);
            GUI.DrawTexture(caja, UtilidadesBackrooms.TexturaSolida(new Color(0f, 0f, 0f, 0.6f)));
            GUIStyle mensaje = new GUIStyle(estiloTexto) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(caja, juego.MensajeActual, mensaje);
        }

        if (juego.JuegoTerminado)
        {
            GUI.DrawTexture(new Rect(0f, 0f, ancho, alto),
                UtilidadesBackrooms.TexturaSolida(new Color(0f, 0f, 0f, 0.82f)));

            string titulo = juego.Ganado ? (CampanaBackrooms.Final ? "HAS ESCAPADO" : "NIVEL SUPERADO") : "TE HA ENCONTRADO";
            Color colorTitulo = juego.Ganado ? new Color(0.4f, 1f, 0.55f) : new Color(1f, 0.25f, 0.2f);

            GUIStyle tituloEstilo = new GUIStyle(estiloTitulo);
            tituloEstilo.normal.textColor = colorTitulo;
            GUI.Label(new Rect(0f, alto * 0.5f - 80f, ancho, 60f), titulo, tituloEstilo);

            GUIStyle subtitulo = new GUIStyle(estiloTexto) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0f, alto * 0.5f - 10f, ancho, 34f),
                juego.Ganado
                    ? "Encontraste la salida."
                    : "No lograste escapar.", subtitulo);
            GUI.Label(new Rect(0f, alto * 0.5f + 32f, ancho, 34f),
                juego.Ganado && !CampanaBackrooms.Final ? "ENTER: siguiente nivel  |  R: repetir  |  M: menu" : "R: repetir nivel  |  M: menu", subtitulo);
            if (juego.Ganado && !CampanaBackrooms.Final && GUI.Button(new Rect(ancho*.5f-110f,alto*.5f+80f,220f,42f), "SIGUIENTE NIVEL")) juego.SiguienteNivel();
        }

        // Entrada cinematografica: fundido desde negro y nombre del nivel.
        if (!juego.JuegoTerminado)
        {
            float t = Time.timeSinceLevelLoad;

            float negro = Mathf.Clamp01(1f - t / 1.35f);
            if (negro > 0.001f)
            {
                Color colorPrevio = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, negro);
                GUI.DrawTexture(new Rect(0f, 0f, ancho, alto), textoBlanco);
                GUI.color = colorPrevio;
            }

            float aparece = Mathf.Clamp01((t - 0.1f) / 0.5f);
            float seVa = Mathf.Clamp01(1f - (t - 1.15f) / 0.75f);
            float alfa = Mathf.Min(aparece, seVa);

            if (alfa > 0.001f)
            {
                GUIStyle intro = new GUIStyle(estiloTitulo) { fontSize = 48 };
                intro.normal.textColor = new Color(1f, 0.92f, 0.7f, alfa);
                GUI.Label(new Rect(0f, alto * 0.36f, ancho, 72f),
                    CampanaBackrooms.Nombres[CampanaBackrooms.Indice], intro);

                GUIStyle sub = new GUIStyle(estiloTexto) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
                sub.normal.textColor = new Color(0.86f, 0.8f, 0.64f, alfa * 0.9f);
                GUI.Label(new Rect(0f, alto * 0.36f + 64f, ancho, 30f),
                    "NIVEL " + CampanaBackrooms.Etiquetas[CampanaBackrooms.Indice], sub);
            }
        }
    }

    private void DibujarBarra(Rect rect, float proporcion, Color color, string etiqueta)
    {
        proporcion = Mathf.Clamp01(proporcion);
        GUI.DrawTexture(rect, UtilidadesBackrooms.TexturaSolida(new Color(0.08f, 0.08f, 0.07f, 0.85f)));
        GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 2f, (rect.width - 4f) * proporcion, rect.height - 4f),
            UtilidadesBackrooms.TexturaSolida(color));

        GUIStyle etiquetaEstilo = new GUIStyle(estiloTexto) { fontSize = 12 };
        GUI.Label(new Rect(rect.x, rect.y - 18f, rect.width, 18f), etiqueta, etiquetaEstilo);
    }
}
