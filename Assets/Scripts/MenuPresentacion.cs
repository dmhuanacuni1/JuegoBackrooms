using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Decora el menu principal en tiempo de ejecucion: crea un pasillo de
/// Backrooms detras de la interfaz, ilumina la escena, coloca un titulo
/// llamativo y deja los botones con aspecto de tarjeta. No modifica la
/// logica de los botones ni los niveles.
/// </summary>
public static class MenuPresentacion
{
    private static Sprite spriteTarjeta;
    private static Sprite spriteGlow;
    private static Sprite spriteVineta;
    private static Sprite spritePolvo;

    public static void Construir(TMP_Text textoInfo)
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return;
        if (canvas.GetComponent<MenuPresentacionAnim>() != null) return;

        PrepararCamara();
        ConstruirPasillo();
        ConfigurarPostProceso();

        MenuPresentacionAnim anim = canvas.gameObject.AddComponent<MenuPresentacionAnim>();
        MejorarInterfaz(canvas, textoInfo, anim);
    }

    // ------------------------------------------------------------------
    // Camara, niebla y luz
    // ------------------------------------------------------------------
    private static void PrepararCamara()
    {
        Camera cam = Camera.main;
        if (cam == null) cam = Object.FindAnyObjectByType<Camera>();
        if (cam == null) return;

        cam.transform.position = new Vector3(0f, 1.62f, -4.5f);
        cam.transform.rotation = Quaternion.identity;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.035f, 0.03f, 0.02f);
        cam.fieldOfView = 55f;
        cam.nearClipPlane = 0.08f;
        cam.farClipPlane = 95f;
        cam.orthographic = false;

        UniversalAdditionalCameraData datosCamara = cam.GetUniversalAdditionalCameraData();
        if (datosCamara != null)
        {
            datosCamara.renderPostProcessing = true;
            datosCamara.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        }

        RenderSettings.skybox = null;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.032f;
        RenderSettings.fogColor = new Color(0.075f, 0.062f, 0.04f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.14f, 0.115f, 0.075f);

        GameObject luzDir = GameObject.Find("Directional Light");
        if (luzDir != null)
        {
            Light luz = luzDir.GetComponent<Light>();
            if (luz != null)
            {
                luz.intensity = 0.18f;
                luz.color = new Color(1f, 0.88f, 0.62f);
            }
        }
    }

    private static void ConfigurarPostProceso()
    {
        GameObject go = new GameObject("MenuPostFX");
        Volume volumen = go.AddComponent<Volume>();
        volumen.isGlobal = true;
        volumen.priority = 10f;

        VolumeProfile perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        volumen.profile = perfil;

        Bloom bloom = perfil.Add<Bloom>(true);
        bloom.intensity.Override(0.55f);
        bloom.threshold.Override(0.85f);
        bloom.scatter.Override(0.62f);

        Vignette vineta = perfil.Add<Vignette>(true);
        vineta.intensity.Override(0.42f);
        vineta.smoothness.Override(0.55f);
        vineta.color.Override(new Color(0.06f, 0.04f, 0.02f));

        FilmGrain grano = perfil.Add<FilmGrain>(true);
        grano.type.Override(FilmGrainLookup.Thin1);
        grano.intensity.Override(0.18f);
        grano.response.Override(0.8f);

        ColorAdjustments color = perfil.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.12f);
        color.contrast.Override(12f);
        color.saturation.Override(-8f);
        color.colorFilter.Override(new Color(1f, 0.96f, 0.86f));

        Tonemapping tono = perfil.Add<Tonemapping>(true);
        tono.mode.Override(TonemappingMode.ACES);
    }

    // ------------------------------------------------------------------
    // Pasillo 3D de fondo
    // ------------------------------------------------------------------
    private static void ConstruirPasillo()
    {
        GameObject raiz = new GameObject("MenuPasillo");

        Material pared = UtilidadesBackrooms.MatPared;
        Material alfombra = UtilidadesBackrooms.MatAlfombra;
        Material techo = UtilidadesBackrooms.MatTecho;
        Material zocalo = UtilidadesBackrooms.MatZocalo;
        Material luz = UtilidadesBackrooms.MatLuz;
        Material pasillo = UtilidadesBackrooms.CrearMaterial(
            "MenuPasilloRojo", new Color(0.26f, 0.1f, 0.09f));
        Material salida = UtilidadesBackrooms.CrearMaterial(
            "MenuSalidaVerde", new Color(0.2f, 1f, 0.5f), null, true);

        const float ancho = 7f;
        const float alto = 3.2f;
        const float largo = 6f;
        const float inicio = -4f;

        for (int i = 0; i < 9; i++)
        {
            float z = i * largo + largo * 0.5f + inicio;

            Caja(raiz.transform, "Suelo", new Vector3(0f, -0.15f, z),
                new Vector3(ancho, 0.3f, largo), alfombra);
            Caja(raiz.transform, "Techo", new Vector3(0f, alto + 0.15f, z),
                new Vector3(ancho, 0.3f, largo), techo);
            Caja(raiz.transform, "ParedIzq", new Vector3(-ancho * 0.5f, alto * 0.5f, z),
                new Vector3(0.22f, alto, largo), pared);
            Caja(raiz.transform, "ParedDer", new Vector3(ancho * 0.5f, alto * 0.5f, z),
                new Vector3(0.22f, alto, largo), pared);

            Caja(raiz.transform, "ZocaloIzq", new Vector3(-ancho * 0.5f + 0.13f, 0.17f, z),
                new Vector3(0.06f, 0.34f, largo), zocalo);
            Caja(raiz.transform, "ZocaloDer", new Vector3(ancho * 0.5f - 0.13f, 0.17f, z),
                new Vector3(0.06f, 0.34f, largo), zocalo);

            // Alfombra central, para dar profundidad al pasillo.
            Caja(raiz.transform, "AlfombraCentral", new Vector3(0f, 0.012f, z),
                new Vector3(2.4f, 0.02f, largo), pasillo);

            // Pilares entre tramos.
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Caja(raiz.transform, "Pilar", new Vector3(2.95f * lado, 1.55f, i * largo + inicio),
                    new Vector3(0.35f, 3.1f, 0.35f), zocalo);
            }

            // Tubo fluorescente y su luz cada dos tramos.
            if (i % 2 == 0)
            {
                Caja(raiz.transform, "Tubo", new Vector3(0f, alto - 0.02f, z),
                    new Vector3(2.4f, 0.07f, 0.32f), luz);

                GameObject foco = new GameObject("LuzPasillo");
                foco.transform.SetParent(raiz.transform, false);
                foco.transform.position = new Vector3(0f, alto - 0.35f, z);
                Light punto = foco.AddComponent<Light>();
                punto.type = LightType.Point;
                punto.color = new Color(1f, 0.9f, 0.62f);
                punto.intensity = 2f;
                punto.range = 9f;
                punto.shadows = LightShadows.None;
            }
        }

        // Fondo cerrado con puerta de salida al final del pasillo.
        Caja(raiz.transform, "Fondo", new Vector3(0f, alto * 0.5f, 9 * largo + inicio),
            new Vector3(ancho, alto, 0.3f), pared);
        Caja(raiz.transform, "MarcoSalida", new Vector3(0f, 1.15f, 9 * largo + inicio - 0.22f),
            new Vector3(2.4f, 2.3f, 0.14f), zocalo);
        Caja(raiz.transform, "LuzSalida", new Vector3(0f, 2.55f, 9 * largo + inicio - 0.3f),
            new Vector3(1.7f, 0.18f, 0.08f), salida);
    }

    private static void Caja(Transform padre, string nombre, Vector3 posicion, Vector3 escala, Material material)
    {
        GameObject caja = GameObject.CreatePrimitive(PrimitiveType.Cube);
        caja.name = nombre;
        caja.transform.SetParent(padre, false);
        caja.transform.position = posicion;
        caja.transform.localScale = escala;

        Collider colisionador = caja.GetComponent<Collider>();
        if (colisionador != null) Object.Destroy(colisionador);

        Renderer render = caja.GetComponent<Renderer>();
        if (render != null) render.sharedMaterial = material;
    }

    // ------------------------------------------------------------------
    // Interfaz
    // ------------------------------------------------------------------
    private static void MejorarInterfaz(Canvas canvas, TMP_Text textoInfo, MenuPresentacionAnim anim)
    {
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        // Vineta sobre el pasillo, pero por debajo del resto de la interfaz.
        Image vineta = Imagen(canvas.transform, "VinetaMenu", new Color(0f, 0f, 0f, 0.62f), Vineta());
        Estirar(vineta.rectTransform);
        vineta.transform.SetAsFirstSibling();

        TMP_FontAsset fuente = textoInfo != null ? textoInfo.font : TMP_Settings.defaultFontAsset;

        // Titulo.
        TMP_Text titulo = Texto(canvas.transform, "TituloBackrooms", "BACKROOMS", fuente, 92f,
            FontStyles.Bold, TextAlignmentOptions.Center);
        titulo.enableVertexGradient = true;
        titulo.colorGradient = new VertexGradient(
            new Color(1f, 0.97f, 0.86f), new Color(1f, 0.97f, 0.86f),
            new Color(1f, 0.72f, 0.3f), new Color(1f, 0.72f, 0.3f));
        titulo.outlineWidth = 0.18f;
        titulo.outlineColor = new Color(0.09f, 0.055f, 0.02f, 1f);
        titulo.characterSpacing = 10f;
        titulo.raycastTarget = false;
        Anclar(titulo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(1200f, 140f));
        anim.titulo = titulo;

        TMP_Text subtitulo = Texto(canvas.transform, "SubtituloBackrooms", "NO ESTÁS SOLO AQUÍ", fuente, 22f,
            FontStyles.Normal, TextAlignmentOptions.Center);
        subtitulo.color = new Color(0.9f, 0.82f, 0.62f, 0.85f);
        subtitulo.characterSpacing = 12f;
        Anclar(subtitulo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(1000f, 32f));

        Image linea = Imagen(canvas.transform, "LineaTitulo", new Color(1f, 0.78f, 0.35f, 0.6f));
        Anclar(linea.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -238f), new Vector2(420f, 2f));

        // Descripcion del personaje.
        if (textoInfo != null)
        {
            textoInfo.fontSize = 21f;
            textoInfo.color = new Color(0.9f, 0.85f, 0.72f, 0.95f);
            textoInfo.alignment = TextAlignmentOptions.Center;
            textoInfo.textWrappingMode = TextWrappingModes.Normal;
            Anclar(textoInfo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(1200f, 80f));
        }

        // Botones.
        Button botonJugar = null;
        TMP_Text etiquetaJugar = null;

        foreach (Button boton in canvas.GetComponentsInChildren<Button>(true))
        {
            TMP_Text etiqueta = boton.GetComponentInChildren<TMP_Text>(true);
            string contenido = etiqueta != null ? etiqueta.text.ToUpperInvariant() : "";

            if (contenido.Contains("EXPLOR") || contenido.Contains("TÉCN") || contenido.Contains("TECN") || contenido.Contains("ATLET"))
            {
                float x = contenido.Contains("EXPLOR") ? -340f : contenido.Contains("TECN") ? 0f : 340f;
                EstilizarPersonaje(boton, etiqueta, new Vector2(x, 60f));
            }
            else if (contenido.Contains("ENTRAR") || contenido.Contains("JUGAR"))
            {
                botonJugar = boton;
                etiquetaJugar = etiqueta;
            }
        }

        if (botonJugar != null)
        {
            EstilizarJugar(botonJugar, etiquetaJugar);
        }

        // Pie de pagina.
        TMP_Text pie = Texto(canvas.transform, "PieMenu",
            "WASD mover   ·   Shift correr   ·   F linterna   ·   E interactuar",
            fuente, 18f, FontStyles.Normal, TextAlignmentOptions.Center);
        pie.color = new Color(0.8f, 0.74f, 0.6f, 0.7f);
        Anclar(pie.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(1200f, 30f));

        // Polvo flotante.
        anim.polvo = new RectTransform[26];
        anim.polvoBase = new Vector2[26];
        anim.polvoY = new float[26];
        anim.polvoVel = new float[26];
        for (int i = 0; i < anim.polvo.Length; i++)
        {
            Image mota = Imagen(canvas.transform, "Polvo", new Color(1f, 0.9f, 0.65f, Random.Range(0.12f, 0.34f)), Polvo());
            float tam = Random.Range(4f, 13f);
            mota.rectTransform.sizeDelta = new Vector2(tam, tam);
            mota.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            mota.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            Vector2 basePos = new Vector2(Random.Range(-900f, 900f), Random.Range(-520f, 520f));
            mota.rectTransform.anchoredPosition = basePos;
            anim.polvo[i] = mota.rectTransform;
            anim.polvoBase[i] = basePos;
            anim.polvoY[i] = basePos.y;
            anim.polvoVel[i] = Random.Range(9f, 26f);
        }

        // Fundido negro de entrada.
        Image fundido = Imagen(canvas.transform, "FundidoEntrada", Color.black);
        Estirar(fundido.rectTransform);
        fundido.transform.SetAsLastSibling();
        CanvasGroup grupo = fundido.gameObject.AddComponent<CanvasGroup>();
        grupo.alpha = 1f;
        grupo.blocksRaycasts = false;
        anim.fundido = grupo;

        anim.camara = Camera.main;
        if (anim.camara == null) anim.camara = Object.FindAnyObjectByType<Camera>();
        if (anim.camara != null) anim.camaraBase = anim.camara.transform.position;
    }

    private static void EstilizarPersonaje(Button boton, TMP_Text etiqueta, Vector2 posicion)
    {
        RectTransform rt = boton.GetComponent<RectTransform>();
        Anclar(rt, new Vector2(0.5f, 0.5f), posicion, new Vector2(300f, 100f));

        Image fondo = boton.GetComponent<Image>();
        if (fondo != null)
        {
            fondo.sprite = Tarjeta();
            fondo.type = Image.Type.Sliced;
            fondo.color = new Color(0.1f, 0.085f, 0.055f, 0.93f);
        }

        ColorBlock colores = boton.colors;
        colores.normalColor = Color.white;
        colores.highlightedColor = new Color(1f, 0.9f, 0.66f);
        colores.pressedColor = new Color(0.8f, 0.68f, 0.44f);
        colores.selectedColor = colores.highlightedColor;
        colores.fadeDuration = 0.12f;
        boton.colors = colores;

        Image acento = Imagen(boton.transform, "Acento", new Color(1f, 0.76f, 0.3f, 0.95f));
        RectTransform art = acento.rectTransform;
        art.anchorMin = new Vector2(0f, 0.5f);
        art.anchorMax = new Vector2(0f, 0.5f);
        art.pivot = new Vector2(0f, 0.5f);
        art.anchoredPosition = new Vector2(10f, 0f);
        art.sizeDelta = new Vector2(5f, 62f);
        acento.transform.SetAsFirstSibling();

        if (etiqueta != null)
        {
            etiqueta.fontSize = 26f;
            etiqueta.fontStyle = FontStyles.Bold;
            etiqueta.color = new Color(1f, 0.91f, 0.7f, 1f);
            etiqueta.characterSpacing = 4f;
        }
    }

    private static void EstilizarJugar(Button boton, TMP_Text etiqueta)
    {
        RectTransform rt = boton.GetComponent<RectTransform>();
        Anclar(rt, new Vector2(0.5f, 0.5f), new Vector2(0f, -215f), new Vector2(560f, 92f));

        // Resplandor detras del boton principal.
        Image glow = Imagen(boton.transform.parent, "GlowJugar", new Color(1f, 0.68f, 0.25f, 0.22f), Glow());
        Anclar(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -215f), new Vector2(760f, 210f));
        glow.transform.SetSiblingIndex(boton.transform.GetSiblingIndex());

        Image fondo = boton.GetComponent<Image>();
        if (fondo != null)
        {
            fondo.sprite = Tarjeta();
            fondo.type = Image.Type.Sliced;
            fondo.color = new Color(0.16f, 0.115f, 0.055f, 0.97f);
        }

        Outline borde = boton.gameObject.GetComponent<Outline>();
        if (borde == null) borde = boton.gameObject.AddComponent<Outline>();
        borde.effectColor = new Color(1f, 0.72f, 0.3f, 0.5f);
        borde.effectDistance = new Vector2(2.5f, -2.5f);

        ColorBlock colores = boton.colors;
        colores.normalColor = Color.white;
        colores.highlightedColor = new Color(1f, 0.93f, 0.78f);
        colores.pressedColor = new Color(0.85f, 0.72f, 0.5f);
        colores.selectedColor = colores.highlightedColor;
        colores.fadeDuration = 0.12f;
        boton.colors = colores;

        if (etiqueta != null)
        {
            etiqueta.fontSize = 30f;
            etiqueta.fontStyle = FontStyles.Bold;
            etiqueta.color = new Color(1f, 0.86f, 0.55f, 1f);
            etiqueta.characterSpacing = 5f;
        }
    }

    // ------------------------------------------------------------------
    // Utilidades de UI
    // ------------------------------------------------------------------
    private static TMP_Text Texto(Transform padre, string nombre, string contenido,
        TMP_FontAsset fuente, float tam, FontStyles estilo, TextAlignmentOptions alineacion)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);

        TextMeshProUGUI texto = go.AddComponent<TextMeshProUGUI>();
        texto.font = fuente;
        texto.text = contenido;
        texto.fontSize = tam;
        texto.fontStyle = estilo;
        texto.alignment = alineacion;
        texto.raycastTarget = false;
        return texto;
    }

    private static Image Imagen(Transform padre, string nombre, Color color, Sprite sprite = null)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);

        Image imagen = go.AddComponent<Image>();
        imagen.color = color;
        imagen.sprite = sprite;
        imagen.raycastTarget = false;
        return imagen;
    }

    private static void Anclar(RectTransform rt, Vector2 ancla, Vector2 posicion, Vector2 tamano)
    {
        rt.anchorMin = ancla;
        rt.anchorMax = ancla;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamano;
    }

    private static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // ------------------------------------------------------------------
    // Sprites generados por codigo
    // ------------------------------------------------------------------
    private static Sprite Tarjeta()
    {
        if (spriteTarjeta != null) return spriteTarjeta;

        const int tam = 64;
        const int radio = 16;
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        Color[] pixeles = new Color[tam * tam];
        Vector2 mitad = new Vector2(tam * 0.5f - 0.5f, tam * 0.5f - 0.5f);

        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                Vector2 p = new Vector2(x, y) - mitad;
                Vector2 d = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - mitad + new Vector2(radio, radio);
                float dist = Mathf.Min(Mathf.Max(d.x, d.y), 0f)
                    + new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude - radio;
                float alfa = Mathf.Clamp01(0.5f - dist);
                pixeles[y * tam + x] = new Color(1f, 1f, 1f, alfa);
            }
        }

        tex.SetPixels(pixeles);
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        spriteTarjeta = Sprite.Create(tex, new Rect(0f, 0f, tam, tam), new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(radio, radio, radio, radio));
        return spriteTarjeta;
    }

    private static Sprite Glow()
    {
        if (spriteGlow != null) return spriteGlow;
        spriteGlow = Radial(128, 2.1f, false);
        return spriteGlow;
    }

    private static Sprite Vineta()
    {
        if (spriteVineta != null) return spriteVineta;
        spriteVineta = Radial(256, 1.7f, true);
        return spriteVineta;
    }

    private static Sprite Polvo()
    {
        if (spritePolvo != null) return spritePolvo;
        spritePolvo = Radial(32, 1.2f, false);
        return spritePolvo;
    }

    private static Sprite Radial(int tam, float exponente, bool invertir)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        Color[] pixeles = new Color[tam * tam];
        Vector2 centro = new Vector2(tam * 0.5f, tam * 0.5f);
        float radio = tam * 0.5f;

        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centro) / radio;
                float alfa = Mathf.Clamp01(1f - d);
                alfa = Mathf.Pow(alfa, exponente);
                if (invertir) alfa = 1f - alfa;
                pixeles[y * tam + x] = new Color(1f, 1f, 1f, alfa);
            }
        }

        tex.SetPixels(pixeles);
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        return Sprite.Create(tex, new Rect(0f, 0f, tam, tam), new Vector2(0.5f, 0.5f), 100f);
    }
}

