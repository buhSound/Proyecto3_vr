using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Oculus.Interaction;

public class EstacionCafe : MonoBehaviour
{
    [Header("Prefab y reposicion")]
    public GameObject prefabVaso;
    [Tooltip("Distancia en metros que debe alejarse el vaso.")]
    public float distanciaParaReponer = 0.28f;
    [Tooltip("Pausa de respawn.")]
    public float retrasoReposicion = 0.5f;

    [Header("Llenado")]
    public float duracionLlenado = 3.0f;
    [Tooltip("Si se aleja mientras sirve, se cancela")]
    public float distanciaCancelacion = 0.25f;

    [Header("Sistema de Ordenes")]
    public GestorPedidos gestorPedidos;

    [Tooltip("Image de UI en modo Filled para mostrar el porcentaje de carga.")]
    public Image barraProgreso;
    private VasoCafe vasoActual;
    private Grabbable grabbableActual;
    private bool fueAgarrado = false;
    private bool reponiendo = false;
    private Coroutine corrutinaLlenado;
    private float ultimoToqueBoton = -1f;

    private void Start()
    {
        ActualizarBarra(0f);
        SpawnearVaso();
    }

    private void Update()
    {
        if (reponiendo) return;

        if (vasoActual == null)
        {
            StartCoroutine(ReponerConRetraso());
            return;
        }

        float distancia = Vector3.Distance(vasoActual.transform.position, transform.position);

        // Si el jugador se llevó el vaso (lleno o vacío) o se cayó lejos, repone uno nuevo
        if ((fueAgarrado && distancia >= distanciaParaReponer) || distancia >= 0.45f)
        {
            if (corrutinaLlenado != null)
                CancelarLlenado();

            DesuscribirActual();
            vasoActual = null;
            StartCoroutine(ReponerConRetraso());
        }
    }

    /// <summary>
    /// Conecta este método al evento When Select() del botón Poke Interaction.
    /// </summary>
    [ContextMenu("Probar Llenar Cafe")]
    public void IniciarLlenado()
    {
        // Evita dobles pulsaciones por rebote del dedo
        if (Time.time - ultimoToqueBoton < 0.6f) return;
        ultimoToqueBoton = Time.time;

        if (vasoActual == null || vasoActual.llenandose) return;

        // Verifica que el vaso siga realmente debajo del dispensador
        float distancia = Vector3.Distance(vasoActual.transform.position, transform.position);
        if (distancia > distanciaCancelacion) return;

        gestorPedidos?.RegistrarCafePreparado(vasoActual.tipoCafe);

        if (vasoActual.estaLleno) return;

        corrutinaLlenado = StartCoroutine(LlenarVasoCoroutine());
    }

    private IEnumerator LlenarVasoCoroutine()
    {
        vasoActual.llenandose = true;
        
        float tiempo = 0f;
        while (tiempo < duracionLlenado)
        {
            // Si el jugador retira el vaso mientras se está sirviendo, corta el chorro
            if (vasoActual == null || Vector3.Distance(vasoActual.transform.position, transform.position) > distanciaCancelacion)
            {
                CancelarLlenado();
                yield break;
            }

            tiempo += Time.deltaTime;
            float progreso = Mathf.Clamp01(tiempo / duracionLlenado);

            vasoActual.ActualizarProgreso(progreso);
            ActualizarBarra(progreso);

            yield return null;
        }

        // Llenado completado
        vasoActual.MarcarLleno();     
        ActualizarBarra(1f);
        corrutinaLlenado = null;
    }

    private void CancelarLlenado()
    {
        if (corrutinaLlenado != null)
        {
            StopCoroutine(corrutinaLlenado);
            corrutinaLlenado = null;
        }

        if (vasoActual != null)
            vasoActual.llenandose = false;
   
        ActualizarBarra(0f);
    }

    private IEnumerator ReponerConRetraso()
    {
        reponiendo = true;
        ActualizarBarra(0f);

        yield return new WaitForSeconds(retrasoReposicion);

        SpawnearVaso();
        reponiendo = false;
    }

    private void SpawnearVaso()
    {
        if (prefabVaso == null) return;

        GameObject instancia = Instantiate(prefabVaso, transform.position, transform.rotation);
        fueAgarrado = false;

        vasoActual = instancia.GetComponent<VasoCafe>();
        if (vasoActual != null)
        {
            vasoActual.InicializarVacio();
        }

        grabbableActual = instancia.GetComponentInChildren<Grabbable>();
        if (grabbableActual != null)
        {
            grabbableActual.WhenPointerEventRaised += OnPointerEvent;
        }
    }

    private void OnPointerEvent(PointerEvent evt)
    {
        if (evt.Type == PointerEventType.Select)
        {
            fueAgarrado = true;
        }
    }

    private void DesuscribirActual()
    {
        if (grabbableActual != null)
        {
            grabbableActual.WhenPointerEventRaised -= OnPointerEvent;
            grabbableActual = null;
        }
    }

    private void ActualizarBarra(float valor01)
    {
        if (barraProgreso != null)
            barraProgreso.fillAmount = Mathf.Clamp01(valor01);
    }  

    private void OnDestroy()
    {
        DesuscribirActual();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, 0.03f);
    }
}