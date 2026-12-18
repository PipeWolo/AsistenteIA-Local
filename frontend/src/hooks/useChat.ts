import { useState, useRef, useCallback } from 'react';
import { chatApi } from '../api/chatApi';
import type { MensajeChat, Fuente } from '../types';

export function useChat(conversacionInicial?: number, mensajesIniciales: MensajeChat[] = []) {
  const [conversacionId, setConversacionId] = useState<number | null>(conversacionInicial ?? null);
  const [mensajes, setMensajes] = useState<MensajeChat[]>(mensajesIniciales);
  const [enviando, setEnviando] = useState(false);
  const [estadoActual, setEstadoActual] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const abortControllerRef = useRef<AbortController | null>(null);

  const cargarConversacion = useCallback((id: number, mensajesIniciales: MensajeChat[]) => {
    setConversacionId(id);
    setMensajes(mensajesIniciales);
  }, []);

  const nuevaConversacion = useCallback(() => {
    setConversacionId(null);
    setMensajes([]);
    setError(null);
  }, []);

  const enviarMensaje = useCallback(async (texto: string) => {
    setError(null);
    setEnviando(true);
    setEstadoActual(null);

    const mensajeUsuario: MensajeChat = {
      id: Date.now(),
      rol: 'Usuario',
      contenido: texto,
      fechaEnvio: new Date().toISOString(),
      fuentes: [],
    };

    const idMensajeAsistente = Date.now() + 1;
    const mensajeAsistentePlaceholder: MensajeChat = {
      id: idMensajeAsistente,
      rol: 'Asistente',
      contenido: '',
      fechaEnvio: new Date().toISOString(),
      fuentes: [],
    };

    setMensajes((prev) => [...prev, mensajeUsuario, mensajeAsistentePlaceholder]);

    const controller = new AbortController();
    abortControllerRef.current = controller;

    await chatApi.enviarMensajeStream(
      conversacionId,
      texto,
      {
        onEstado: (mensaje) => {
          setEstadoActual(mensaje);
        },
        onInicio: (nuevaConversacionId, fuentes, fuenteSql) => {
          setConversacionId(nuevaConversacionId);
          setMensajes((prev) =>
            prev.map((m) => (m.id === idMensajeAsistente ? { ...m, fuentes, fuenteSql } : m))
          );
        },
        onFragmento: (fragmentoTexto) => {
          setEstadoActual(null); // ya empezó a responder, ocultamos el indicador de estado
          setMensajes((prev) =>
            prev.map((m) =>
              m.id === idMensajeAsistente ? { ...m, contenido: m.contenido + fragmentoTexto } : m
            )
          );
        },
        onFin: (tiempoRespuestaMs) => {
            setMensajes((prev) =>
                prev.map((m) => (m.id === idMensajeAsistente ? { ...m, tiempoRespuestaMs } : m))
            );
            setEnviando(false);
            setEstadoActual(null);
        },
        onError: (mensajeError) => {
          setError(mensajeError);
          setEnviando(false);
          setEstadoActual(null);
        },
      },
      controller.signal
    );
  }, [conversacionId]);

  const cancelar = useCallback(() => {
    abortControllerRef.current?.abort();
    setEnviando(false);
    setEstadoActual(null);
  }, []);

  return { conversacionId, mensajes, enviando, estadoActual, error, enviarMensaje, cancelar };
}