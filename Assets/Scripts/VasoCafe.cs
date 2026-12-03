using UnityEngine;

public enum TipoCafe
{
    Americano,
    Mocaccino,
    Capuccino
}
public class VasoCafe : MonoBehaviour
{
    [Header("Datos del café")]
    public TipoCafe tipoCafe;
    public bool estaLleno = false;
    [HideInInspector] public bool llenandose = false;

    [Header("Visual del líquido")]
    [Tooltip("Objeto vacío ubicado en el fondo interior del vaso que escala en Y de 0 a 1.")]
    public Transform pivoteLiquido;

    public void InicializarVacio()
    {
        estaLleno = false;
        llenandose = false;
        ActualizarProgreso(0f);
    }

    public void ActualizarProgreso(float progreso01)
    {
        if (pivoteLiquido == null) return;

        float p = Mathf.Clamp01(progreso01);
        pivoteLiquido.gameObject.SetActive(p > 0.01f);

        Vector3 escala = pivoteLiquido.localScale;
        escala.y = p;
        pivoteLiquido.localScale = escala;
    }

    public void MarcarLleno()
    {
        estaLleno = true;
        llenandose = false;
        ActualizarProgreso(1f);
    }
}
