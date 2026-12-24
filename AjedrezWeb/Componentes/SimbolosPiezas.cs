namespace AjedrezWeb.Componentes;

internal static class SimbolosPiezas
{
    public static string De(string tipo, string color) =>
        $"assets/piezas/{tipo}{color}.svg";
}
