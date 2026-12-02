using UnityEngine;
using UnityEngine.InputSystem;
using System;

[RequireComponent(typeof(CharacterController))]
public class MovimientoBackrooms : MonoBehaviour
{
    public Transform camaraJugador;
    public Light linterna;

    public float velocidadCaminar = 4f;
    public float velocidadCorrer = 6.5f;
    public float sensibilidadRaton = 0.15f;
    public float bateriaMaxima = 100f;
    public float consumoBateria = 2f;

    [Header("Estamina")]
    public float estaminaMaxima = 100f;
    public float consumoEstamina = 20f;
    public float recuperacionEstamina = 13f;

    private CharacterController controller;
    private float rotacionVertical = 0f;
    private float velocidadVertical = 0f;
    private float estaminaActual;
    private float distanciaPasos;
    private float intensidadLinterna = 8f;

    public float Estamina => estaminaActual;
    public float Bateria => bateriaMaxima;
    public bool EstaCorriendo { get; private set; }

    public event Action OnPaso;
    public event Action<float> OnRuido;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        estaminaActual = estaminaMaxima;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        AplicarPersonaje();
        if(CampanaBackrooms.Final){ velocidadCaminar=4.5f; velocidadCorrer=Mathf.Max(7f,velocidadCorrer); consumoEstamina=8f; recuperacionEstamina=22f; }
        if (linterna != null) { linterna.transform.localRotation = Quaternion.identity; linterna.transform.localPosition = Vector3.zero; }
        if (linterna != null) linterna.intensity = intensidadLinterna;
    }

    void AplicarPersonaje()
    {
        int p = GameData.personajeSeleccionado;

        if (p == 0) // Explorador
        {
            velocidadCaminar = 4.0f;
            velocidadCorrer = 6.5f;
            consumoBateria = 2.0f;
            intensidadLinterna = 8f;
        }
        else if (p == 1) // Tecnico
        {
            velocidadCaminar = 3.2f;
            velocidadCorrer = 5.0f;
            consumoBateria = 0.7f;
            intensidadLinterna = 12f;
        }
        else if (p == 2) // Atleta
        {
            velocidadCaminar = 5.2f;
            velocidadCorrer = 9.0f;
            consumoBateria = 5.0f;
            intensidadLinterna = 6f;
        }
    }

    void Update()
    {
        if (BackroomsGame.Instance != null && BackroomsGame.Instance.JuegoTerminado) return;
        if (Cursor.lockState != CursorLockMode.Locked) return;
        if (Keyboard.current == null || Mouse.current == null) return;

        Vector2 deltaRaton = Mouse.current.delta.ReadValue();
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            transform.Rotate(Vector3.up * deltaRaton.x * sensibilidadRaton);

            rotacionVertical -= deltaRaton.y * sensibilidadRaton;
            rotacionVertical = Mathf.Clamp(rotacionVertical, -85f, 85f);
            if (camaraJugador != null)
                camaraJugador.localRotation = Quaternion.Euler(rotacionVertical, 0f, 0f);
        }

        float movX = 0f;
        float movZ = 0f;
        if (Keyboard.current.wKey.isPressed) movZ += 1f;
        if (Keyboard.current.sKey.isPressed) movZ -= 1f;
        if (Keyboard.current.dKey.isPressed) movX += 1f;
        if (Keyboard.current.aKey.isPressed) movX -= 1f;

        Vector3 direccion = (transform.right * movX + transform.forward * movZ).normalized;
        bool hayMovimiento = direccion.sqrMagnitude > 0.01f;

        bool quiereCorrer = Keyboard.current.leftShiftKey.isPressed && hayMovimiento && estaminaActual > 0f;
        EstaCorriendo = quiereCorrer;

        if (quiereCorrer)
            estaminaActual = Mathf.Max(0f, estaminaActual - consumoEstamina * Time.deltaTime);
        else
            estaminaActual = Mathf.Min(estaminaMaxima, estaminaActual + recuperacionEstamina * Time.deltaTime);

        float velActual = quiereCorrer ? velocidadCorrer : velocidadCaminar;

        if(CampanaBackrooms.Indice==1) velActual*=.68f;
        if (controller.isGrounded && velocidadVertical < 0)
            velocidadVertical = -2f;
        velocidadVertical += -9.81f * Time.deltaTime;

        Vector3 movimientoFinal = direccion * velActual + Vector3.up * velocidadVertical;
        controller.Move(movimientoFinal * Time.deltaTime);

        if (hayMovimiento && controller.isGrounded)
        {
            distanciaPasos += velActual * Time.deltaTime;
            float intervalo = quiereCorrer ? 2.4f : 2.0f;
            if (distanciaPasos >= intervalo)
            {
                distanciaPasos = 0f;
                float volumen = quiereCorrer ? 1f : 0.45f;
                OnPaso?.Invoke();
                OnRuido?.Invoke(volumen);
            }
        }

        if (CampanaBackrooms.Indice==2) { if(linterna!=null) linterna.enabled=false; return; }
        if (linterna != null)
        {
            if (Keyboard.current.fKey.wasPressedThisFrame && bateriaMaxima > 0)
                linterna.enabled = !linterna.enabled;

            if (linterna.enabled && bateriaMaxima > 0)
            {
                bateriaMaxima -= consumoBateria * Time.deltaTime;
                if (bateriaMaxima <= 0)
                {
                    bateriaMaxima = 0;
                    linterna.enabled = false;
                    linterna.intensity = intensidadLinterna;
                }
                else if (bateriaMaxima < 20f)
                {
                    linterna.intensity = intensidadLinterna * (0.7f + UnityEngine.Random.value * 0.45f);
                }
                else
                {
                    linterna.intensity = intensidadLinterna;
                }
            }
        }
    }
}
