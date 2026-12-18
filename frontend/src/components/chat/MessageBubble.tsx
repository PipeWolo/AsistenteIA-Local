import type { MensajeChat } from '../../types';
import { SourceCitation } from './SourceCitation'

interface Props {
  mensaje: MensajeChat;
}

export function MessageBubble({ mensaje }: Props) {
  const esUsuario = mensaje.rol === 'Usuario';

  function formatearTiempo(ms: number) {
    return ms < 1000 ? `${ms} ms` : `${(ms / 1000).toFixed(1).replace('.', ',')} s`;
  }

  return (
    <div className={`message-row ${esUsuario ? 'message-row--usuario' : ''}`}>
      <div className={`message-bubble ${esUsuario ? 'message-bubble--usuario' : 'message-bubble--asistente'}`}>
        <p style={{ whiteSpace: 'pre-wrap' }}>{mensaje.contenido || '...'}</p>
        {!esUsuario && mensaje.tiempoRespuestaMs != null && (
            <span className="message-time">⏱ {formatearTiempo(mensaje.tiempoRespuestaMs)}</span>
        )}
      </div>
    </div>
  );
}