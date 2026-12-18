import axiosClient from './axiosClient';
import type { ConversacionCompleta, ConversacionResumen, Fuente, FuenteSql } from '../types'

const API_BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5055/api';

export interface StreamCallbacks {
  onEstado: (mensaje: string) => void;
  onInicio: (conversacionId: number, fuentes: Fuente[], fuenteSql: FuenteSql | null) => void;
  onFragmento: (texto: string) => void;
  onFin: (tiempoRespuestaMs: number) => void;
  onError: (error: string) => void;
}

export const chatApi = {
  listarConversaciones: async (): Promise<ConversacionResumen[]> => {
    const { data } = await axiosClient.get<ConversacionResumen[]>('/Chat/conversaciones');
    return data;
  },

  obtenerConversacion: async (id: number): Promise<ConversacionCompleta> => {
    const { data } = await axiosClient.get<ConversacionCompleta>(`/Chat/conversaciones/${id}`);
    return data;
  },

  enviarMensajeStream: async (
    conversacionId: number | null,
    mensaje: string,
    callbacks: StreamCallbacks,
    signal?: AbortSignal
  ): Promise<void> => {
    const token = localStorage.getItem('token');

    try {
      const response = await fetch(`${API_BASE_URL}/Chat/mensaje/stream`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          Authorization: `Bearer ${token}`,
        },
        body: JSON.stringify({ conversacionId, mensaje }),
        signal,
      });

      if (!response.ok || !response.body) {
        throw new Error('Error al conectar con el servidor');
      }

      const reader = response.body.getReader();
      const decoder = new TextDecoder();
      let buffer = '';

      while (true) {
        const { done, value } = await reader.read();
        if (done) break;

        buffer += decoder.decode(value, { stream: true });

        // Los eventos SSE vienen separados por doble salto de línea
        const eventos = buffer.split('\n\n');
        buffer = eventos.pop() || ''; // el último puede estar incompleto, lo guardamos para la próxima vuelta

        for (const bloqueEvento of eventos) {
          if (!bloqueEvento.trim()) continue;

          const lineaTipo = bloqueEvento.split('\n').find((l) => l.startsWith('event:'));
          const lineaData = bloqueEvento.split('\n').find((l) => l.startsWith('data:'));

          if (!lineaTipo || !lineaData) continue;

          const tipo = lineaTipo.replace('event:', '').trim();
          const data = JSON.parse(lineaData.replace('data:', '').trim());

          if (tipo === 'estado') {
            callbacks.onEstado(data.mensaje);
            } else if (tipo === 'inicio') {
            callbacks.onInicio(data.conversacionId, data.fuentes, data.fuenteSql ?? null);
            } else if (tipo === 'fragmento') {
            callbacks.onFragmento(data.texto);
            } else if (tipo === 'fin') {
            callbacks.onFin(data.tiempoRespuestaMs);
            }
        }
      }
    } catch (error) {
      if (error instanceof DOMException && error.name === 'AbortError') {
        return; // cancelación intencional, no es un error real
      }
      callbacks.onError(error instanceof Error ? error.message : 'Error desconocido');
    }
  },
};