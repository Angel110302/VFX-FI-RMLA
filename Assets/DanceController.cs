using UnityEngine;

public class DanceController : MonoBehaviour
{
    [Header("Asigna en el mismo orden")]
    [SerializeField] private GameObject[] characters; // raíz de cada personaje
    [SerializeField] private Animator[] animators;    // Animator de cada personaje
    [SerializeField] private AudioClip[] clips;       // Audio de cada personaje
    [SerializeField] private AudioSource audioSource; // Único AudioSource compartido

    [Header("Animator")]
    [SerializeField] private string danceBool = "Baila"; // bool que conmuta Idle <-> Dance

    // Estado interno
    private int current = 0;          // índice del personaje activo
    private bool paused = true;       // comenzamos en Idle (pausado)
    private int danceBoolHash;
    private Vector3[] anchorPos;      // ancla de posición por personaje
    private Quaternion[] anchorRot;   // ancla de rotación por personaje

    private void Awake()
    {
        danceBoolHash = Animator.StringToHash(danceBool);

        if (characters == null || characters.Length == 0)
        {
            Debug.LogError("DanceController: asigna al menos un personaje en 'characters'.");
            enabled = false;
            return;
        }

        // Guardar anclas y preparar animadores
        anchorPos = new Vector3[characters.Length];
        anchorRot = new Quaternion[characters.Length];

        for (int i = 0; i < characters.Length; i++)
        {
            if (!characters[i]) continue;

            // Guarda como ancla la posición/rotación actual (colócalos antes de darle Play)
            anchorPos[i] = characters[i].transform.position;
            anchorRot[i] = characters[i].transform.rotation;

            // Poner en Idle y ocultar
            if (i < animators.Length && animators[i])
            {
                animators[i].applyRootMotion = false;           // evita desplazamientos por root motion
                animators[i].SetBool(danceBoolHash, false);     // Idle
            }

            characters[i].SetActive(false);
        }

        // Configurar audio
        if (audioSource)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = true;
            audioSource.Stop();
        }

        // Activar el primero (visible en Idle, sin audio)
        current = Mathf.Clamp(0, 0, characters.Length - 1);
        ShowOnly(current);
        LoadClip(current);
        paused = true;
    }

    private void Update()
    {
        // Teclas
        if (Input.GetKeyDown(KeyCode.Space)) NextCharacter();
        if (Input.GetKeyDown(KeyCode.O)) StopActive();
        if (Input.GetKeyDown(KeyCode.A)) PlayActive();
    }

    // --- Lógica ---

    private void NextCharacter()
    {
        // Ocultar actual y dejarlo en Idle
        if (characters[current]) characters[current].SetActive(false);
        if (InAnimRange(current)) animators[current].SetBool(danceBoolHash, false);
        if (audioSource) audioSource.Stop();

        // Avanzar índice
        current = (current + 1) % characters.Length;

        // Mostrar nuevo y cargar su audio
        ShowOnly(current);
        LoadClip(current);

        // Si estaba en reproducción, arrancar; si no, quedar en Idle
        if (!paused) PlayActive();
    }

    private void StopActive()
    {
        paused = true;

        if (InAnimRange(current)) animators[current].SetBool(danceBoolHash, false); // Idle

        if (audioSource)
        {
            audioSource.Stop(); // resetea al tiempo 0
            audioSource.time = 0f;
        }

        SnapToAnchor(current); // por si hubiese habido algún empujón previo
    }

    private void PlayActive()
    {
        paused = false;

        if (InAnimRange(current)) animators[current].SetBool(danceBoolHash, true); // Dance

        if (audioSource)
        {
            LoadClip(current);
            if (audioSource.clip)
            {
                audioSource.time = 0f; // inicio para sincronizar con la animación
                audioSource.Play();
            }
        }

        SnapToAnchor(current); // garantiza inicio exactamente en el ancla
    }

    // --- Utilidades ---

    private void ShowOnly(int i)
    {
        for (int k = 0; k < characters.Length; k++)
            if (characters[k]) characters[k].SetActive(k == i);

        SnapToAnchor(i);
    }

    private void LoadClip(int i)
    {
        if (!audioSource) return;
        if (clips != null && i < clips.Length)
            audioSource.clip = clips[i];
    }

    private void SnapToAnchor(int i)
    {
        if (!characters[i]) return;
        var t = characters[i].transform;
        t.position = anchorPos[i];
        t.rotation = anchorRot[i];
    }

    private bool InAnimRange(int i)
    {
        return animators != null && i < animators.Length && animators[i] != null;
    }
}
