using System.Text.RegularExpressions;

namespace AsistenteIA.Application.Services;

public static class SqlSeguridadValidator
{
    // Palabras que jamás deberían aparecer en una consulta de solo lectura
    private static readonly string[] PalabrasProhibidas =
    {
        "INSERT", "UPDATE", "DELETE", "DROP", "ALTER", "CREATE", "TRUNCATE",
        "EXEC", "EXECUTE", "MERGE", "GRANT", "REVOKE", "sp_", "xp_"
    };

    public static (bool EsValido, string? Motivo) Validar(string sql, List<string> tablasPermitidas)
    {
        var sqlLimpio = sql.Trim().TrimEnd(';');

        // 1. Debe empezar con SELECT (o WITH, para CTEs que igual terminan en SELECT)
        var inicioValido = sqlLimpio.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase)
            || sqlLimpio.StartsWith("WITH", StringComparison.OrdinalIgnoreCase);

        if (!inicioValido)
            return (false, "La consulta debe ser únicamente de lectura (SELECT).");

        // 2. No debe haber múltiples sentencias (evita "SELECT ...; DROP TABLE ...")
        // Buscamos ';' que no esté al final (ya lo recortamos arriba)
        if (sqlLimpio.Contains(';'))
            return (false, "No se permiten múltiples sentencias SQL.");

        // 3. Ninguna palabra prohibida, como palabra completa (para no bloquear falsos positivos,
        // ej. una columna llamada "Created" no debe bloquearse por contener "create")
        foreach (var palabra in PalabrasProhibidas)
        {
            var patron = $@"\b{Regex.Escape(palabra)}\b";
            if (Regex.IsMatch(sqlLimpio, patron, RegexOptions.IgnoreCase))
                return (false, $"La consulta contiene una operación no permitida: {palabra}");
        }

        // 4. Comentarios SQL pueden usarse para ocultar código malicioso ("-- " o "/* */")
        if (sqlLimpio.Contains("--") || sqlLimpio.Contains("/*"))
            return (false, "No se permiten comentarios dentro de la consulta.");

        // 5. Validar que las tablas referenciadas estén en la whitelist del departamento/fuente
        // (chequeo simple por nombre; no es un parser SQL completo, pero cubre el caso real)
        var tablasEncontradas = ExtraerNombresDeTablas(sqlLimpio);
        var tablasNoPermitidas = tablasEncontradas.Except(tablasPermitidas, StringComparer.OrdinalIgnoreCase).ToList();

        if (tablasNoPermitidas.Count > 0)
            return (false, $"La consulta referencia tablas no permitidas: {string.Join(", ", tablasNoPermitidas)}");

        return (true, null);
    }

    private static List<string> ExtraerNombresDeTablas(string sql)
    {
        // Busca patrones "FROM tabla" y "JOIN tabla" (cubre los casos típicos generados por el LLM)
        var patron = @"\b(?:FROM|JOIN)\s+\[?(\w+)\]?";
        var matches = Regex.Matches(sql, patron, RegexOptions.IgnoreCase);
        return matches.Select(m => m.Groups[1].Value).Distinct().ToList();
    }
}