using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.Interfaces;

public interface IEncriptacionService
{
    string Encriptar(string textoPlano);
    string Desencriptar(string textoEncriptado);
}