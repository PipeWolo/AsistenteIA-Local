using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.DTOs;

public record EnviarMensajeRequest(int? ConversacionId, string Mensaje);

public record FuenteResponse(int DocumentoId, string DocumentoNombre, float Similitud);

public record MensajeResponse(
    int ConversacionId,
    string Respuesta,
    List<FuenteResponse> Fuentes,
    int TiempoRespuestaMs
);

public record ConversacionResumen(int Id, string Titulo, DateTime FechaUltimaActividad);

public record MensajeHistorial(
    int Id,
    string Rol,
    string Contenido,
    DateTime FechaEnvio,
    List<FuenteResponse> Fuentes,
    FuenteSql? FuenteSql = null,
    int? TiempoRespuestaMs = null
);

public record ConversacionCompleta(int Id, string Titulo, List<MensajeHistorial> Mensajes);

public abstract record StreamEvento;
public record StreamInicio(int ConversacionId, List<FuenteResponse> Fuentes) : StreamEvento;
public record StreamFragmento(string Texto) : StreamEvento;
public record StreamFin(int TiempoRespuestaMs) : StreamEvento;
public record FuenteSql(int FuenteDeDatosId, string FuenteDeDatosNombre, string SqlEjecutado);
public record MetadataFuenteMensaje(string Tipo, List<FuenteResponse>? Fuentes, FuenteSql? FuenteSql);
public record StreamEstado(string Mensaje) : StreamEvento;