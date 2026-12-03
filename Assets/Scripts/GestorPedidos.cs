using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;

public class GestorPedidos : MonoBehaviour
{
    [Header("Referencias")]
    public MesaSandwich mesaSandwich;
    public TMP_Text textoOrden;

    [Header("Configuración de Sandwich")]
    public List<TipoIngrediente> ingredientesDisponibles = new List<TipoIngrediente>
    {      
        TipoIngrediente.Queso,
        TipoIngrediente.Tomate,
        TipoIngrediente.Lechuga,
        TipoIngrediente.Jamon,
        TipoIngrediente.Palta,
    };

    [Min(1)] public int minRellenos = 2;
    [Min(1)] public int maxRellenos = 5;
    [Tooltip("Si esta activo, puede repetir ingredientes en el pedido")]
    public bool permitirRepetidos = true;

    [Header("Configuracion de Torta")]
    [Min(0)] public int minTrozosTorta = 1;
    [Min(1)] public int maxTrozosTorta = 3;

    [Header("Configuracion del Cafe")]
    public List<TipoCafe> cafesDisponibles = new List<TipoCafe>
    {
        TipoCafe.Americano,
        TipoCafe.Mocaccino,
        TipoCafe.Capuccino
    };

    [Header("Flujo Entre Ordenes")]
    public float retrasoSiguienteOrden = 2f;

    [Header("Pedido Actual (Solo Lectura)")]
    public int numeroOrden = 0;
    public int trozosTortaPedidos = 1;
    public TipoCafe cafePedido = TipoCafe.Americano;
    public bool sandwichEntregado = false;

    private List<TipoIngrediente> nuevoPedido = new List<TipoIngrediente>();
    private void Start()
    {
        GenerarNuevoPedido();
    }

    [ContextMenu("Generar Nuevo Pedido")]
    public void GenerarNuevoPedido()
    {
        if (mesaSandwich == null || ingredientesDisponibles.Count == 0 || cafesDisponibles.Count == 0) return;

        numeroOrden++;
        sandwichEntregado = false;
        //Pedido Sandiwch aleatorio
        nuevoPedido = new List<TipoIngrediente>
        {
            TipoIngrediente.PanBase,
            TipoIngrediente.PanTapa
        };

        int maxEfectivo = permitirRepetidos
            ? maxRellenos
            : Mathf.Min(maxRellenos, ingredientesDisponibles.Count);

        int cantidadRellenos = Random.Range(minRellenos, maxEfectivo + 1);

        if (permitirRepetidos)
        {
            for (int i = 0; i < cantidadRellenos; i++)
            {
                TipoIngrediente elegido = ingredientesDisponibles[Random.Range(0, ingredientesDisponibles.Count)];
                nuevoPedido.Add(elegido);
            }
        }
        else
        {
            List<TipoIngrediente> bolsa = new List<TipoIngrediente>(ingredientesDisponibles);
            for (int i = 0; i < cantidadRellenos; i++)
            {
                int indice = Random.Range(0, bolsa.Count);
                nuevoPedido.Add(bolsa[indice]);
                bolsa.RemoveAt(indice);
            }
        }

        trozosTortaPedidos = Random.Range(minTrozosTorta, maxTrozosTorta + 1);
        cafePedido = cafesDisponibles[Random.Range(0, cafesDisponibles.Count)];
        mesaSandwich.pedidoActual = new List<TipoIngrediente>(nuevoPedido);
        ActualizarPantalla();
    }

    public void MarcarSandwichListo()
    {
        sandwichEntregado = true;
        ActualizarPantalla();
    }

    public void AlCompletar()
    {
        if(textoOrden != null)
        {
            textoOrden.text = $"<color=#4CFF4C><b>¡ORDEN #{numeroOrden}\nCOMPLETADA!</b></color>";
        }
        CancelInvoke(nameof(GenerarNuevoPedido));
        Invoke(nameof(GenerarNuevoPedido), retrasoSiguienteOrden);
    }

    private void ActualizarPantalla()
    {
        if (textoOrden == null) return;

        var rellenosAgrupados = nuevoPedido
            .Where(i => i != TipoIngrediente.PanBase && i != TipoIngrediente.PanTapa)
            .GroupBy(i => i)
            .Select(g => new { Ingrediente = g.Key, Cantidad = g.Count() })
            .ToList();

        string estadoSandwich = sandwichEntregado
            ? "<color=#4CFF4C><b>Sándwich (LISTO)</b></color>"
            : "<b>Sándwich:</b> 1";

        string textoTorta = trozosTortaPedidos == 1 ? "1 trozo" : $"{trozosTortaPedidos} trozos";

        string texto = $"<b>ORDEN #{numeroOrden}</b>\n";
        texto += $"{estadoSandwich}\n";
        foreach (var grupo in rellenosAgrupados)
        {
            texto += $"- {grupo.Ingrediente}: {grupo.Cantidad}\n";
        }
        texto += $"\n<b>Torta:</b> {textoTorta}\n";
        texto += $"<b>Café:</b> {cafePedido}";

        textoOrden.text = texto;
    }
}
