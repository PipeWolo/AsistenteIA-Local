import { useEffect, useRef, useState, type FormEvent } from 'react';
import { useChat } from '../../hooks/useChat';
import { MessageBubble } from './MessageBubble';

interface Props {
  conversacionActivaId: number | null;
  mensajesIniciales: import('../../types').MensajeChat[];
  onConversacionCreada: (id: number) => void;
}

export function ChatWindow({ conversacionActivaId, mensajesIniciales, onConversacionCreada }: Props) {
  const { conversacionId, mensajes, enviando, estadoActual, error, enviarMensaje } =
    useChat(conversacionActivaId ?? undefined, mensajesIniciales);

  const [texto, setTexto] = useState('');
  const bottomRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [mensajes]);

  // Este efecto SÍ se mantiene: avisa al padre (para refrescar el sidebar) cuando
  // la conversación obtiene su id real por primera vez. Ya NO provoca un remount,
  // porque sacamos la dependencia del key respecto a esto (ver Paso 3).
  useEffect(() => {
    if (conversacionId && conversacionId !== conversacionActivaId) {
      onConversacionCreada(conversacionId);
    }
  }, [conversacionId]); // eslint-disable-line react-hooks/exhaustive-deps

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    if (!texto.trim() || enviando) return;
    enviarMensaje(texto);
    setTexto('');
  };

  return (
    <div className="chat-window">
      <div className="chat-messages">
        {mensajes.length === 0 && (
          <div className="chat-empty-state">
            <h2>¿En qué te puedo ayudar?</h2>
            <p>Preguntame sobre documentos, procedimientos o datos de tu departamento.</p>
          </div>
        )}
        {mensajes.map((m) => (
          <MessageBubble key={m.id} mensaje={m} />
        ))}
        {estadoActual && (
          <div className="chat-estado-indicador">
            <span className="chat-estado-spinner"></span>
            {estadoActual}
          </div>
        )}
        {error && <p className="chat-error">⚠️ {error}</p>}
        <div ref={bottomRef} />
      </div>

      <form onSubmit={handleSubmit} className="chat-input-form">
        <input
          type="text"
          value={texto}
          onChange={(e) => setTexto(e.target.value)}
          placeholder="Escribí tu pregunta..."
          disabled={enviando}
        />
        <button type="submit" disabled={enviando || !texto.trim()}>
          {enviando ? '...' : 'Enviar'}
        </button>
      </form>
    </div>
  );
}