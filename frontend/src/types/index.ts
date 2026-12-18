export type Rol = 'Admin' | 'Usuario';

export interface Departamento {
  id: number;
  nombre: string;
  descripcion: string | null;
  activo: boolean;
  fechaCreacion: string;
}

export interface Usuario {
  id: number;
  nombre: string;
  email: string;
  rol: Rol;
  activo: boolean;
  fechaCreacion: string;
  ultimoLogin: string | null;
  departamentos: { id: number; nombre: string }[];
}

export interface LoginResponse {
  token: string;
  nombre: string;
  rol: Rol;
  departamentosIds: number[];
}

export type EstadoDocumento = 'Procesando' | 'PendienteRevision' | 'Listo' | 'Error' | 'Rechazado';

export interface Documento {
  id: number;
  nombreOriginal: string;
  tipoArchivo: string;
  departamentoId: number;
  departamentoNombre: string;
  tamanioBytes: number;
  fechaSubida: string;
  estado: EstadoDocumento;
  mensajeError: string | null;
  cantidadChunks: number;
  resumenGenerado: string | null;
  nombreSugerido: string | null;
  calidadDetectada: string | null;
  advertencias: string[];
}

export interface Fuente {
  documentoId: number;
  documentoNombre: string;
  similitud: number;
}

export interface FuenteSql {
  fuenteDeDatosId: number;
  fuenteDeDatosNombre: string;
  sqlEjecutado: string;
}

export interface MensajeChat {
  id: number;
  rol: 'Usuario' | 'Asistente';
  contenido: string;
  fechaEnvio: string;
  fuentes: Fuente[];
  fuenteSql?: FuenteSql | null;
  tiempoRespuestaMs?: number | null;
}

export interface ConversacionResumen {
  id: number;
  titulo: string;
  fechaUltimaActividad: string;
}

export interface ConversacionCompleta {
  id: number;
  titulo: string;
  mensajes: MensajeChat[];
}