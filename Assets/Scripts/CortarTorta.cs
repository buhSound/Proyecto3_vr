using System.Collections;
using UnityEngine;

public class CortarTorta : MonoBehaviour
{
    [Header("Referencias")]
    public GameObject prefabTrozo;
    [Tooltip("Objeto vacío en el borde de la torta. Su eje azul (Z) indica hacia dónde saldrá el trozo.")]
    public Transform puntoSpawnTrozo;

    [Header("Detección del cuchillo")]
    public string tagCuchillo = "Cuchillo";
    [Tooltip("Distancia en metros que debe recorrer el cuchillo dentro de la torta para completar el corte.")]
    public float distanciaMinimaCorte = 0.05f;
    public float cooldownCorte = 0.6f;

    [Header("Física natural de salida")]
    public float impulsoLateral = 0.35f;
    public float impulsoVertical = 0.15f;
    public float tiempoIgnorarColision = 0.25f;

    [Header("Sistema de Ordenes")]
    public GestorPedidos gestorPedidos;

    private Vector3 posicionEntrada;
    private bool yaCortoEnEstaPasada = false;
    private float ultimoCorte = -10f;
    private Collider[] collidersTorta;

    private void Awake()
    {
        collidersTorta = GetComponentsInChildren<Collider>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!EsCuchillo(other)) return;

        posicionEntrada = other.transform.position;
        yaCortoEnEstaPasada = false;
    }

    private void OnTriggerStay(Collider other)
    {
        if (yaCortoEnEstaPasada || !EsCuchillo(other)) return;
        if (Time.time - ultimoCorte < cooldownCorte) return;

        float recorrido = Vector3.Distance(other.transform.position, posicionEntrada);
        if (recorrido >= distanciaMinimaCorte)
        {
            yaCortoEnEstaPasada = true;
            ultimoCorte = Time.time;
            SpawnearTrozo(other);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (EsCuchillo(other))
        {
            yaCortoEnEstaPasada = false;
        }
    }

    private bool EsCuchillo(Collider col)
    {
        if (col.CompareTag(tagCuchillo)) return true;
        return col.transform.parent != null && col.transform.parent.CompareTag(tagCuchillo);
    }

    private void SpawnearTrozo(Collider colCuchillo)
    {
        if (prefabTrozo == null) return;

        Transform origen = puntoSpawnTrozo != null ? puntoSpawnTrozo : transform;

        // Se instancia SIN padre para heredar físicas libres en el mundo
        GameObject trozo = Instantiate(prefabTrozo, origen.position, origen.rotation);
        gestorPedidos?.RegistrarCorteTorta();

        // Asegura que el Rigidbody esté activo y no congelado
        if (trozo.TryGetComponent(out Rigidbody rb))
        {
            rb.isKinematic = false;
            rb.useGravity = true;

            Vector3 direccionSalida = origen.forward * impulsoLateral + Vector3.up * impulsoVertical;
            rb.AddForce(direccionSalida, ForceMode.VelocityChange);
        }

        // Evita que la hoja del cuchillo o la torta lancen el trozo volando al nacer
        Collider[] collidersTrozo = trozo.GetComponentsInChildren<Collider>();
        Collider[] collidersCuchillo = ObtenerCollidersCuchillo(colCuchillo);
        StartCoroutine(IgnorarColisionesTemporalmente(collidersTrozo, collidersCuchillo));
    }

    private Collider[] ObtenerCollidersCuchillo(Collider colCuchillo)
    {
        Rigidbody rbCuchillo = colCuchillo.GetComponentInParent<Rigidbody>();
        return rbCuchillo != null
            ? rbCuchillo.GetComponentsInChildren<Collider>()
            : new[] { colCuchillo };
    }

    private IEnumerator IgnorarColisionesTemporalmente(Collider[] trozoCols, Collider[] cuchilloCols)
    {
        AlternarColisiones(trozoCols, collidersTorta, true);
        AlternarColisiones(trozoCols, cuchilloCols, true);

        yield return new WaitForSeconds(tiempoIgnorarColision);

        AlternarColisiones(trozoCols, collidersTorta, false);
        AlternarColisiones(trozoCols, cuchilloCols, false);
    }

    private void AlternarColisiones(Collider[] grupoA, Collider[] grupoB, bool ignorar)
    {
        foreach (Collider a in grupoA)
        {
            if (a == null) continue;
            foreach (Collider b in grupoB)
            {
                if (b == null) continue;
                Physics.IgnoreCollision(a, b, ignorar);
            }
        }
    }
}