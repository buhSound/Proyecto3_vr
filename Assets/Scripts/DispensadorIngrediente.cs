using UnityEngine;
using Oculus.Interaction;
public class DispensadorIngrediente : MonoBehaviour
{

    [Header("Configuración del dispensador")]
    public GameObject prefabIngrediente;
    [Tooltip("Distancia en metros que debe alejarse el ingrediente del dispensador")]
    public float distanciaIngrediente = 0.4f;

    private GameObject ingredienteActual;
    private Grabbable grabableIngrediente;
    private bool fueAgarrado = false;

    private void Start()
    {
        SpawnearIngrediente();
    }

    private void Update()
    {
        if (ingredienteActual == null)
        {
            SpawnearIngrediente();
            return;
        }

        float distancia = Vector3.Distance(ingredienteActual.transform.position, transform.position);

        //Repone ingrediente
        if ((fueAgarrado && distancia >= distanciaIngrediente) || distancia >= 0.4f)
        {
            DesuscribirActual();
            SpawnearIngrediente();
        }      
    }

    private void SpawnearIngrediente()
    {
        if (prefabIngrediente == null) return;

        ingredienteActual = Instantiate(prefabIngrediente, transform.position, transform.rotation);
        fueAgarrado = false;

        if(ingredienteActual.TryGetComponent(out Ingrediente ing))
        {
            ing.estaListo = false;
        }

        grabableIngrediente = ingredienteActual.GetComponentInChildren<Grabbable>();
        if(grabableIngrediente != null)
        {
            grabableIngrediente.WhenPointerEventRaised += OnPointerEvent;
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
        if(grabableIngrediente != null)
        {
            grabableIngrediente.WhenPointerEventRaised -= OnPointerEvent;
            grabableIngrediente = null;
        }
    }

    private void OnDestroy()
    {
        DesuscribirActual();
    }
    //Dibujar esfera celeste
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.03f);
    }
}
