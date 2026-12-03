using UnityEngine;

public enum TipoIngrediente
{
    Tomate,
    Lechuga,
    Queso,
    Jamon,
    Palta,
    PanBase,
    PanTapa,
}
public class Ingrediente : MonoBehaviour
{
    public TipoIngrediente tipo;
    [HideInInspector] public bool estaListo = false;
   
}
