import { useState } from 'react';
import { ConversationSidebar } from '../components/chat/ConversationSidebar';
import { ChatWindow } from '../components/chat/ChatWindow';
import { chatApi } from '../api/chatApi';
import type { MensajeChat } from '../types';

export function ChatPage() {
  const [conversacionActivaId, setConversacionActivaId] = useState<number | null>(null);
  const [mensajesIniciales, setMensajesIniciales] = useState<MensajeChat[]>([]);
  const [refrescarTrigger, setRefrescarTrigger] = useState(0);
  const [chatKey, setChatKey] = useState(0); // NUEVO: controla el remount explícitamente

  const handleSeleccionarConversacion = async (id: number) => {
    const conversacion = await chatApi.obtenerConversacion(id);
    setMensajesIniciales(conversacion.mensajes);
    setConversacionActivaId(id);
    setChatKey((k) => k + 1); // acá SÍ queremos reiniciar: el usuario cambió de conversación a propósito
  };

  const handleNuevaConversacion = () => {
    setMensajesIniciales([]);
    setConversacionActivaId(null);
    setChatKey((k) => k + 1); // acá también: el usuario pidió empezar de cero
  };

  const handleConversacionCreada = (id: number) => {
    setConversacionActivaId(id); // solo para resaltar en el sidebar y habilitar el refresco de la lista
    setRefrescarTrigger((prev) => prev + 1);
    // Importante: NO tocamos chatKey acá — así ChatWindow NO se remonta
    // cuando una conversación nueva recibe su id durante el streaming.
  };

  return (
    <div className="chat-page">
      <ConversationSidebar
        conversacionActivaId={conversacionActivaId}
        onSeleccionar={handleSeleccionarConversacion}
        onNuevaConversacion={handleNuevaConversacion}
        refrescarTrigger={refrescarTrigger}
      />
      <ChatWindow
        key={chatKey}
        conversacionActivaId={conversacionActivaId}
        mensajesIniciales={mensajesIniciales}
        onConversacionCreada={handleConversacionCreada}
      />
    </div>
  );
}