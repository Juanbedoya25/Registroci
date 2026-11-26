namespace RegistroCivilLite.Backend.Services;

public static class CedulaValidator
{
    private static readonly int[] Coeficientes = [2, 1, 2, 1, 2, 1, 2, 1, 2];

    /// <summary>
    /// Valida si una cédula ecuatoriana cumple con la regla de formato y algoritmo Módulo 10.
    /// </summary>
    public static bool IsValid(string? cedula, bool permitirAdministrativa = true)
    {
        if (string.IsNullOrWhiteSpace(cedula)) return false;

        cedula = cedula.Trim();
        if (cedula.Length != 10 || !cedula.All(char.IsDigit)) return false;

        // Cédulas administrativas especiales para pruebas del sistema
        if (permitirAdministrativa && (cedula == "0800000000" || cedula == "9999999999"))
            return true;

        var provincia = int.Parse(cedula.Substring(0, 2));
        if ((provincia < 1 || provincia > 24) && provincia != 30) return false;

        var tercerDigito = int.Parse(cedula.Substring(2, 1));
        if (tercerDigito < 0 || tercerDigito > 5) return false;

        var suma = 0;
        for (var i = 0; i < 9; i++)
        {
            var valor = (cedula[i] - '0') * Coeficientes[i];
            if (valor >= 10) valor -= 9;
            suma += valor;
        }

        var digitoVerificadorEsperado = (10 - (suma % 10)) % 10;
        var digitoVerificadorReal = cedula[9] - '0';

        return digitoVerificadorEsperado == digitoVerificadorReal;
    }
}
