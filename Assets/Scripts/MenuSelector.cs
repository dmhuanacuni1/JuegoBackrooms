using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.InputSystem;

public class MenuSelector : MonoBehaviour
{
    public TextMeshProUGUI textoDescripcion;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SeleccionarPersonaje(0);
        MenuPresentacion.Construir(textoDescripcion);
    }

#if UNITY_EDITOR
    /// <summary>
    /// Atajos de prueba en el menu: carga directamente cada nivel para poder
    /// comprobar que todos tienen una estructura de bloques distinta.
    /// 1 = Lobby, 2 = Poolrooms, 3 = Luces Fuera, 4 = Fun, 5 = Corredor.
    /// </summary>
    void Update()
    {
        if (Keyboard.current == null) return;

        int destino = -1;
        if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame) destino = 0;
        else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame) destino = 1;
        else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame) destino = 2;
        else if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.numpad4Key.wasPressedThisFrame) destino = 3;
        else if (Keyboard.current.digit5Key.wasPressedThisFrame || Keyboard.current.numpad5Key.wasPressedThisFrame) destino = 4;

        if (destino < 0) return;

        CampanaBackrooms.Nivel = Mathf.Clamp(destino, 0, CampanaBackrooms.Nombres.Length - 1);
        SceneManager.LoadScene("NivelBackrooms");
    }

    void OnGUI()
    {
        GUIStyle estilo = new GUIStyle(GUI.skin.label) { fontSize = 16 };
        estilo.normal.textColor = new Color(1f, 0.93f, 0.55f);
        GUI.Label(new Rect(20f, Screen.height - 42f, 1000f, 26f),
            "NIVELES DIRECTOS:   1 Lobby   2 Poolrooms   3 Luces Fuera   4 Fun   5 Corredor", estilo);
    }
#endif

    public void SeleccionarPersonaje(int indice)
    {
        GameData.personajeSeleccionado = indice;

        if (textoDescripcion == null) return;

        if (indice == 0)
            textoDescripcion.text = "EXPLORADOR: Velocidad equilibrada y batería estándar.";
        else if (indice == 1)
            textoDescripcion.text = "TÉCNICO: Más lento, pero su linterna es más potente y dura el doble.";
        else if (indice == 2)
            textoDescripcion.text = "ATLETA: Corre a gran velocidad, pero su linterna se agota muy rápido.";
    }

    public void Jugar()
    {
        CampanaBackrooms.Nivel = 0;
        SceneManager.LoadScene("NivelBackrooms");
    }
}