/// <summary>Anima suavemente la camara, las luces, el polvo y el fundido.</summary>
public class MenuPresentacionAnim : MonoBehaviour
{
    public Camera camara;
    public Vector3 camaraBase;
    public TMP_Text titulo;
    public CanvasGroup fundido;
    public RectTransform[] polvo;
    public Vector2[] polvoBase;
    public float[] polvoY;
    public float[] polvoVel;

    private float tiempo;

    void Update()
    {
        tiempo += Time.deltaTime;

        if (camara != null)
        {
            camara.transform.position = camaraBase + new Vector3(
                Mathf.Sin(tiempo * 0.11f) * 0.18f,
                Mathf.Sin(tiempo * 0.17f) * 0.06f,
                0f);
            camara.transform.localRotation = Quaternion.Euler(
                Mathf.Sin(tiempo * 0.09f) * 0.7f,
                Mathf.Sin(tiempo * 0.13f) * 1.1f,
                Mathf.Sin(tiempo * 0.07f) * 0.35f);
            camara.fieldOfView = Mathf.Lerp(55f, 62f,
                Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tiempo / 2.2f)));
        }

        if (titulo != null)
        {
            float brillo = (Mathf.Sin(tiempo * 1.3f) + 1f) * 0.5f;
            titulo.color = Color.Lerp(new Color(1f, 0.95f, 0.82f), new Color(1f, 0.8f, 0.46f), brillo * 0.32f);
        }

        if (polvo != null)
        {
            for (int i = 0; i < polvo.Length; i++)
            {
                if (polvo[i] == null) continue;
                polvoY[i] += polvoVel[i] * Time.deltaTime;
                if (polvoY[i] > 560f)
                {
                    polvoY[i] = -560f;
                    polvoBase[i].x = Random.Range(-900f, 900f);
                }

                float x = polvoBase[i].x + Mathf.Sin(tiempo * 0.4f + i * 1.7f) * 12f;
                polvo[i].anchoredPosition = new Vector2(x, polvoY[i]);
            }
        }

        if (fundido != null)
        {
            fundido.alpha = Mathf.MoveTowards(fundido.alpha, 0f, Time.deltaTime / 1.3f);
            if (fundido.alpha <= 0.001f)
            {
                Destroy(fundido.gameObject);
                fundido = null;
            }
        }
    }
}
