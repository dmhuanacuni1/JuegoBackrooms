using UnityEngine;

public static class CampanaBackrooms
{
    public static int Nivel = 0;
    public static readonly string[] Nombres = { "El Lobby", "Poolrooms", "Luces Fuera", "Nivel Fun", "Corre por tu vida" };
    public static readonly string[] Etiquetas = { "0", "37", "6", "Fun", "!" };
    public static readonly int[] Cintas = { 0, 0, 0, 0, 0 };
    public static readonly int[] Fusibles = { 0, 0, 0, 0, 0 };
    public static readonly int[] Pasos = { 110, 140, 175, 195, 230 };
    public static readonly Color[] Pared = { new Color(.76f,.71f,.43f), new Color(.82f,.92f,.95f), new Color(.12f,.13f,.15f), new Color(.95f,.53f,.72f), new Color(.65f,.66f,.69f) };
    public static readonly Color[] Luz = { new Color(1f,.97f,.72f), new Color(.75f,.94f,1f), Color.black, new Color(1f,.86f,.5f), new Color(1f,.23f,.28f) };
    public static int Indice => Mathf.Clamp(Nivel, 0, Nombres.Length-1);
    public static bool Final => Indice == Nombres.Length-1;
    private static Texture2D tiles;
    private static Texture2D Baldosas() {
        if (tiles != null) return tiles;
        tiles = new Texture2D(128,128);
        for(int y=0;y<128;y++) for(int x=0;x<128;x++) tiles.SetPixel(x,y,x%16<1 || y%16<1 ? new Color(.48f,.65f,.69f) : Color.white);
        tiles.Apply(); return tiles;
    }
    public static Material Superficie(string tipo, Material original)
    {
        if (!Application.isPlaying || Indice == 0) return original;
        Color color = Pared[Indice];
        if (tipo == "suelo") color *= .55f;
        if (tipo == "techo") color *= .78f;
        return UtilidadesBackrooms.CrearMaterial("Campana_"+Indice+"_"+tipo, color, Indice == 1 ? Baldosas() : null);
    }
}
