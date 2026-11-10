using UnityEngine;

// Todo efeito de poder herda desta classe.
// Para criar um poder com comportamento novo (projétil, cura, escudo...),
// crie um script novo que herda de PowerEffect e implemente Activate.
public abstract class PowerEffect : MonoBehaviour
{
    public abstract void Activate(Transform caster, float damage);
}
