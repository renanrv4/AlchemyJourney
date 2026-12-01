using UnityEngine;

// Todo efeito de poder herda desta classe.
// Para criar um poder com comportamento novo (projétil, cura, escudo...),
// crie um script novo que herda de PowerEffect e implemente Activate.
public abstract class PowerEffect : MonoBehaviour
{
    public abstract void Activate(Transform caster, float damage);

    // 1 = tamanho base; cresce com o nível do poder (o PowerManager define antes do Activate)
    protected float radiusMultiplier = 1f;

    public void SetRadiusMultiplier(float multiplier)
    {
        radiusMultiplier = Mathf.Max(0.1f, multiplier);
    }
}
