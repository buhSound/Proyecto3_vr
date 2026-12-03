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

    private bool ordenCompletada = false;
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
    public int trozosCortados = 0;
    public TipoCafe cafePedido = TipoCafe.Americano;
    //Estado de los pedidos
    public bool sandwichEntregado = false;
    public bool tortaLista = false;
    public bool cafeListo = false;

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
        trozosCortados = 0;
        cafeListo = false;
        ordenCompletada = false;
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
        tortaLista = trozosTortaPedidos <= 0;
        ActualizarPantalla();
    }

    public void MarcarSandwichListo()
    {
        sandwichEntregado = true;
        ActualizarPantalla();
    }
    public void RegistrarCorteTorta()
    {
        if (ordenCompletada) return;

        trozosCortados++;
        if (trozosCortados >= trozosTortaPedidos)
        {
            tortaLista = true;
        }
        ActualizarPantalla();
        VerificarOrdenCompletada();
    }

    public void RegistrarCafePreparado(TipoCafe tipoPreparado)
    {
        if (ordenCompletada) return;

        if (tipoPreparado == cafePedido)
        {
            cafeListo = true;
            ActualizarPantalla();
            VerificarOrdenCompletada();
        }
    }

    private void VerificarOrdenCompletada()
    {      
        if (sandwichEntregado && tortaLista && cafeListo)
        {
            AlCompletar();
        }
    }
    public void AlCompletar()
    {
        if(ordenCompletada) return;
        ordenCompletada = true;

        if (textoOrden != null)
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
        string estadoTorta = tortaLista
            ? $"<color=#4CFF4C><b>Torta: {textoTorta} (LISTO)</b></color>"
            : $"<b>Torta:</b> {textoTorta} ({trozosCortados}/{trozosTortaPedidos})";

        string estadoCafe = cafeListo
            ? $"<color=#4CFF4C><b>Café: {cafePedido} (LISTO)</b></color>"
            : $"<b>Café:</b> {cafePedido} (NO LISTO)";

        string texto = $"<b>ORDEN #{numeroOrden}</b>\n";
        texto += $"{estadoSandwich}\n";
        foreach (var grupo in rellenosAgrupados)
        {
            texto += $"- {grupo.Ingrediente}: {grupo.Cantidad}\n";
        }
        texto += $"{estadoCafe}\n";
        texto += $"{estadoTorta}";

        textoOrden.text = texto;
    }
}
