using System;

// Ponte para o sistema de nível do jogador (feito por outra pessoa). Não implementa nível nenhum:
// só guarda de onde ler o nível, para o PowerManager não depender do outro sistema.
// Quando esse sistema existir, basta uma linha nele (por exemplo no Start):
//     PlayerLevelBridge.Provider = () => nivelAtual;
// Enquanto ninguém preencher, a opção "Nível" da bifurcação de espaços fica bloqueada.
public static class PlayerLevelBridge
{
    public static Func<int> Provider;

    public static bool IsAvailable => Provider != null;
    public static int Current => Provider != null ? Provider() : 0;
}