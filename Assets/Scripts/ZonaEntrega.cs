using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

[RequireComponent(typeof(BoxCollider))]
public class ZonaEntrega : MonoBehaviour
{
    [Header("Referencias")]
    public GestorPedidos gestorPedidos;

    [Header("Opciones de entrega")]
    [Tooltip("Elimina el sándwich, trozos y café al entregarlos para limpiar el mostrador.")]
    public bool destruirAlEntregar = true;

    [Header("Feedback Visual")]
    public Renderer indicadorColor;
    public TMP_Text textoDiagnostico;
    public Color colorReposo = Color.white;
    public Color colorCorrecto = Color.green;
    public Color colorIncorrecto = Color.red;
    public Color colorVacio = Color.yellow;
    public float duracionFeedback = 1.5f;

    [Header("Prueba rápida desde teclado")]
    public bool permitirTeclaPrueba = true;
    public Key teclaPrueba = Key.E;

    private BoxCollider zonaCollider;
    private float ultimoIntento = -1f;
    private Coroutine corrutinaColor;

    private void Awake()
    {
        zonaCollider = GetComponent<BoxCollider>();
        zonaCollider.isTrigger = true;
    }

    private void Start()
    {
        AplicarColor(colorReposo);
        ActualizarDiagnostico("");
    }

    private void Update()
    {
        if (permitirTeclaPrueba && Keyboard.current != null && Keyboard.current[teclaPrueba].wasPressedThisFrame)
        {
            EntregarPedido();
        }
    }

    /// <summary>
    /// Conecta este método al evento When Select() del botón Poke en la estación de Caja.
    /// </summary>
    [ContextMenu("Probar Entregar Pedido")]
    public void EntregarPedido()
    {
        if (gestorPedidos == null) return;
        if (Time.time - ultimoIntento < 0.8f) return;
        ultimoIntento = Time.time;

        Vector3 centroMundo = transform.TransformPoint(zonaCollider.center);
        Vector3 mitadTamano = Vector3.Scale(zonaCollider.size, transform.lossyScale) * 0.5f;
        mitadTamano = new Vector3(
            Mathf.Abs(mitadTamano.x),
            Mathf.Abs(mitadTamano.y),
            Mathf.Abs(mitadTamano.z)
        );

        Collider[] hits = Physics.OverlapBox(
            centroMundo,
            mitadTamano,
            transform.rotation,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore
        );

        HashSet<SandwichListo> sandwiches = new HashSet<SandwichListo>();
        HashSet<TrozoTorta> trozos = new HashSet<TrozoTorta>();
        HashSet<VasoCafe> cafes = new HashSet<VasoCafe>();

        foreach (Collider col in hits)
        {
            SandwichListo sw = col.GetComponentInParent<SandwichListo>();
            if (sw != null && !sw.entregado) sandwiches.Add(sw);

            TrozoTorta trozo = col.GetComponentInParent<TrozoTorta>();
            if (trozo != null && !trozo.entregado) trozos.Add(trozo);

            VasoCafe cafe = col.GetComponentInParent<VasoCafe>();
            if (cafe != null) cafes.Add(cafe);
        }

        if (sandwiches.Count == 0 && trozos.Count == 0 && cafes.Count == 0)
        {
            Debug.LogWarning("Zona de entrega vacía.");
            MostrarFeedback(colorVacio);
            ActualizarDiagnostico("<color=#FFD93D>Mostrador vacío</color>");
            return;
        }

        List<string> faltantes = new List<string>();

        // 1. Validar sándwich soldado
        if (sandwiches.Count < 1)
        {
            faltantes.Add("Sándwich armado");
        }

        // 2. Validar trozos de torta
        int trozosRequeridos = gestorPedidos.trozosTortaPedidos;
        if (trozos.Count < trozosRequeridos)
        {
            faltantes.Add($"{trozosRequeridos - trozos.Count} trozo(s) de torta");
        }
        else if (trozos.Count > trozosRequeridos)
        {
            faltantes.Add($"Sobran {trozos.Count - trozosRequeridos} trozo(s) de torta");
        }

        // 3. Validar café del tipo pedido y lleno
        VasoCafe cafeCorrecto = cafes.FirstOrDefault(c => c.tipoCafe == gestorPedidos.cafePedido && c.estaLleno);
        if (cafeCorrecto == null)
        {
            bool hayVasoVacio = cafes.Any(c => c.tipoCafe == gestorPedidos.cafePedido && !c.estaLleno);
            if (hayVasoVacio)
                faltantes.Add($"Llenar el {gestorPedidos.cafePedido}");
            else
                faltantes.Add($"Café {gestorPedidos.cafePedido}");
        }

        if (faltantes.Count == 0)
        {
            Debug.Log($"¡Orden #{gestorPedidos.numeroOrden} entregada con éxito!");
            MostrarFeedback(colorCorrecto);
            ActualizarDiagnostico("<color=#4CFF4C>¡Orden completa!</color>");

            LimpiarProductosEntregados(sandwiches.First(), trozos.ToList(), cafeCorrecto);
            gestorPedidos.AlCompletar();
        }
        else
        {
            string detalle = "Falta: " + string.Join(" | ", faltantes);
            Debug.LogWarning($"Entrega incompleta. {detalle}");
            MostrarFeedback(colorIncorrecto);
            ActualizarDiagnostico($"<color=#FF5C5C>{detalle}</color>");
        }
    }

    private void LimpiarProductosEntregados(SandwichListo sw, List<TrozoTorta> trozos, VasoCafe cafe)
    {
        sw.entregado = true;
        foreach (var t in trozos) t.entregado = true;

        if (!destruirAlEntregar) return;

        Destroy(sw.gameObject);
        foreach (var t in trozos) Destroy(t.gameObject);
        Destroy(cafe.gameObject);
    }

    private void MostrarFeedback(Color color)
    {
        if (indicadorColor == null) return;

        if (corrutinaColor != null)
            StopCoroutine(corrutinaColor);

        corrutinaColor = StartCoroutine(CambiarColorTemporal(color));
    }

    private IEnumerator CambiarColorTemporal(Color color)
    {
        AplicarColor(color);
        yield return new WaitForSeconds(duracionFeedback);
        AplicarColor(colorReposo);
    }

    private void AplicarColor(Color color)
    {
        if (indicadorColor == null) return;

        Material mat = indicadorColor.material;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        else
            mat.color = color;
    }

    private void ActualizarDiagnostico(string mensaje)
    {
        if (textoDiagnostico != null)
            textoDiagnostico.text = mensaje;
    }

    private void OnDrawGizmosSelected()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null) return;

        Vector3 centroMundo = transform.TransformPoint(box.center);
        Vector3 tamanoMundo = Vector3.Scale(box.size, transform.lossyScale);
        tamanoMundo = new Vector3(
            Mathf.Abs(tamanoMundo.x),
            Mathf.Abs(tamanoMundo.y),
            Mathf.Abs(tamanoMundo.z)
        );

        Gizmos.color = Color.cyan;
        Gizmos.matrix = Matrix4x4.TRS(centroMundo, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, tamanoMundo);
    }
}