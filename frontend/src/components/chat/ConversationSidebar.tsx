import { useEffect, useState } from 'react';
import { chatApi } from '../../api/chatApi';
import { useAuth } from '../../context/AuthContext';
import type { ConversacionResumen } from '../../types';

interface Props {
  conversacionActivaId: number | null;
  onSeleccionar: (id: number) => void;
  onNuevaConversacion: () => void;
  refrescarTrigger: number; // se incrementa cada vez que hay que recargar la lista
}

export function ConversationSidebar({ conversacionActivaId, onSeleccionar, onNuevaConversacion, refrescarTrigger }: Props) {
  const [conversaciones, setConversaciones] = useState<ConversacionResumen[]>([]);
  const { usuario, logout } = useAuth();

  useEffect(() => {
    chatApi.listarConversaciones().then(setConversaciones);
  }, [refrescarTrigger]);

  return (
    <aside className="sidebar">
      <div className="sidebar-header">
        <button onClick={onNuevaConversacion} className="btn-nueva-conversacion">
          + Nueva conversación
        </button>
      </div>

      <div className="sidebar-list">
        {conversaciones.map((c) => (
          <button
            key={c.id}
            onClick={() => onSeleccionar(c.id)}
            className={`sidebar-item ${c.id === conversacionActivaId ? 'sidebar-item--activo' : ''}`}
          >
            {c.titulo}
          </button>
        ))}
      </div>

      <div className="sidebar-footer">
        <div className="sidebar-user-info">
          <strong>{usuario?.nombre}</strong>
          <span>{usuario?.rol}</span>
        </div>
        {usuario?.rol === 'Admin' && <a href="/admin">Panel Admin</a>}
        <button onClick={logout} className="btn-logout">Cerrar sesión</button>
      </div>
    </aside>
  );
}