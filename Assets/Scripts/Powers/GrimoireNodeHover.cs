using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Avisa quando o mouse entra ou sai de um nó da árvore do Grimório.
// O GrimoireTree coloca este componente em cada nó sozinho; não precisa adicionar à mão.
public class GrimoireNodeHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Action OnEnter;
    public Action OnExit;

    public void OnPointerEnter(PointerEventData eventData) => OnEnter?.Invoke();
    public void OnPointerExit(PointerEventData eventData) => OnExit?.Invoke();
}
