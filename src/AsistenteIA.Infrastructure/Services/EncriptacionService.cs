using AsistenteIA.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using System.Security.Cryptography;
using System.Text;

namespace AsistenteIA.Infrastructure.Services;

public class EncriptacionService : IEncriptacionService
{
    private readonly byte[] _clave;

    public EncriptacionService(IConfiguration config)
    {
        var claveBase64 = config["Encriptacion:Clave"]
            ?? throw new InvalidOperationException("Falta configurar Encriptacion:Clave en appsettings.");
        _clave = Convert.FromBase64String(claveBase64);
    }

    public string Encriptar(string textoPlano)
    {
        using var aes = Aes.Create();
        aes.Key = _clave;
        aes.GenerateIV();

        using var encryptor = aes.CreateEncryptor();
        var textoBytes = Encoding.UTF8.GetBytes(textoPlano);
        var textoEncriptado = encryptor.TransformFinalBlock(textoBytes, 0, textoBytes.Length);

        // Guardamos el IV junto con el texto encriptado (el IV no es secreto, solo debe ser único por mensaje)
        var resultado = new byte[aes.IV.Length + textoEncriptado.Length];
        Buffer.BlockCopy(aes.IV, 0, resultado, 0, aes.IV.Length);
        Buffer.BlockCopy(textoEncriptado, 0, resultado, aes.IV.Length, textoEncriptado.Length);

        return Convert.ToBase64String(resultado);
    }

    public string Desencriptar(string textoEncriptado)
    {
        var datosCompletos = Convert.FromBase64String(textoEncriptado);

        using var aes = Aes.Create();
        aes.Key = _clave;

        var iv = new byte[aes.BlockSize / 8];
        var textoCifrado = new byte[datosCompletos.Length - iv.Length];

        Buffer.BlockCopy(datosCompletos, 0, iv, 0, iv.Length);
        Buffer.BlockCopy(datosCompletos, iv.Length, textoCifrado, 0, textoCifrado.Length);

        aes.IV = iv;
        using var decryptor = aes.CreateDecryptor();
        var textoPlano = decryptor.TransformFinalBlock(textoCifrado, 0, textoCifrado.Length);

        return Encoding.UTF8.GetString(textoPlano);
    }
}