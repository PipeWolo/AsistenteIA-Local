import { useState } from 'react';
import { DepartamentosList } from '../components/admin/DepartamentosList';
import { GestionUsuarios } from '../components/admin/GestionUsuarios';
import { DocumentosPanel } from '../components/admin/DocumentosPanel';

type Pestania = 'departamentos' | 'usuarios' | 'documentos';

export function AdminPage() {
  const [pestaniaActiva, setPestaniaActiva] = useState<Pestania>('documentos');

  return (
    <div className="admin-page">
      <header className="admin-header">
        <h1>Panel de Administración</h1>
        <a href="/chat">← Volver al Chat</a>
      </header>

      <nav className="admin-tabs">
        <button
          className={pestaniaActiva === 'documentos' ? 'admin-tab--activo' : ''}
          onClick={() => setPestaniaActiva('documentos')}
        >
          Documentos
        </button>
        <button
          className={pestaniaActiva === 'usuarios' ? 'admin-tab--activo' : ''}
          onClick={() => setPestaniaActiva('usuarios')}
        >
          Usuarios
        </button>
        <button
          className={pestaniaActiva === 'departamentos' ? 'admin-tab--activo' : ''}
          onClick={() => setPestaniaActiva('departamentos')}
        >
          Departamentos
        </button>
      </nav>

      <div className="admin-content">
        {pestaniaActiva === 'documentos' && <DocumentosPanel />}
        {pestaniaActiva === 'usuarios' && <GestionUsuarios />}
        {pestaniaActiva === 'departamentos' && <DepartamentosList />}
      </div>
    </div>
  );
}