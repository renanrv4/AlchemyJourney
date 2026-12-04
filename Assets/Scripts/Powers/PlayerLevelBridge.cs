using System;

// Ponte para o sistema de nível do jogador (feito por outra pessoa). Não implementa nível nenhum:
// só guarda de onde ler o nível, para o PowerManager não depender do outro sistema.
// O PowerManager preenche o Provider no Start com o PlayerLevel do Player.
// Enquanto ninguém preencher, os nós que pedem nível do jogador ficam travados ("em breve").
public static class PlayerLevelBridge
{
    public static Func<int> Provider;

    public static bool IsAvailable => Provider != null;
    public static int Current => Provider != null ? Provider() : 0;
}