using AsistenteIA.Application.DTOs;
using AsistenteIA.Application.Interfaces;
using Microsoft.Data.SqlClient;

namespace AsistenteIA.Infrastructure.Services;

public class EsquemaService : IEsquemaService
{
    public async Task<List<TablaEsquema>> LeerEsquemaAsync(string connectionString)
    {
        var tablas = new Dictionary<string, List<ColumnaEsquema>>();

        using var conexion = new SqlConnection(connectionString);
        await conexion.OpenAsync();

        // Consultamos el catálogo del sistema de SQL Server (INFORMATION_SCHEMA)
        // Esto SOLO lee metadata (nombres, tipos) — nunca trae filas de datos reales.
        const string query = """
            SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE, IS_NULLABLE
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = 'dbo'
            ORDER BY TABLE_NAME, ORDINAL_POSITION
            """;

        using var comando = new SqlCommand(query, conexion);
        using var reader = await comando.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var tabla = reader.GetString(0);
            var columna = reader.GetString(1);
            var tipo = reader.GetString(2);
            var esNullable = reader.GetString(3) == "YES";

            if (!tablas.ContainsKey(tabla))
                tablas[tabla] = new List<ColumnaEsquema>();

            tablas[tabla].Add(new ColumnaEsquema(columna, tipo, esNullable));
        }

        return tablas.Select(t => new TablaEsquema(t.Key, t.Value)).ToList();
    }
}