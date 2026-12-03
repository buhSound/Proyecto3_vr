using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Oculus.Interaction;
using TMPro;

[RequireComponent(typeof(BoxCollider))]
public class MesaSandwich : MonoBehaviour
{
    [Header("Pedido a validar")]
    public List<TipoIngrediente> pedidoActual = new List<TipoIngrediente>();

    [Header("Sistema de Órdenes")]
    public GestorPedidos gestorPedidos;

    [Header("Feedback Visual")]
    public Renderer indicadorColor;
    public Color colorReposo = Color.white;
    public Color colorCorrecto = Color.green;
    public Color colorIncorrecto = Color.red;
    public Color colorVacio = Color.yellow;
    public float duracionFeedback = 1.5f;

    [Header("Diagnostico opcional en VR")]
    public TMP_Text textoDiagnostico;

    [Header("Prueba rapida")]
    public bool permitirTeclaPrueba = true;
    public Key teclaPrueba = Key.R;

    // Muestra en el Inspector exactamente qué escaneó en el último intento
    [SerializeField] private List<Ingrediente> ultimoEscaneo = new List<Ingrediente>();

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
            ConfirmarSandwich();
        }
    }

    //Escanea los ingredientes que entrar en su collider
    private List<Ingrediente> EscanearIngredientesEnZona()
    {
        HashSet<Ingrediente> unicos = new HashSet<Ingrediente>();

        Vector3 centroMundo = transform.TransformPoint(zonaCollider.center);
        Vector3 mitadTamano = Vector3.Scale(zonaCollider.size, transform.lossyScale) * 0.5f;
        mitadTamano = new Vector3(
            Mathf.Abs(mitadTamano.x),
            Mathf.Abs(mitadTamano.y),
            Mathf.Abs(mitadTamano.z)
        );
        //Ignorar ciertas interacciones
        Collider[] hits = Physics.OverlapBox(
            centroMundo,
            mitadTamano,
            transform.rotation,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider col in hits)
        {
            Ingrediente ing = col.GetComponentInParent<Ingrediente>();
            if (ing != null && !ing.estaListo)
            {
                unicos.Add(ing);
            }
        }

        return unicos.ToList();
    }

    [ContextMenu("Probar Confirmar Sandwich")]
    public void ConfirmarSandwich()
    {
        if (Time.time - ultimoIntento < 0.8f) return;
        ultimoIntento = Time.time;

        ultimoEscaneo = EscanearIngredientesEnZona();

        if (ultimoEscaneo.Count == 0)
        {
            Debug.LogWarning("ZonaArmado vacía: no se detectaron ingredientes.");
            MostrarFeedback(colorVacio);
            ActualizarDiagnostico("<color=#FFD93D>Plato vacío</color>");
            return;
        }
        Dictionary<TipoIngrediente, int> conteoDetectado = ContarPorTipo(ultimoEscaneo.Select(i => i.tipo));
        Dictionary<TipoIngrediente, int> conteoPedido = ContarPorTipo(pedidoActual);

        List<string> faltantes = new List<string>();
        List<string> sobrantes = new List<string>();

        HashSet<TipoIngrediente> todosLosTipos = new HashSet<TipoIngrediente>(conteoPedido.Keys);
        todosLosTipos.UnionWith(conteoDetectado.Keys);

        foreach (TipoIngrediente tipo in todosLosTipos)
        {
            conteoPedido.TryGetValue(tipo, out int esperado);
            conteoDetectado.TryGetValue(tipo, out int actual);

            if (actual < esperado)
                faltantes.Add($"{esperado - actual}x {tipo}");
            else if (actual > esperado)
                sobrantes.Add($"{actual - esperado}x {tipo}");
        }

        bool pedidoCorrecto = faltantes.Count == 0 && sobrantes.Count == 0;

        if (pedidoCorrecto)
        {
            Ingrediente panBase = ultimoEscaneo.FirstOrDefault(i => i.tipo == TipoIngrediente.PanBase);
            Debug.Log("¡Sándwich CORRECTO! Soldando piezas...");
            MostrarFeedback(colorCorrecto);
            ActualizarDiagnostico("<color=#4CFF4C>¡Pedido correcto!</color>");

            if (panBase != null)
                SoldarSandwich(panBase, ultimoEscaneo);

            gestorPedidos?.MarcarSandwichListo();
        }
        else
        {
            string detalle = "";
            if (faltantes.Count > 0) detalle += $"Falta: {string.Join(", ", faltantes)}";
            if (sobrantes.Count > 0)
            {
                if (detalle.Length > 0) detalle += "\n";
                detalle += $"Sobra: {string.Join(", ", sobrantes)}";
            }

            Debug.LogWarning($"Sándwich INCORRECTO.\n{detalle}");
            MostrarFeedback(colorIncorrecto);
            ActualizarDiagnostico($"<color=#FF5C5C>{detalle}</color>");
        }
    }

    private Dictionary<TipoIngrediente, int> ContarPorTipo(IEnumerable<TipoIngrediente> lista)
    {
        Dictionary<TipoIngrediente, int> conteo = new Dictionary<TipoIngrediente, int>();
        foreach (TipoIngrediente tipo in lista)
        {
            if (conteo.ContainsKey(tipo))
                conteo[tipo]++;
            else
                conteo[tipo] = 1;
        }
        return conteo;
    }

    private void SoldarSandwich(Ingrediente panBase, List<Ingrediente> piezas)
    {
        panBase.estaListo = true;

        if(panBase.GetComponent<SandwichListo>() == null)
        {
            panBase.gameObject.AddComponent<SandwichListo>();
        }
        foreach (var ing in piezas)
        {
            if (ing == panBase) continue;

            ing.estaListo = true;

            foreach (var interactable in ing.GetComponentsInChildren<IInteractable>(true))
            {
                if (interactable is MonoBehaviour mb)
                {
                    mb.enabled = false;
                    Destroy(mb);
                }
            }

            foreach (var grabbable in ing.GetComponentsInChildren<Grabbable>(true))
            {
                grabbable.enabled = false;
                Destroy(grabbable);
            }

            foreach (var rb in ing.GetComponentsInChildren<Rigidbody>(true))
            {
                Destroy(rb);
            }

            ing.transform.SetParent(panBase.transform, true);
        }

        if (panBase.TryGetComponent(out Rigidbody rbBase))
        {
            rbBase.Sleep();
        }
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

    // Dibuja la caja exacta de escaneo en amarillo al seleccionar ZonaArmado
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

        Gizmos.color = Color.yellow;
        Gizmos.matrix = Matrix4x4.TRS(centroMundo, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, tamanoMundo);
    }
}