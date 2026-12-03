using UnityEngine;

// Todo efeito de poder herda desta classe.
// Para criar um poder com comportamento novo (projétil, cura, escudo...),
// crie um script novo que herda de PowerEffect e implemente Activate.
public abstract class PowerEffect : MonoBehaviour
{
    public abstract void Activate(CastContext context);

    // raio da área onde o poder cai; 0 = não mostra o anel de mira
    public virtual float LandingRadius => 0f;
}